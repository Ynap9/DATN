using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Usage.Dtos.ArchiveSearch;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace kho.be.applications.Module.Usage.Implements
{
    // Tra cứu cho độc giả (NĐ 113 Đ19): chỉ đọc, chỉ hồ sơ Đang lưu đã công bố từ mục lục trở lên và khớp khoanh vùng cả hai trục
    public class ArchiveSearchService : BaseService, IArchiveSearchService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IReadingCopyPdfExternal _readingCopyPdfExternal;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IAccessLogService _accessLogService;
        private readonly IFullTextSearchService _fullTextSearchService;
        private readonly ISearchKeywordService _searchKeywordService;
        private readonly ArchiveSettings _archiveSettings;

        public ArchiveSearchService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveSearchService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IReadingCopyPdfExternal readingCopyPdfExternal, IPackageConfigService packageConfigService,
            IAccessLogService accessLogService, IFullTextSearchService fullTextSearchService, ISearchKeywordService searchKeywordService, IOptions<ArchiveSettings> archiveSettings)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _readingCopyPdfExternal = readingCopyPdfExternal;
            _packageConfigService = packageConfigService;
            _accessLogService = accessLogService;
            _fullTextSearchService = fullTextSearchService;
            _searchKeywordService = searchKeywordService;
            _archiveSettings = archiveSettings.Value;
        }

        // Tìm hồ sơ công bố theo từ khoá (mã, tiêu đề hồ sơ, trích yếu văn bản), phông, khoảng năm (giao nhau), loại, chuyên đề công khai; sắp theo mã
        public PagingResult<GetListPublicDossierDto> SearchDossiers(FindPagingPublicDossierDto dto)
        {
            // Không ghi từ khoá vào log ứng dụng
            _logger.LogInformation($"{nameof(SearchDossiers)} fondsId={dto.FondsId}, topicId={dto.TopicId}, page={dto.PageNumber}");
            // API mở cho độc giả: Paging coi cỡ trang -1 là lấy hết, nên chặn trần để không tải cả mục lục công bố một lượt
            if (dto.PageSize <= 0 || dto.PageSize > ArchiveSearchConst.PAGE_SIZE_MAX)
            {
                dto.PageSize = ArchiveSearchConst.PAGE_SIZE_MAX;
            }
            var scope = FindCurrentReaderScope();
            var keyword = StringUtils.Truncate(dto.Keyword ?? String.Empty, SearchKeywordConst.KEYWORD_MAX_LENGTH);
            var subjectFieldIds = String.IsNullOrEmpty(keyword)
                ? []
                : _khoDbContext.DocumentFields.IgnoreQueryFilters().Where(f => f.Code == ArchiveConst.ELEMENT_SUBJECT).Select(f => f.Id).ToList();
            // Chuyên đề không công khai hoặc không khớp khoanh vùng thì coi như không có, kết quả rỗng.
            // IgnoreQueryFilters của phông bên dưới tắt lọc cả câu truy vấn, nên chuyên đề, liên kết, văn bản tự kiểm Deleted
            var dossiers = FindPublicDossierQuery(scope);
            if (dto.TopicId != null)
            {
                var topicDossierIds = from t in FindPublicTopicQuery(scope)
                                      join td in _khoDbContext.TopicDossiers on t.Id equals td.TopicId
                                      where t.Id == dto.TopicId && !t.Deleted && !td.Deleted
                                      select td.DossierId;
                dossiers = dossiers.Where(d => topicDossierIds.Contains(d.Id));
            }
            var query = from d in dossiers
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        where (dto.FondsId == null || d.FondsId == dto.FondsId)
                            && (dto.Kind == null || d.Kind == dto.Kind)
                            && (dto.FromYear == null || ((d.EndDate ?? d.StartDate) != null && (d.EndDate ?? d.StartDate)!.Value.Year >= dto.FromYear))
                            && (dto.ToYear == null || ((d.StartDate ?? d.EndDate) != null && (d.StartDate ?? d.EndDate)!.Value.Year <= dto.ToYear))
                            && (String.IsNullOrEmpty(keyword) || d.FileCode.Contains(keyword) || d.Title.Contains(keyword)
                                || _khoDbContext.ArchiveDocuments.Any(x => x.DossierId == d.Id && !x.Deleted
                                    && _khoDbContext.ArchiveDocumentDatas.Any(v => v.DocumentId == x.Id && subjectFieldIds.Contains(v.FieldId) && v.ShortValue.Contains(keyword))))
                        orderby d.FileCode, d.Id
                        select new GetListPublicDossierDto
                        {
                            Id = d.Id,
                            FileCode = d.FileCode,
                            Title = d.Title,
                            FondsName = f.Name,
                            FromYear = d.StartDate != null ? d.StartDate.Value.Year : null,
                            ToYear = d.EndDate != null ? d.EndDate.Value.Year : null,
                            Kind = d.Kind,
                            PublishLevel = d.PublishLevel,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.KindName = ArchiveConst.KIND_NAMES.GetValueOrDefault(item.Kind, String.Empty);
                item.PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(item.PublishLevel, String.Empty);
            }
            _searchKeywordService.Add(keyword, SearchKeywordConst.TAB_DOSSIER, dto.PageNumber, total);
            return new PagingResult<GetListPublicDossierDto> { Items = items, TotalItems = total };
        }

        // Tìm trong nội dung văn bản của hồ sơ công bố; mức mục lục chỉ khớp theo đặc tả
        public PagingResult<GetListFullTextDocumentDto> SearchFullText(FindPagingFullTextDto dto)
        {
            _logger.LogInformation($"{nameof(SearchFullText)} fondsId={dto.FondsId}, documentTypeId={dto.DocumentTypeId}, page={dto.PageNumber}");
            var scope = FindCurrentReaderScope();
            var result = _fullTextSearchService.SearchDocuments(dto, null, scope, FindPublicDossierQuery(scope));
            _searchKeywordService.Add(dto.Keyword, SearchKeywordConst.TAB_CONTENT, dto.PageNumber, result.TotalItems);
            return result;
        }

        public List<string> Suggest(string? keyword)
        {
            _logger.LogInformation($"{nameof(Suggest)}");
            var scope = FindCurrentReaderScope();
            return _fullTextSearchService.Suggest(keyword, scope, FindPublicDossierQuery(scope));
        }

        // Thông tin hồ sơ công bố cho độc giả, không có dữ liệu quản lý nội bộ (người nạp, lần nộp, cảnh báo, AIP, lịch sử sửa, PREMIS)
        public FindPublicDossierByIdDto FindPublicDossier(int id)
        {
            _logger.LogInformation($"{nameof(FindPublicDossier)} id={id}");
            var item = (from d in FindPublicDossierQuery(FindCurrentReaderScope())
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        where d.Id == id
                        select new { Dossier = d, FondsName = f.Name })
                       .FirstOrDefault()
                       ?? throw new UserFriendlyException(ErrorCodes.UsageErrorSearchDossierNotFound);
            var dossier = item.Dossier;
            var codeGroups = _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, [PackageSchemaConst.METADATA_PACKAGE])
                .Schemas.First().Fields.Where(f => f.CodeGroup != null).ToDictionary(f => f.ElementName, f => f.CodeGroup!);
            var codeNames = _packageConfigService.FindCodeNames(codeGroups.Values.Distinct().ToList());
            var languageGroup = codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_LANGUAGE);
            return new FindPublicDossierByIdDto
            {
                Id = dossier.Id,
                FileCode = dossier.FileCode,
                Title = dossier.Title,
                FondsName = item.FondsName,
                StartDate = dossier.StartDate,
                EndDate = dossier.EndDate,
                Kind = dossier.Kind,
                KindName = ArchiveConst.KIND_NAMES.GetValueOrDefault(dossier.Kind, String.Empty),
                TotalDoc = dossier.TotalDoc,
                NumberOfPage = dossier.NumberOfPage,
                LanguageName = String.IsNullOrEmpty(dossier.Language) ? null
                    : String.Join(", ", dossier.Language.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                        .Select(code => _packageConfigService.FindCodeName(codeNames, languageGroup, code) ?? code)),
                Keyword = dossier.Keyword,
                ModeName = _packageConfigService.FindCodeName(codeNames, codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_MODE), dossier.Mode) ?? dossier.Mode,
                PublishLevel = dossier.PublishLevel,
                PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(dossier.PublishLevel, String.Empty),
            };
        }

        // Mục lục văn bản của hồ sơ công bố: số thứ tự, số ký hiệu, ngày, trích yếu, số trang
        public List<GetListPublicDocumentDto> FindPublicDocuments(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindPublicDocuments)} dossierId={dossierId}");
            if (!FindPublicDossierQuery(FindCurrentReaderScope()).Any(d => d.Id == dossierId))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchDossierNotFound);
            }
            var items = _khoDbContext.ArchiveDocuments.Where(x => x.DossierId == dossierId).OrderBy(x => x.OrderNo).ThenBy(x => x.Id)
                .Select(x => new GetListPublicDocumentDto { Id = x.Id, DocId = x.DocId, OrderNo = x.OrderNo })
                .ToList();
            var documentIds = items.Select(i => i.Id).ToList();
            List<string> fieldCodes = [ArchiveConst.ELEMENT_CODE_NUMBER, ArchiveConst.ELEMENT_CODE_NOTATION, ArchiveConst.ELEMENT_ISSUED_DATE,
                ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_NUMBER_OF_PAGE];
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && fieldCodes.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value })
                         .AsEnumerable()
                         .GroupBy(v => v.DocumentId)
                         .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
            foreach (var item in items)
            {
                var documentValues = values.GetValueOrDefault(item.Id);
                item.CodeNumber = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_CODE_NUMBER);
                item.CodeNotation = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_CODE_NOTATION);
                item.IssuedDate = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_ISSUED_DATE);
                item.Subject = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_SUBJECT);
                item.NumberOfPage = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE);
            }
            return items;
        }

        // Bản đọc toàn văn (TT05 Đ37): tải PDF gốc, đóng tên lưu trữ ở lề dưới mọi trang, trả luồng PDF; không trả URL tạm vì URL tạm tải được bản gốc,
        // không lưu bản đọc. Mỗi lần mở ghi một dòng nhật ký truy cập
        public async Task<ViewReadingCopyDto> FindPublicReadingCopy(int documentId)
        {
            _logger.LogInformation($"{nameof(FindPublicReadingCopy)} documentId={documentId}");
            var document = (from x in _khoDbContext.ArchiveDocuments
                            join d in FindPublicDossierQuery(FindCurrentReaderScope()) on x.DossierId equals d.Id
                            where x.Id == documentId
                            select new { x.ObjectKey, x.DocId, x.DossierId, d.PublishLevel })
                           .FirstOrDefault()
                           ?? throw new UserFriendlyException(ErrorCodes.UsageErrorSearchDocumentNotFound);
            if (document.PublishLevel != PublishConst.LEVEL_FULL_TEXT)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchCatalogOnly);
            }
            // Bản đọc thiếu tên cơ quan lưu trữ là trái Đ37.3 nên không tạo
            if (String.IsNullOrWhiteSpace(_archiveSettings.Name))
            {
                _logger.LogError($"{nameof(FindPublicReadingCopy)} {ArchiveSearchConst.ARCHIVE_NAME_MISSING_LOG}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchReadingCopyFailed);
            }
            byte[] original;
            try
            {
                original = await _fileStorageExternal.DownloadAsync(document.ObjectKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(FindPublicReadingCopy)} objectKey={document.ObjectKey}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchReadingCopyFailed);
            }
            var content = _readingCopyPdfExternal.AddArchiveName(original, _archiveSettings.Name.Trim());
            _accessLogService.Add(AccessLogConst.ACTION_READER_VIEW, document.DossierId, documentId);
            return new ViewReadingCopyDto { Content = content, FileName = String.Format(ArchiveSearchConst.READING_COPY_FILE_NAME_FORMAT, document.DocId) };
        }

        // Chuyên đề công khai khớp khoanh vùng cho trang đầu tra cứu; số hồ sơ và khoảng năm chỉ tính hồ sơ độc giả thấy được
        public List<GetListPublicTopicDto> FindPublicTopics()
        {
            _logger.LogInformation($"{nameof(FindPublicTopics)}");
            var scope = FindCurrentReaderScope();
            var topics = FindPublicTopicQuery(scope).OrderBy(t => t.Name)
                .Select(t => new GetListPublicTopicDto { Id = t.Id, Name = t.Name, Description = t.Description })
                .ToList();
            var topicIds = topics.Select(t => t.Id).ToList();
            var stats = (from td in _khoDbContext.TopicDossiers
                         join d in FindPublicDossierQuery(scope) on td.DossierId equals d.Id
                         where topicIds.Contains(td.TopicId)
                         group d by td.TopicId into g
                         select new
                         {
                             TopicId = g.Key,
                             Count = g.Count(),
                             FromYear = g.Min(d => d.StartDate),
                             ToYear = g.Max(d => d.EndDate),
                         })
                        .ToDictionary(x => x.TopicId);
            foreach (var topic in topics)
            {
                var stat = stats.GetValueOrDefault(topic.Id);
                topic.DossierCount = stat?.Count ?? 0;
                topic.FromYear = stat?.FromYear?.Year;
                topic.ToYear = stat?.ToYear?.Year;
            }
            return topics;
        }

        // Phông có hồ sơ độc giả thấy được, cho ô lọc phông (độc giả không có quyền xem danh mục phông)
        public List<GetListPublicFondsDto> FindPublicFonds()
        {
            _logger.LogInformation($"{nameof(FindPublicFonds)}");
            var fondsIds = FindPublicDossierQuery(FindCurrentReaderScope()).Select(d => d.FondsId).Distinct();
            return _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => fondsIds.Contains(f.Id)).OrderBy(f => f.Code)
                .Select(f => new GetListPublicFondsDto { Id = f.Id, Code = f.Code, Name = f.Name })
                .ToList();
        }

        // Loại văn bản có trong hồ sơ độc giả thấy được, cho ô lọc loại
        public List<GetListPublicDocumentTypeDto> FindPublicDocumentTypes()
        {
            _logger.LogInformation($"{nameof(FindPublicDocumentTypes)}");
            var typeIds = (from x in _khoDbContext.ArchiveDocuments
                           join d in FindPublicDossierQuery(FindCurrentReaderScope()) on x.DossierId equals d.Id
                           select x.DocumentTypeId).Distinct();
            return _khoDbContext.DocumentTypes.Where(t => typeIds.Contains(t.Id)).OrderBy(t => t.SortOrder).ThenBy(t => t.Code)
                .Select(t => new GetListPublicDocumentTypeDto { Id = t.Id, Code = t.Code, Name = t.Name })
                .ToList();
        }

        // Đối tượng độc giả lấy từ đăng ký đã duyệt của người đang tra cứu; người không có (viên chức, tài khoản cấp tay) coi là trong nước, bên ngoài
        public ReaderScopeDto FindCurrentReaderScope()
        {
            var userId = _requestContext.UserId;
            var scope = userId == null ? null : _khoDbContext.Readers
                .Where(r => r.UserId == userId && r.Status == ReaderConst.STATUS_APPROVED)
                .OrderByDescending(r => r.Id)
                .Select(r => new ReaderScopeDto(r.Nationality, r.OrganizationScope))
                .FirstOrDefault();
            return scope ?? new ReaderScopeDto(ReaderConst.NATIONALITY_DOMESTIC, ReaderConst.ORGANIZATION_EXTERNAL);
        }

        public List<int> FindVisibleDossierIds(List<int> dossierIds)
        {
            return FindPublicDossierQuery(FindCurrentReaderScope()).Where(d => dossierIds.Contains(d.Id)).Select(d => d.Id).ToList();
        }

        // Hồ sơ độc giả thấy được: Đang lưu, mức từ mục lục trở lên, khoanh vùng null (cả hai) hoặc đúng trục của độc giả
        private IQueryable<ArchiveDossier> FindPublicDossierQuery(ReaderScopeDto scope)
        {
            return _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE
                && d.PublishLevel >= PublishConst.LEVEL_CATALOG
                && (d.PublishNationalityScope == null || d.PublishNationalityScope == scope.Nationality)
                && (d.PublishOrganizationScope == null || d.PublishOrganizationScope == scope.Organization));
        }

        // Chuyên đề độc giả thấy được: đang công khai và khoanh vùng null (cả hai) hoặc đúng trục của độc giả
        private IQueryable<Topic> FindPublicTopicQuery(ReaderScopeDto scope)
        {
            return _khoDbContext.Topics.Where(t => t.IsPublic
                && (t.NationalityScope == null || t.NationalityScope == scope.Nationality)
                && (t.OrganizationScope == null || t.OrganizationScope == scope.Organization));
        }
    }
}
