using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Archive.Implements
{
    // Tìm trong nội dung văn bản, dùng chung cho độc giả và cán bộ; nơi gọi quyết định hồ sơ nào được thấy
    public class FullTextSearchService : BaseService, IFullTextSearchService
    {
        private readonly ISearchExternal _searchExternal;
        private readonly ISearchKeywordService _searchKeywordService;

        public FullTextSearchService(KhoDbContext khoDbContext, IMapper mapper, ILogger<FullTextSearchService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchExternal searchExternal, ISearchKeywordService searchKeywordService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchExternal = searchExternal;
            _searchKeywordService = searchKeywordService;
        }

        // Không ghi từ khoá vào log ứng dụng. Kết quả luôn kiểm lại quyền bằng DB vì chỉ mục chậm hơn DB tới một phút
        public PagingResult<GetListFullTextDocumentDto> SearchDocuments(FindPagingFullTextDto dto, List<int>? groupIds, ReaderScopeDto? reader, IQueryable<ArchiveDossier> visibleDossiers)
        {
            _logger.LogInformation($"{nameof(SearchDocuments)} fondsId={dto.FondsId}, documentTypeId={dto.DocumentTypeId}, page={dto.PageNumber}, isReader={reader != null}");
            if (String.IsNullOrEmpty(dto.Keyword))
            {
                return new PagingResult<GetListFullTextDocumentDto>();
            }
            var pageSize = dto.PageSize is <= 0 or > ArchiveSearchConst.PAGE_SIZE_MAX ? ArchiveSearchConst.PAGE_SIZE_MAX : dto.PageSize;
            SearchPageResultDto result;
            try
            {
                result = _searchExternal.SearchPages(new SearchPageQueryDto
                {
                    Keyword = StringUtils.Truncate(dto.Keyword, SearchKeywordConst.KEYWORD_MAX_LENGTH),
                    Skip = Math.Max(dto.PageNumber - 1, 0) * pageSize,
                    Take = pageSize,
                    FondsId = dto.FondsId,
                    GroupIds = groupIds,
                    DocumentTypeId = dto.DocumentTypeId,
                    FromYear = dto.FromYear,
                    ToYear = dto.ToYear,
                    Reader = reader,
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(SearchDocuments)}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchUnavailable);
            }

            var documentIds = result.Documents.Select(d => d.DocumentId).ToList();
            var secretDocumentIds = FindSecretDocumentIds(documentIds);
            var documents = (from x in _khoDbContext.ArchiveDocuments
                             join d in visibleDossiers on x.DossierId equals d.Id
                             where documentIds.Contains(x.Id) && !secretDocumentIds.Contains(x.Id) && d.Mode != ArchiveConst.MODE_SECRET
                             select new { x.Id, x.DocId, x.DossierId, d.FileCode, d.Title, d.PublishLevel })
                            .ToDictionary(x => x.Id);
            List<string> fieldCodes = [ArchiveConst.ELEMENT_CODE_NUMBER, ArchiveConst.ELEMENT_CODE_NOTATION, ArchiveConst.ELEMENT_ISSUED_DATE,
                ArchiveConst.ELEMENT_ORGAN_NAME, ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_NUMBER_OF_PAGE];
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && fieldCodes.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value })
                .AsEnumerable().ToLookup(v => (v.DocumentId, v.Code), v => v.Value);
            var items = new List<GetListFullTextDocumentDto>();
            foreach (var hit in result.Documents)
            {
                if (!documents.TryGetValue(hit.DocumentId, out var document))
                {
                    continue;
                }
                // Độc giả chỉ được biết nội dung của hồ sơ công bố toàn văn: mức mục lục thì không trả đoạn trích, và văn bản chỉ khớp ở nội
                // dung thì bỏ hẳn vì sự có mặt trong kết quả đã tiết lộ văn bản chứa từ đó
                var canSeeContent = reader == null || document.PublishLevel == PublishConst.LEVEL_FULL_TEXT;
                if (!canSeeContent && !hit.MatchedMetadata)
                {
                    continue;
                }
                items.Add(new GetListFullTextDocumentDto
                {
                    DocumentId = document.Id,
                    DocId = document.DocId,
                    DossierId = document.DossierId,
                    FileCode = document.FileCode,
                    DossierTitle = document.Title,
                    CodeNumber = values[(document.Id, ArchiveConst.ELEMENT_CODE_NUMBER)].FirstOrDefault(),
                    CodeNotation = values[(document.Id, ArchiveConst.ELEMENT_CODE_NOTATION)].FirstOrDefault(),
                    IssuedDate = values[(document.Id, ArchiveConst.ELEMENT_ISSUED_DATE)].FirstOrDefault(),
                    OrganName = values[(document.Id, ArchiveConst.ELEMENT_ORGAN_NAME)].FirstOrDefault(),
                    Subject = values[(document.Id, ArchiveConst.ELEMENT_SUBJECT)].FirstOrDefault(),
                    SubjectHighlight = hit.SubjectHighlight,
                    NumberOfPage = values[(document.Id, ArchiveConst.ELEMENT_NUMBER_OF_PAGE)].FirstOrDefault(),
                    PublishLevel = document.PublishLevel,
                    PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(document.PublishLevel, String.Empty),
                    Pages = canSeeContent
                        ? hit.Pages.Select(p => new ViewFullTextPageDto { PageNumber = p.PageNumber, Highlight = p.Highlight }).ToList()
                        : [],
                });
            }
            return new PagingResult<GetListFullTextDocumentDto> { Items = items, TotalItems = result.Total };
        }

        // Chữ gợi ý lấy từ DB sau khi kiểm lại quyền
        public List<string> Suggest(string? keyword, ReaderScopeDto? reader, IQueryable<ArchiveDossier> visibleDossiers)
        {
            _logger.LogInformation($"{nameof(Suggest)} isReader={reader != null}");
            keyword = keyword?.Trim();
            if (keyword == null || keyword.Length < SearchKeywordConst.SUGGEST_MIN_LENGTH || keyword.Length > SearchKeywordConst.KEYWORD_MAX_LENGTH)
            {
                return [];
            }
            var suggestions = _searchKeywordService.FindPopular(keyword);
            List<int> dossierIds;
            List<int> documentIds;
            try
            {
                dossierIds = _searchExternal.SuggestDossiers(keyword, reader, SearchKeywordConst.SUGGEST_MAX_ITEMS);
                documentIds = _searchExternal.SuggestDocuments(keyword, reader, SearchKeywordConst.SUGGEST_MAX_ITEMS);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(Suggest)}");
                return suggestions;
            }
            var titles = visibleDossiers.Where(d => dossierIds.Contains(d.Id) && d.Mode != ArchiveConst.MODE_SECRET)
                .Select(d => new { d.Id, d.Title }).ToDictionary(d => d.Id, d => d.Title);
            var secretDocumentIds = FindSecretDocumentIds(documentIds);
            // IgnoreQueryFilters tắt lọc của cả câu truy vấn nên phải tự kiểm Deleted
            var subjects = (from x in _khoDbContext.ArchiveDocuments
                            join d in visibleDossiers on x.DossierId equals d.Id
                            join v in _khoDbContext.ArchiveDocumentDatas on x.Id equals v.DocumentId
                            join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                            where documentIds.Contains(x.Id) && !secretDocumentIds.Contains(x.Id) && !x.Deleted && !d.Deleted
                                && d.Mode != ArchiveConst.MODE_SECRET && f.Code == ArchiveConst.ELEMENT_SUBJECT
                            select new { x.Id, v.Value })
                .AsEnumerable().ToLookup(x => x.Id, x => x.Value);
            var subjectTexts = documentIds.SelectMany(id => subjects[id]).Distinct().ToList();
            var titleCount = Math.Max(SearchKeywordConst.SUGGEST_MAX_TITLES, SearchKeywordConst.SUGGEST_MAX_ITEMS - suggestions.Count - subjectTexts.Count);
            suggestions.AddRange(dossierIds.Where(titles.ContainsKey).Select(id => titles[id]).Distinct().Take(titleCount));
            suggestions.AddRange(subjectTexts);
            return suggestions.Where(text => !String.IsNullOrWhiteSpace(text)).Select(VietnameseTextUtils.CollapseSpaces)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(SearchKeywordConst.SUGGEST_MAX_ITEMS).ToList();
        }

        // Văn bản có chế độ sử dụng riêng: hồ sơ không Mật vẫn có thể có văn bản Mật
        private List<int> FindSecretDocumentIds(List<int> documentIds)
        {
            return (from v in _khoDbContext.ArchiveDocumentDatas
                    join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                    where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_MODE && v.Value == ArchiveConst.MODE_SECRET
                    select v.DocumentId).ToList();
        }
    }
}
