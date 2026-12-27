using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;
using OpenSearch.Client;
using OpenSearch.Net;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace kho.be.infrastructure.external.Search.Implements
{
    // Client giữ kết nối dùng lại nên đăng ký một bản cho cả tiến trình
    public partial class OpenSearchExternal : ISearchExternal
    {
        private readonly OpenSearchSettings _openSearchSettings;
        private readonly Lazy<OpenSearchClient> _client;

        public OpenSearchExternal(IOptions<OpenSearchSettings> openSearchSettings)
        {
            _openSearchSettings = openSearchSettings.Value;
            _client = new Lazy<OpenSearchClient>(CreateClient);
        }

        public bool IsConfigured => !String.IsNullOrWhiteSpace(_openSearchSettings.Url);

        public void Check()
        {
            var response = _client.Value.Cluster.Health();
            if (!response.IsValid)
            {
                throw new InvalidOperationException($"OpenSearch http={response.ApiCall?.HttpStatusCode}", response.OriginalException);
            }
            // Chỉ có một máy nên trạng thái vàng (chưa có bản sao) là bình thường
            if (response.Status == HealthStatus.Red)
            {
                throw new InvalidOperationException($"OpenSearch status={response.Status}");
            }
        }

        public bool PageIndexExists()
        {
            var response = _client.Value.Indices.Exists(PageAlias);
            // Máy chủ hỏng cũng cho Exists = false, không được hiểu nhầm là chưa có chỉ mục
            if (response.ApiCall?.HttpStatusCode is not (200 or 404))
            {
                throw new InvalidOperationException($"OpenSearch http={response.ApiCall?.HttpStatusCode}", response.OriginalException);
            }
            return response.Exists;
        }

        public void CreatePageIndex()
        {
            if (PageIndexExists())
            {
                return;
            }
            CreateIndex(String.Format(OpenSearchConst.PAGE_INDEX_FORMAT, _openSearchSettings.IndexPrefix), aliases => aliases.Alias(PageAlias));
        }

        public string CreateRebuildIndex(DateTime createdDate)
        {
            var indexName = String.Format(OpenSearchConst.PAGE_REBUILD_INDEX_FORMAT, _openSearchSettings.IndexPrefix, createdDate);
            CreateIndex(indexName, aliases => aliases);
            return indexName;
        }

        public void SwitchPageIndex(string indexName)
        {
            var currentNames = FindPageIndexes().Where(index => index.Value).Select(index => index.Key).ToList();
            EnsureValid(_client.Value.Indices.BulkAlias(actions =>
            {
                foreach (var name in currentNames)
                {
                    actions.Remove(remove => remove.Index(name).Alias(PageAlias));
                }
                return actions.Add(add => add.Index(indexName).Alias(PageAlias)).RequestConfiguration(WriteTimeout);
            }));
        }

        public void DeleteUnusedPageIndexes()
        {
            foreach (var index in FindPageIndexes().Where(index => !index.Value))
            {
                EnsureValid(_client.Value.Indices.Delete(index.Key, delete => delete.RequestConfiguration(WriteTimeout)));
            }
        }

        public SearchIndexSizeDto CountPages()
        {
            var response = _client.Value.Search<SearchPageDto>(search => search
                .Index(PageAlias)
                .Size(0)
                .TrackTotalHits()
                .Aggregations(aggregations => aggregations.Cardinality(OpenSearchConst.DOSSIER_COUNT_AGGREGATION, count => count
                    .Field(page => page.DossierId)
                    .PrecisionThreshold(OpenSearchConst.DOCUMENT_COUNT_PRECISION))));
            EnsureValid(response);
            return new SearchIndexSizeDto
            {
                DossierCount = (int)(response.Aggregations.Cardinality(OpenSearchConst.DOSSIER_COUNT_AGGREGATION)?.Value ?? 0),
                PageCount = (int)response.Total,
            };
        }

        public List<SearchDocumentStateDto> FindDocumentStates()
        {
            var states = new List<SearchDocumentStateDto>();
            CompositeKey? after = null;
            do
            {
                var response = _client.Value.Search<SearchPageDto>(search => search
                    .Index(PageAlias)
                    .Size(0)
                    .Aggregations(aggregations => aggregations.Composite(OpenSearchConst.DOCUMENT_COUNT_AGGREGATION, documents => documents
                        .Size(OpenSearchConst.STATE_BATCH_SIZE)
                        .After(after)
                        .Sources(sources => sources.Terms(nameof(SearchPageDto.DocumentId), source => source.Field(page => page.DocumentId)))
                        .Aggregations(pages => pages.TopHits(OpenSearchConst.PAGES_INNER_HITS, hits => hits
                            .Size(1)
                            .Source(source => source.Excludes(fields => fields.Field(page => page.Content)))))))
                    .RequestConfiguration(WriteTimeout));
                EnsureValid(response);
                var composite = response.Aggregations.Composite(OpenSearchConst.DOCUMENT_COUNT_AGGREGATION);
                states.AddRange(composite.Buckets.Select(bucket => new SearchDocumentStateDto
                {
                    Page = bucket.TopHits(OpenSearchConst.PAGES_INNER_HITS).Documents<SearchPageDto>().First(),
                    PageCount = (int)(bucket.DocCount ?? 0),
                }));
                after = composite.AfterKey;
            }
            while (after != null);
            return states;
        }

        private void CreateIndex(string indexName, Func<AliasesDescriptor, IPromise<IAliases>> aliases)
        {
            var response = _client.Value.Indices.Create(indexName, index => index
                .Aliases(aliases)
                .Settings(settings => settings
                    .NumberOfShards(1)
                    .NumberOfReplicas(0)
                    .Analysis(analysis => analysis
                        .CharFilters(filters => filters
                            .Mapping(OpenSearchConst.CHAR_FILTER_TONE, filter => filter.Mappings(OpenSearchConst.TONE_MAPPINGS))
                            .Mapping(OpenSearchConst.CHAR_FILTER_SPACE, filter => filter.Mappings(OpenSearchConst.SPACE_MAPPINGS)))
                        .TokenFilters(filters => filters
                            .StemmerOverride(OpenSearchConst.FILTER_I_Y, filter => filter.Rules(OpenSearchConst.I_Y_RULES))
                            .SynonymGraph(OpenSearchConst.FILTER_ABBREVIATION, filter => filter.Synonyms(OpenSearchConst.ABBREVIATIONS.Concat(OpenSearchConst.ACCENTED_ABBREVIATIONS)))
                            .SynonymGraph(OpenSearchConst.FILTER_ABBREVIATION_FOLD, filter => filter.Synonyms(OpenSearchConst.ABBREVIATIONS)))
                        .Normalizers(normalizers => normalizers.Custom(OpenSearchConst.NORMALIZER_CODE, normalizer => normalizer.CharFilters(OpenSearchConst.CHAR_FILTER_SPACE).Filters(OpenSearchConst.ICU_FOLDING)))
                        // Viết tắt chỉ áp lúc tìm nên thêm từ mới không phải nạp lại dữ liệu
                        .Analyzers(analyzers => analyzers
                            .Custom(OpenSearchConst.ANALYZER_TEXT, analyzer => analyzer
                                .CharFilters(OpenSearchConst.ICU_NORMALIZER, OpenSearchConst.CHAR_FILTER_TONE)
                                .Tokenizer(OpenSearchConst.ICU_TOKENIZER)
                                .Filters(OpenSearchConst.FILTER_I_Y))
                            .Custom(OpenSearchConst.ANALYZER_TEXT_SEARCH, analyzer => analyzer
                                .CharFilters(OpenSearchConst.ICU_NORMALIZER, OpenSearchConst.CHAR_FILTER_TONE)
                                .Tokenizer(OpenSearchConst.ICU_TOKENIZER)
                                .Filters(OpenSearchConst.FILTER_I_Y, OpenSearchConst.FILTER_ABBREVIATION))
                            .Custom(OpenSearchConst.ANALYZER_FOLD, analyzer => analyzer
                                .Tokenizer(OpenSearchConst.ICU_TOKENIZER)
                                .Filters(OpenSearchConst.ICU_FOLDING, OpenSearchConst.FILTER_I_Y))
                            .Custom(OpenSearchConst.ANALYZER_FOLD_SEARCH, analyzer => analyzer
                                .Tokenizer(OpenSearchConst.ICU_TOKENIZER)
                                .Filters(OpenSearchConst.ICU_FOLDING, OpenSearchConst.FILTER_I_Y, OpenSearchConst.FILTER_ABBREVIATION_FOLD)))))
                .Map<SearchPageDto>(map => map
                    .Dynamic(DynamicMapping.Strict)
                    .Properties(properties => properties
                        .Text(field => MapText(field, page => page.Content))
                        .Text(field => MapText(field, page => page.Subject))
                        .Text(field => MapText(field, page => page.OrganName))
                        .Text(field => MapText(field, page => page.TypeName))
                        .Text(field => MapText(field, page => page.Keyword))
                        .Text(field => MapText(field, page => page.DossierTitle))
                        .Text(field => MapText(field, page => page.DossierKeyword))
                        .Keyword(field => field.Name(page => page.DocId).Normalizer(OpenSearchConst.NORMALIZER_CODE))
                        .Keyword(field => field.Name(page => page.FileCode).Normalizer(OpenSearchConst.NORMALIZER_CODE))
                        .Keyword(field => field.Name(page => page.CodeNumber).Normalizer(OpenSearchConst.NORMALIZER_CODE))
                        .Keyword(field => field.Name(page => page.CodeNotation).Normalizer(OpenSearchConst.NORMALIZER_CODE))
                        .Keyword(field => field.Name(page => page.Mode))
                        .Number(field => field.Name(page => page.DocumentId).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.DossierId).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.PageNumber).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.TextSource).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.FondsId).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.GroupId).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.DocumentTypeId).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.Status).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.PublishLevel).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.NationalityScope).Type(NumberType.Integer))
                        .Number(field => field.Name(page => page.OrganizationScope).Type(NumberType.Integer))
                        .Date(field => field.Name(page => page.IssuedDate))
                        .Date(field => field.Name(page => page.SourceDate))))
                .RequestConfiguration(WriteTimeout));
            EnsureValid(response);
        }

        // Tên các bản chỉ mục trang, kèm có được tên thay thế trỏ tới không
        private Dictionary<string, bool> FindPageIndexes()
        {
            var response = _client.Value.Indices.Get(String.Format(OpenSearchConst.PAGE_INDEX_PATTERN_FORMAT, _openSearchSettings.IndexPrefix));
            EnsureValid(response);
            return response.Indices.ToDictionary(index => index.Key.Name, index => index.Value.Aliases.Keys.Any(alias => alias.Name == PageAlias));
        }

        public void SavePages(List<SearchPageDto> pages, string? indexName = null)
        {
            foreach (var batch in pages.Chunk(OpenSearchConst.SAVE_BATCH_SIZE))
            {
                var response = _client.Value.Bulk(bulk => bulk
                    .Index(indexName ?? PageAlias)
                    .IndexMany(batch, (operation, page) => operation.Id(String.Format(OpenSearchConst.PAGE_ID_FORMAT, page.DocumentId, page.PageNumber)))
                    // Trang vừa ghi phải thấy ngay để lệnh gỡ trang chạy liền sau không bỏ sót
                    .Refresh(Refresh.True)
                    .RequestConfiguration(WriteTimeout));
                var rejected = response.ItemsWithErrors.FirstOrDefault();
                if (rejected != null)
                {
                    throw new InvalidOperationException($"OpenSearch page={rejected.Id} {rejected.Error?.Reason}");
                }
                EnsureValid(response);
            }
        }

        public void DeleteDossierPages(int dossierId, List<int> keptDocumentIds)
        {
            EnsureValid(_client.Value.DeleteByQuery<SearchPageDto>(delete => delete
                .Index(PageAlias)
                .Query(query => query.Bool(filter => filter
                    .Filter(must => must.Term(page => page.DossierId, dossierId))
                    .MustNot(not => not.Terms(terms => terms.Field(page => page.DocumentId).Terms(keptDocumentIds)))))
                .Refresh(Refresh.True)
                .RequestConfiguration(WriteTimeout)));
        }

        // Người dùng đang chờ kết quả nên giữ thời gian chờ ngắn
        public void DeleteDocumentPages(List<int> documentIds)
        {
            EnsureValid(_client.Value.DeleteByQuery<SearchPageDto>(delete => delete
                .Index(PageAlias)
                .Query(query => query.Terms(terms => terms.Field(page => page.DocumentId).Terms(documentIds)))
                .Refresh(Refresh.True)));
        }

        public SearchPageResultDto SearchPages(SearchPageQueryDto query)
        {
            if (query.Skip + query.Take > OpenSearchConst.MAX_RESULT_WINDOW)
            {
                return new SearchPageResultDto { Total = OpenSearchConst.MAX_RESULT_WINDOW };
            }
            var filters = new List<QueryContainer> { new TermQuery { Field = FieldOf(page => page.Status), Value = ArchiveConst.STATUS_ACTIVE } };
            if (query.FondsId != null)
            {
                filters.Add(new TermQuery { Field = FieldOf(page => page.FondsId), Value = query.FondsId });
            }
            if (query.GroupIds != null)
            {
                filters.Add(new TermsQuery { Field = FieldOf(page => page.GroupId), Terms = query.GroupIds.Cast<object>() });
            }
            if (query.DocumentTypeId != null)
            {
                filters.Add(new TermQuery { Field = FieldOf(page => page.DocumentTypeId), Value = query.DocumentTypeId });
            }
            if (query.FromYear is >= 1 and <= 9999)
            {
                filters.Add(new DateRangeQuery { Field = FieldOf(page => page.IssuedDate), GreaterThanOrEqualTo = new DateTime(query.FromYear.Value, 1, 1) });
            }
            if (query.ToYear is >= 1 and <= 9998)
            {
                filters.Add(new DateRangeQuery { Field = FieldOf(page => page.IssuedDate), LessThan = new DateTime(query.ToYear.Value + 1, 1, 1) });
            }
            // Chữ của tài liệu: độc giả chỉ tìm được ở hồ sơ công bố toàn văn
            var contentFilters = new List<QueryContainer>();
            if (query.Reader != null)
            {
                filters.AddRange(MatchReader(query.Reader));
                contentFilters.Add(new TermQuery { Field = FieldOf(page => page.PublishLevel), Value = PublishConst.LEVEL_FULL_TEXT });
            }

            var metadata = new List<QueryContainer>
            {
                MatchText(query.Keyword, OpenSearchConst.BOOST_SUBJECT, page => page.Subject),
                MatchPhrase(query.Keyword, OpenSearchConst.BOOST_SUBJECT, page => page.Subject),
                MatchText(query.Keyword, OpenSearchConst.BOOST_METADATA, page => page.DossierTitle, page => page.OrganName, page => page.TypeName,
                    page => page.Keyword, page => page.DossierKeyword),
            };
            foreach (var code in new[] { FieldOf(page => page.DocId), FieldOf(page => page.FileCode), FieldOf(page => page.CodeNumber), FieldOf(page => page.CodeNotation) })
            {
                metadata.Add(new TermQuery { Field = code, Value = query.Keyword, Boost = OpenSearchConst.BOOST_CODE });
            }
            // "15/PA-STC" là số 15, ký hiệu PA-STC; nhận cả khi nằm trong câu ("quyết định số 15/PA-STC")
            var numberAndNotation = CodeRegex().Match(query.Keyword);
            if (numberAndNotation.Success)
            {
                metadata.Add(new BoolQuery
                {
                    Boost = OpenSearchConst.BOOST_CODE,
                    Must =
                    [
                        new TermQuery { Field = FieldOf(page => page.CodeNumber), Value = numberAndNotation.Groups[1].Value },
                        new TermQuery { Field = FieldOf(page => page.CodeNotation), Value = numberAndNotation.Groups[2].Value },
                    ],
                });
            }
            var response = _client.Value.Search<SearchPageDto>(new SearchRequest<SearchPageDto>(PageAlias)
            {
                From = query.Skip,
                Size = query.Take,
                Source = new SourceFilter { Includes = FieldOf(page => page.DocumentId) },
                Query = new BoolQuery
                {
                    Filter = filters,
                    MinimumShouldMatch = 1,
                    Should =
                    [
                        new BoolQuery { Name = OpenSearchConst.METADATA_QUERY_NAME, Should = metadata, MinimumShouldMatch = 1 },
                        new BoolQuery
                        {
                            Filter = contentFilters,
                            Must = [MatchText(query.Keyword, OpenSearchConst.BOOST_CONTENT, page => page.Content)],
                            Should =
                            [
                                MatchPhrase(query.Keyword, OpenSearchConst.BOOST_CONTENT, page => page.Content),
                            ],
                        },
                    ],
                },
                Highlight = Highlight(page => page.Subject, 0),
                Collapse = new FieldCollapse
                {
                    Field = FieldOf(page => page.DocumentId),
                    InnerHits = new InnerHits
                    {
                        Name = OpenSearchConst.PAGES_INNER_HITS,
                        Size = OpenSearchConst.PAGES_PER_DOCUMENT,
                        Source = new SourceFilter { Includes = FieldOf(page => page.PageNumber) },
                        Highlight = Highlight(page => page.Content, 1),
                    },
                },
                Aggregations = new CardinalityAggregation(OpenSearchConst.DOCUMENT_COUNT_AGGREGATION, FieldOf(page => page.DocumentId))
                {
                    PrecisionThreshold = OpenSearchConst.DOCUMENT_COUNT_PRECISION,
                },
            });
            EnsureValid(response);
            return new SearchPageResultDto
            {
                Total = (int)Math.Min(response.Aggregations.Cardinality(OpenSearchConst.DOCUMENT_COUNT_AGGREGATION)?.Value ?? 0, OpenSearchConst.MAX_RESULT_WINDOW),
                Documents = response.Hits.Select(hit => new SearchDocumentHitDto
                {
                    DocumentId = hit.Source.DocumentId,
                    MatchedMetadata = hit.MatchedQueries.Contains(OpenSearchConst.METADATA_QUERY_NAME),
                    SubjectHighlight = ReadHighlight(hit.Highlight),
                    // Trang chỉ khớp ở đặc tả không có đoạn trích
                    Pages = hit.InnerHits[OpenSearchConst.PAGES_INNER_HITS].Hits.Hits
                        .Select(page => new SearchPageHitDto { PageNumber = page.Source.As<SearchPageDto>().PageNumber, Highlight = ReadHighlight(page.Highlight) ?? String.Empty })
                        .Where(page => page.Highlight.Length > 0).OrderBy(page => page.PageNumber).ToList(),
                }).ToList(),
            };
        }

        public List<int> SuggestDossiers(string keyword, SearchReaderScopeDto? reader, int take)
        {
            return Suggest(keyword, reader, take, page => page.DossierTitle, page => page.DossierId).Select(page => page.DossierId).ToList();
        }

        public List<int> SuggestDocuments(string keyword, SearchReaderScopeDto? reader, int take)
        {
            return Suggest(keyword, reader, take, page => page.Subject, page => page.DocumentId).Select(page => page.DocumentId).ToList();
        }

        private List<SearchPageDto> Suggest(string keyword, SearchReaderScopeDto? reader, int take, Expression<Func<SearchPageDto, object?>> name,
            Expression<Func<SearchPageDto, object?>> groupBy)
        {
            var filters = new List<QueryContainer> { new TermQuery { Field = FieldOf(page => page.Status), Value = ArchiveConst.STATUS_ACTIVE } };
            if (reader != null)
            {
                filters.AddRange(MatchReader(reader));
            }
            var response = _client.Value.Search<SearchPageDto>(new SearchRequest<SearchPageDto>(PageAlias)
            {
                RequestConfiguration = new RequestConfiguration { RequestTimeout = TimeSpan.FromSeconds(OpenSearchConst.SUGGEST_TIMEOUT_SECONDS) },
                Size = take,
                Source = new SourceFilter { Includes = FieldOf(groupBy) },
                Query = new BoolQuery
                {
                    Filter = filters,
                    MinimumShouldMatch = 1,
                    // Dùng bộ tách chữ lúc lưu: mở rộng viết tắt làm hỏng việc khớp chữ cuối đang gõ dở
                    Should =
                    [
                        new MatchPhrasePrefixQuery { Field = FieldOf(name), Query = keyword, Analyzer = OpenSearchConst.ANALYZER_TEXT, MaxExpansions = OpenSearchConst.SUGGEST_MAX_EXPANSIONS },
                        new MatchPhrasePrefixQuery { Field = FoldOf(name), Query = keyword, Analyzer = OpenSearchConst.ANALYZER_FOLD, MaxExpansions = OpenSearchConst.SUGGEST_MAX_EXPANSIONS },
                    ],
                },
                Collapse = new FieldCollapse { Field = FieldOf(groupBy) },
            });
            EnsureValid(response);
            return response.Documents.ToList();
        }

        // Độc giả chỉ thấy hồ sơ công bố từ mục lục, đúng khoanh vùng
        private static List<QueryContainer> MatchReader(SearchReaderScopeDto reader)
        {
            return
            [
                new NumericRangeQuery { Field = FieldOf(page => page.PublishLevel), GreaterThanOrEqualTo = PublishConst.LEVEL_CATALOG },
                MatchScope(FieldOf(page => page.NationalityScope), reader.Nationality),
                MatchScope(FieldOf(page => page.OrganizationScope), reader.Organization),
            ];
        }

        private static Field FieldOf(Expression<Func<SearchPageDto, object?>> name)
        {
            return new Field(name);
        }

        private static Field FoldOf(Expression<Func<SearchPageDto, object?>> name)
        {
            return new Field(name.AppendSuffix(OpenSearchConst.FOLD_FIELD));
        }

        // Khoanh vùng trống là công bố cho cả hai nhóm
        private static BoolQuery MatchScope(Field field, int value)
        {
            return new BoolQuery
            {
                MinimumShouldMatch = 1,
                Should = [new TermQuery { Field = field, Value = value }, new BoolQuery { MustNot = [new ExistsQuery { Field = field }] }],
            };
        }

        // Cụm có từ viết tắt ("thủ tục hành chính") bị buộc khớp nguyên cụm, nhận dạng sai một chữ là mất.
        // Nên tìm thêm lượt không đổi viết tắt, lấy điểm của lượt cao nhất
        private static DisMaxQuery MatchText(string keyword, double boost, params Expression<Func<SearchPageDto, object?>>[] names)
        {
            return new DisMaxQuery
            {
                Queries =
                [
                    new MultiMatchQuery
                    {
                        Query = keyword,
                        MinimumShouldMatch = OpenSearchConst.MINIMUM_SHOULD_MATCH,
                        Fields = names.SelectMany(name => AccentedAndFold(name, boost)).ToArray(),
                    },
                    new MultiMatchQuery
                    {
                        Query = keyword,
                        Analyzer = OpenSearchConst.ANALYZER_TEXT,
                        MinimumShouldMatch = OpenSearchConst.MINIMUM_SHOULD_MATCH,
                        Fields = names.Select(name => AccentedAndFold(name, boost)[0]).ToArray(),
                    },
                    new MultiMatchQuery
                    {
                        Query = keyword,
                        Analyzer = OpenSearchConst.ANALYZER_FOLD,
                        MinimumShouldMatch = OpenSearchConst.MINIMUM_SHOULD_MATCH,
                        Fields = names.Select(name => AccentedAndFold(name, boost)[1]).ToArray(),
                    },
                ],
            };
        }

        // Cộng điểm khi các từ đứng gần nhau đúng thứ tự: "nghị định" xếp trên "đề nghị ... quyết định"
        private static MultiMatchQuery MatchPhrase(string keyword, double boost, Expression<Func<SearchPageDto, object?>> name)
        {
            return new MultiMatchQuery
            {
                Query = keyword,
                Type = TextQueryType.Phrase,
                Slop = OpenSearchConst.PHRASE_SLOP,
                Fields = AccentedAndFold(name, boost),
            };
        }

        private static Field[] AccentedAndFold(Expression<Func<SearchPageDto, object?>> name, double boost)
        {
            return [new Field(name, boost), new Field(name.AppendSuffix(OpenSearchConst.FOLD_FIELD), boost * OpenSearchConst.FOLD_BOOST_RATIO)];
        }

        // Mã hoá HTML phần chữ gốc nên giao diện hiện được thẻ mark mà không chạy mã nằm trong tài liệu
        private static Highlight Highlight(Expression<Func<SearchPageDto, object?>> name, int fragments)
        {
            var highlightField = new HighlightField { NumberOfFragments = fragments, FragmentSize = OpenSearchConst.HIGHLIGHT_FRAGMENT_SIZE };
            return new Highlight
            {
                Encoder = HighlighterEncoder.Html,
                PreTags = [OpenSearchConst.HIGHLIGHT_PRE_TAG],
                PostTags = [OpenSearchConst.HIGHLIGHT_POST_TAG],
                Fields = new Dictionary<Field, IHighlightField>
                {
                    [FieldOf(name)] = highlightField,
                    [FoldOf(name)] = highlightField,
                },
            };
        }

        // Lấy bản tô được nhiều từ nhất (gõ không dấu thì bản bỏ dấu tô đủ hơn), bằng nhau thì bản đúng dấu; gộp các từ khớp liền nhau vào một thẻ
        private static string? ReadHighlight(IReadOnlyDictionary<string, IReadOnlyCollection<string>> highlights)
        {
            var text = highlights.OrderBy(h => h.Key.EndsWith(OpenSearchConst.FOLD_FIELD)).SelectMany(h => h.Value)
                .MaxBy(fragment => fragment.Split(OpenSearchConst.HIGHLIGHT_PRE_TAG).Length);
            return text == null ? null : AdjacentMarkRegex().Replace(WhitespaceRegex().Replace(text, " "), " ").Trim();
        }

        // Số (có thể kèm một chữ cái: 325a), dấu gạch chéo, ký hiệu gồm các cụm nối bằng "-" hoặc "/"
        [GeneratedRegex(@"(\d+\p{L}?)\s*/\s*([\p{L}\d&]+(?:\s*[-/]\s*[\p{L}\d&]+)*)")]
        private static partial Regex CodeRegex();

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();

        [GeneratedRegex("</mark> <mark>")]
        private static partial Regex AdjacentMarkRegex();

        private string PageAlias => String.Format(OpenSearchConst.PAGE_ALIAS_FORMAT, _openSearchSettings.IndexPrefix);

        private static IRequestConfiguration WriteTimeout(RequestConfigurationDescriptor request)
        {
            return request.RequestTimeout(TimeSpan.FromSeconds(OpenSearchConst.WRITE_TIMEOUT_SECONDS));
        }

        private static void EnsureValid(IResponse response)
        {
            if (!response.IsValid)
            {
                throw new InvalidOperationException($"OpenSearch http={response.ApiCall?.HttpStatusCode} {response.ServerError?.Error?.Reason}", response.OriginalException);
            }
        }

        // Giữ cả bản có dấu và bản bỏ dấu: bản quét hay sai dấu vẫn tìm ra, trang đúng dấu được điểm cao hơn
        private static TextPropertyDescriptor<SearchPageDto> MapText(TextPropertyDescriptor<SearchPageDto> field, Expression<Func<SearchPageDto, string?>> name)
        {
            return field.Name(name)
                .Analyzer(OpenSearchConst.ANALYZER_TEXT)
                .SearchAnalyzer(OpenSearchConst.ANALYZER_TEXT_SEARCH)
                .Fields(fields => fields.Text(fold => fold.Name(OpenSearchConst.FOLD_FIELD)
                    .Analyzer(OpenSearchConst.ANALYZER_FOLD)
                    .SearchAnalyzer(OpenSearchConst.ANALYZER_FOLD_SEARCH)));
        }

        private OpenSearchClient CreateClient()
        {
            var settings = new ConnectionSettings(new Uri(_openSearchSettings.Url))
                .BasicAuthentication(_openSearchSettings.UserName, _openSearchSettings.Password)
                .RequestTimeout(TimeSpan.FromSeconds(OpenSearchConst.REQUEST_TIMEOUT_SECONDS))
                .MaximumRetries(0);
            if (!String.IsNullOrWhiteSpace(_openSearchSettings.CertificateSha256))
            {
                var expectedHash = _openSearchSettings.CertificateSha256.Replace(":", String.Empty).Trim();
                settings = settings.ServerCertificateValidationCallback((_, certificate, _, _) =>
                    certificate != null && certificate.GetCertHashString(HashAlgorithmName.SHA256).Equals(expectedHash, StringComparison.OrdinalIgnoreCase));
            }
            return new OpenSearchClient(settings);
        }
    }
}
