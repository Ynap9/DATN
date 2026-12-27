using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.shared.Constants.Search;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;
using OpenSearch.Client;
using OpenSearch.Net;
using System.Linq.Expressions;
using System.Security.Cryptography;

namespace kho.be.infrastructure.external.Search.Implements
{
    // Client giữ kết nối dùng lại nên đăng ký một bản cho cả tiến trình
    public class OpenSearchExternal : ISearchExternal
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
            var response = _client.Value.Indices.Create(String.Format(OpenSearchConst.PAGE_INDEX_FORMAT, _openSearchSettings.IndexPrefix), index => index
                .Aliases(aliases => aliases.Alias(PageAlias))
                .Settings(settings => settings
                    .NumberOfShards(1)
                    .NumberOfReplicas(0)
                    .Analysis(analysis => analysis
                        .CharFilters(filters => filters.Mapping(OpenSearchConst.CHAR_FILTER_TONE, filter => filter.Mappings(OpenSearchConst.TONE_MAPPINGS)))
                        .TokenFilters(filters => filters
                            .StemmerOverride(OpenSearchConst.FILTER_I_Y, filter => filter.Rules(OpenSearchConst.I_Y_RULES))
                            .SynonymGraph(OpenSearchConst.FILTER_ABBREVIATION, filter => filter.Synonyms(OpenSearchConst.ABBREVIATIONS.Concat(OpenSearchConst.ACCENTED_ABBREVIATIONS)))
                            .SynonymGraph(OpenSearchConst.FILTER_ABBREVIATION_FOLD, filter => filter.Synonyms(OpenSearchConst.ABBREVIATIONS)))
                        .Normalizers(normalizers => normalizers.Custom(OpenSearchConst.NORMALIZER_CODE, normalizer => normalizer.Filters(OpenSearchConst.ICU_FOLDING)))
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
                        .Date(field => field.Name(page => page.SourceDate)))));
            EnsureValid(response);
        }

        public void SavePages(List<SearchPageDto> pages)
        {
            foreach (var batch in pages.Chunk(OpenSearchConst.SAVE_BATCH_SIZE))
            {
                var response = _client.Value.Bulk(bulk => bulk
                    .Index(PageAlias)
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

        private string PageAlias => String.Format(OpenSearchConst.PAGE_ALIAS_FORMAT, _openSearchSettings.IndexPrefix);

        private static IRequestConfiguration WriteTimeout(RequestConfigurationDescriptor request)
        {
            return request.RequestTimeout(TimeSpan.FromSeconds(OpenSearchConst.WRITE_TIMEOUT_SECONDS));
        }

        private static void EnsureValid(ResponseBase response)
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
