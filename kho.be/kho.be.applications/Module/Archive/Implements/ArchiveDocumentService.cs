using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.shared.Constants.Usage;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Search;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace kho.be.applications.Module.Archive.Implements
{
    public class ArchiveDocumentService : BaseService, IArchiveDocumentService
    {
        private readonly IPackageConfigService _packageConfigService;
        private readonly IFondsService _fondsService;
        private readonly IPermissionService _permissionService;
        private readonly IAccessLogService _accessLogService;
        private readonly IFullTextSearchService _fullTextSearchService;
        private readonly ISearchKeywordService _searchKeywordService;
        private readonly IFileStorageExternal _fileStorageExternal;

        public ArchiveDocumentService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveDocumentService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPackageConfigService packageConfigService, IFondsService fondsService, IPermissionService permissionService, IAccessLogService accessLogService,
            IFullTextSearchService fullTextSearchService, ISearchKeywordService searchKeywordService, IFileStorageExternal fileStorageExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _packageConfigService = packageConfigService;
            _fondsService = fondsService;
            _permissionService = permissionService;
            _accessLogService = accessLogService;
            _fullTextSearchService = fullTextSearchService;
            _searchKeywordService = searchKeywordService;
            _fileStorageExternal = fileStorageExternal;
        }

        // Tìm trong nội dung văn bản của mọi hồ sơ Đang lưu, không xét mức công bố
        public PagingResult<GetListFullTextDocumentDto> SearchFullText(FindPagingArchiveFullTextDto dto)
        {
            _logger.LogInformation($"{nameof(SearchFullText)} fondsId={dto.FondsId}, groupId={dto.GroupId}, documentTypeId={dto.DocumentTypeId}, page={dto.PageNumber}");
            var groupIds = dto.GroupId != null ? _fondsService.FindGroupWithDescendantIds(dto.GroupId.Value) : null;
            var result = _fullTextSearchService.SearchDocuments(dto, groupIds, null, _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE));
            _searchKeywordService.Add(dto.Keyword, SearchKeywordConst.TAB_CONTENT, dto.PageNumber, result.TotalItems);
            return result;
        }

        public List<string> Suggest(string? keyword)
        {
            _logger.LogInformation($"{nameof(Suggest)}");
            return _fullTextSearchService.Suggest(keyword, null, _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE));
        }

        // Tìm văn bản của hồ sơ Đang lưu theo phông / nhóm / loại, từ khoá và điều kiện từng trường; trả cột và giá trị cho đúng trang
        public SearchArchiveDocumentResultDto Search(SearchArchiveDocumentDto dto)
        {
            // Không ghi từ khoá và giá trị điều kiện vào log ứng dụng
            _logger.LogInformation($"{nameof(Search)} fondsId={dto.FondsId}, groupId={dto.GroupId}, documentTypeId={dto.DocumentTypeId}, page={dto.PageNumber}");
            var filterFields = FindFilterFields(new FindArchiveFilterFieldDto { DocumentTypeId = dto.DocumentTypeId }).ToDictionary(f => f.Code);
            var multipleValueCodes = FindTextSchemaFields().Where(f => f.AllowMultipleValues).Select(f => f.ElementName).ToHashSet();
            var groupIds = dto.GroupId != null ? _fondsService.FindGroupWithDescendantIds(dto.GroupId.Value) : null;

            // Văn bản của hồ sơ Xem xét hủy vẫn xem được trong chi tiết hồ sơ nhưng không ra ở tìm kiếm
            var query = from x in _khoDbContext.ArchiveDocuments
                        join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                        where d.Status == ArchiveConst.STATUS_ACTIVE
                            && (dto.FondsId == null || x.FondsId == dto.FondsId)
                            && (groupIds == null || groupIds.Contains(d.GroupId))
                            && (dto.DocumentTypeId == null || x.DocumentTypeId == dto.DocumentTypeId)
                        select x;
            var datas = from v in _khoDbContext.ArchiveDocumentDatas
                        join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                        select new { v.DocumentId, f.Code, v.Value, v.ShortValue, v.DateValue, v.NumberValue };
            var keyword = dto.Keyword?.Trim();
            if (!String.IsNullOrEmpty(keyword))
            {
                // Từ khoá khớp mã văn bản, trích yếu, số hoặc ký hiệu; có "/" thì khớp thêm cặp "số/ký hiệu"
                var separatorIndex = keyword.IndexOf(ArchiveConst.CODE_NUMBER_NOTATION_SEPARATOR);
                var numberPart = separatorIndex > 0 ? keyword[..separatorIndex].Trim() : null;
                var notationPart = separatorIndex > 0 ? keyword[(separatorIndex + 1)..].Trim() : null;
                query = query.Where(x => x.DocId.Contains(keyword)
                    || datas.Any(v => v.DocumentId == x.Id
                        && (v.Code == ArchiveConst.ELEMENT_SUBJECT || v.Code == ArchiveConst.ELEMENT_CODE_NUMBER || v.Code == ArchiveConst.ELEMENT_CODE_NOTATION)
                        && v.Value.Contains(keyword))
                    || (numberPart != null
                        && datas.Any(v => v.DocumentId == x.Id && v.Code == ArchiveConst.ELEMENT_CODE_NUMBER && v.Value == numberPart)
                        && datas.Any(v => v.DocumentId == x.Id && v.Code == ArchiveConst.ELEMENT_CODE_NOTATION && v.Value.Contains(notationPart!))));
            }
            // Mỗi điều kiện là một EXISTS trên giá trị trường cùng mã; toán tử theo kiểu trường: chuỗi chứa / bằng, ngày trong khoảng,
            // số bằng / trong khoảng, danh mục bằng
            foreach (var condition in dto.Conditions)
            {
                if (!filterFields.TryGetValue(condition.FieldCode, out var field))
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorFieldNotFilterable);
                }
                var code = field.Code;
                var value = condition.Value?.Trim();
                if (field.CodeGroup != null || field.DataType == PackageSchemaFieldConst.DATA_TYPE_BOOLEAN)
                {
                    RequireCondition(condition.Operator == ArchiveConst.OPERATOR_EQUALS && !String.IsNullOrEmpty(value));
                    if (multipleValueCodes.Contains(code))
                    {
                        // Trường nhiều giá trị lưu "01,02": khớp từng mã trong chuỗi
                        var wrappedValue = ArchiveConst.MULTIPLE_VALUE_SEPARATOR + value + ArchiveConst.MULTIPLE_VALUE_SEPARATOR;
                        query = query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code
                            && (ArchiveConst.MULTIPLE_VALUE_SEPARATOR + v.ShortValue!.Replace(" ", String.Empty) + ArchiveConst.MULTIPLE_VALUE_SEPARATOR).Contains(wrappedValue)));
                    }
                    else
                    {
                        query = query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.ShortValue == value));
                    }
                }
                else if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_DATE)
                {
                    RequireCondition(condition.Operator == ArchiveConst.OPERATOR_BETWEEN);
                    var fromDate = ParseDate(condition.From);
                    var toDate = ParseDate(condition.To);
                    RequireCondition(fromDate != null || toDate != null);
                    query = query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.DateValue != null
                        && (fromDate == null || v.DateValue >= fromDate) && (toDate == null || v.DateValue <= toDate)));
                }
                else if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER && condition.Operator == ArchiveConst.OPERATOR_EQUALS)
                {
                    var number = ParseNumber(value);
                    RequireCondition(number != null);
                    query = query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.NumberValue == number));
                }
                else if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER)
                {
                    RequireCondition(condition.Operator == ArchiveConst.OPERATOR_BETWEEN);
                    var min = ParseNumber(condition.From);
                    var max = ParseNumber(condition.To);
                    RequireCondition(min != null || max != null);
                    query = query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.NumberValue != null
                        && (min == null || v.NumberValue >= min) && (max == null || v.NumberValue <= max)));
                }
                else
                {
                    RequireCondition(!String.IsNullOrEmpty(value)
                        && (condition.Operator == ArchiveConst.OPERATOR_CONTAINS || condition.Operator == ArchiveConst.OPERATOR_EQUALS));
                    query = condition.Operator == ArchiveConst.OPERATOR_CONTAINS
                        ? query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.Value.Contains(value!)))
                        : query.Where(x => datas.Any(v => v.DocumentId == x.Id && v.Code == code && v.Value == value));
                }
            }

            var total = query.Count();
            var page = (from x in query
                        join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                        orderby d.FileCode, x.OrderNo, x.Id
                        select new { x.Id, x.DossierId, x.DocId, x.DocumentTypeId })
                       .Skip((dto.PageNumber - 1) * dto.PageSize).Take(dto.PageSize).ToList();
            // Cột bảng: chưa chọn loại → 6 cột cố định (số và ký hiệu gộp một cột); chọn loại → trường bật Hiện trên bảng của loại
            List<ArchiveDocumentColumnDto> columns;
            if (dto.DocumentTypeId != null)
            {
                columns = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == dto.DocumentTypeId && f.ShowOnTable)
                    .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
                    .Select(f => new ArchiveDocumentColumnDto { Code = f.Code, Label = f.Label }).ToList();
            }
            else
            {
                var defaultCodes = ArchiveConst.DEFAULT_DOCUMENT_COLUMNS.ToList();
                var labels = _khoDbContext.DocumentFields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05 && defaultCodes.Contains(f.Code))
                    .Select(f => new { f.Code, f.Label }).AsEnumerable()
                    .GroupBy(f => f.Code).ToDictionary(g => g.Key, g => g.First().Label);
                columns = defaultCodes.Select(c => new ArchiveDocumentColumnDto
                {
                    Code = c,
                    Label = c == ArchiveConst.ELEMENT_CODE_NUMBER ? ArchiveConst.CODE_NUMBER_NOTATION_LABEL : labels.GetValueOrDefault(c, c),
                }).ToList();
            }
            var valueCodes = columns.Select(c => c.Code).ToList();
            if (valueCodes.Contains(ArchiveConst.ELEMENT_CODE_NUMBER))
            {
                valueCodes.Add(ArchiveConst.ELEMENT_CODE_NOTATION);
            }
            var documentIds = page.Select(p => p.Id).ToList();
            // Một truy vấn IN lấy giá trị các cột của cả trang
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && valueCodes.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value })
                         .AsEnumerable()
                         .GroupBy(v => v.DocumentId)
                         .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
            var textCodeGroups = FindTextSchemaFields().Where(f => f.CodeGroup != null).ToDictionary(f => f.ElementName, f => f.CodeGroup!);
            var codeNames = _packageConfigService.FindCodeNames(textCodeGroups.Values.Distinct().ToList());
            var rows = page.Select(p =>
            {
                var documentValues = values.GetValueOrDefault(p.Id) ?? [];
                var row = new ArchiveDocumentRowDto { Id = p.Id, DossierId = p.DossierId };
                foreach (var column in columns)
                {
                    var value = documentValues.GetValueOrDefault(column.Code);
                    if (column.Code == ArchiveConst.ELEMENT_DOC_ID)
                    {
                        value = p.DocId;
                    }
                    else if (column.Code == ArchiveConst.ELEMENT_CODE_NUMBER && dto.DocumentTypeId == null)
                    {
                        // Cột "Số, ký hiệu" ghép số và ký hiệu; thiếu một phần thì hiện phần còn lại
                        var notation = documentValues.GetValueOrDefault(ArchiveConst.ELEMENT_CODE_NOTATION);
                        value = String.IsNullOrEmpty(value) || String.IsNullOrEmpty(notation)
                            ? (String.IsNullOrEmpty(value) ? notation : value)
                            : String.Format(ArchiveConst.CODE_NUMBER_NOTATION_FORMAT, value, notation);
                    }
                    else if (value != null && textCodeGroups.TryGetValue(column.Code, out var codeGroup)
                        && _packageConfigService.FindCodeName(codeNames, codeGroup, value) is string name)
                    {
                        // Trường danh mục hiện "mã · tên", không có tên thì giữ mã
                        value = String.Format(ArchiveConst.CODE_NAME_FORMAT, value, name);
                    }
                    row.Values[column.Code] = value;
                }
                return row;
            }).ToList();
            return new SearchArchiveDocumentResultDto { Columns = columns, Rows = rows, TotalItems = total };
        }

        // Trường lọc được: chưa chọn loại → trường TT05 bật Tìm kiếm ở ít nhất một loại; chọn loại → mọi trường bật Tìm kiếm của loại đó
        public List<ViewArchiveFilterFieldDto> FindFilterFields(FindArchiveFilterFieldDto dto)
        {
            _logger.LogInformation($"{nameof(FindFilterFields)} documentTypeId={dto.DocumentTypeId}");
            if (dto.DocumentTypeId != null && !_khoDbContext.DocumentTypes.Any(t => t.Id == dto.DocumentTypeId))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            }
            var textFields = FindTextSchemaFields().ToDictionary(f => f.ElementName);
            var fields = _khoDbContext.DocumentFields
                .Where(f => f.Searchable && (dto.DocumentTypeId == null ? f.Source == DocumentTypeConst.SOURCE_TT05 : f.DocumentTypeId == dto.DocumentTypeId))
                .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
                .Select(f => new { f.Code, f.Label, f.Source, f.DataType })
                .ToList();
            var result = new List<ViewArchiveFilterFieldDto>();
            foreach (var field in fields.GroupBy(f => f.Code).Select(g => g.First()))
            {
                if (field.Source == DocumentTypeConst.SOURCE_TT05)
                {
                    // Kiểu và nhóm mã của trường TT05 lấy theo cấu hình đóng gói SIP_hoso
                    if (!textFields.TryGetValue(field.Code, out var schemaField))
                    {
                        continue;
                    }
                    result.Add(new ViewArchiveFilterFieldDto { Code = field.Code, Label = field.Label, DataType = schemaField.DataType, CodeGroup = schemaField.CodeGroup });
                }
                else
                {
                    result.Add(new ViewArchiveFilterFieldDto { Code = field.Code, Label = field.Label, DataType = field.DataType ?? PackageSchemaFieldConst.DATA_TYPE_TEXT });
                }
            }
            // Trường danh mục kèm danh sách mã để chọn giá trị lọc
            var codeGroups = result.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList();
            var codes = _khoDbContext.PackageCodeValues.Where(c => codeGroups.Contains(c.CodeGroup))
                .OrderBy(c => c.Code)
                .Select(c => new { c.CodeGroup, c.Code, c.Name }).AsEnumerable()
                .GroupBy(c => c.CodeGroup)
                .ToDictionary(g => g.Key, g => g.DistinctBy(c => c.Code).Select(c => new ArchiveFilterCodeDto { Code = c.Code, Name = c.Name }).ToList());
            foreach (var field in result.Where(f => f.CodeGroup != null))
            {
                field.Codes = codes.GetValueOrDefault(field.CodeGroup!) ?? [];
            }
            return result;
        }

        public List<ViewArchiveDocumentTypeDto> FindDocumentTypes()
        {
            _logger.LogInformation($"{nameof(FindDocumentTypes)}");
            return _khoDbContext.DocumentTypes.OrderBy(t => t.SortOrder).ThenBy(t => t.Code)
                .Select(t => new ViewArchiveDocumentTypeDto { Id = t.Id, Code = t.Code, Name = t.Name }).ToList();
        }

        // Lịch sử phiên bản của văn bản: các tệp cũ (ArchiveDocumentVersion) rồi dòng hiện hành
        public List<ViewDocumentVersionDto> FindDocumentVersions(int documentId)
        {
            _logger.LogInformation($"{nameof(FindDocumentVersions)} documentId={documentId}");
            _permissionService.EnsureDocumentVisible(getCurrentUserId(), documentId);
            var document = _khoDbContext.ArchiveDocuments.AsNoTracking().FirstOrDefault(x => x.Id == documentId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            // Dòng ArchiveDocumentVersion lưu tệp cũ kèm lý do / ngày / người của lần thay tệp đó, tức lần tạo ra phiên bản kế tiếp
            var replaced = (from v in _khoDbContext.ArchiveDocumentVersions.AsNoTracking()
                            join u in _khoDbContext.Users.AsNoTracking() on v.CreatedBy equals u.Id into users
                            from u in users.DefaultIfEmpty()
                            where v.DocumentId == documentId
                            orderby v.VersionNo
                            select new { v.Id, v.VersionNo, v.Reason, v.CreatedDate, CreatedByName = u == null ? v.CreatedBy : u.FullName, v.FileSize, v.Sha256 }).ToList();
            var versions = replaced.Select(v => new ViewDocumentVersionDto { VersionId = v.Id, VersionNo = v.VersionNo, FileSize = v.FileSize, Sha256 = v.Sha256 }).ToList();
            versions.Add(new ViewDocumentVersionDto
            {
                VersionNo = replaced.Count == 0 ? 1 : replaced[^1].VersionNo + 1,
                IsCurrent = true,
                FileSize = document.FileSize,
                Sha256 = document.Sha256,
            });
            // Phiên bản đầu là tệp lúc nạp gói
            versions[0].ReasonName = SignatureCheckConst.VERSION_REASON_IMPORT_NAME;
            versions[0].CreatedDate = document.CreatedDate;
            versions[0].CreatedByName = _khoDbContext.Users.Where(u => u.Id == document.CreatedBy).Select(u => u.FullName).FirstOrDefault() ?? document.CreatedBy;
            for (var index = 0; index < replaced.Count; index++)
            {
                versions[index + 1].Reason = replaced[index].Reason;
                versions[index + 1].ReasonName = SignatureCheckConst.VERSION_REASON_NAMES.GetValueOrDefault(replaced[index].Reason);
                versions[index + 1].CreatedDate = replaced[index].CreatedDate;
                versions[index + 1].CreatedByName = replaced[index].CreatedByName;
            }
            versions.Reverse();
            return versions;
        }

        // URL tạm mở PDF phiên bản cũ, ghi nhật ký truy cập như mở văn bản
        public ViewDocumentVersionFileUrlDto FindVersionFileUrl(int versionId)
        {
            _logger.LogInformation($"{nameof(FindVersionFileUrl)} versionId={versionId}");
            var version = _khoDbContext.ArchiveDocumentVersions.AsNoTracking().FirstOrDefault(v => v.Id == versionId)
                ?? throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorVersionNotFound);
            _permissionService.EnsureDocumentVisible(getCurrentUserId(), version.DocumentId);
            var document = (from x in _khoDbContext.ArchiveDocuments.AsNoTracking()
                            join d in _khoDbContext.ArchiveDossiers.AsNoTracking() on x.DossierId equals d.Id
                            where x.Id == version.DocumentId && d.Status != ArchiveConst.STATUS_REJECTED
                            select new { x.DossierId, x.FileName })
                           .FirstOrDefault()
                           ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            _permissionService.EnsureDossierNotDestroyed(document.DossierId);
            _accessLogService.Add(AccessLogConst.ACTION_VIEW_DOCUMENT, document.DossierId, version.DocumentId);
            return new ViewDocumentVersionFileUrlDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(version.ObjectKey, document.FileName,
                    TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = document.FileName,
            };
        }

        // Trường văn bản của cấu hình đóng gói SIP_hoso (kiểu, nhóm mã của trường TT05)
        private List<PackageSchemaField> FindTextSchemaFields()
        {
            return _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, [PackageSchemaConst.METADATA_TEXT]).Schemas.First().Fields;
        }

        // Điều kiện lọc sai toán tử / giá trị theo kiểu trường thì báo 2132
        private static void RequireCondition(bool isValid)
        {
            if (!isValid)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorConditionInvalid);
            }
        }

        // Ngày dd/MM/yyyy như giá trị trong gói; rỗng là không giới hạn đầu đó; sai dạng báo 2132
        private static DateTime? ParseDate(string? value)
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            RequireCondition(DateTime.TryParseExact(value.Trim(), ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date));
            return date;
        }

        // Số dạng 12 hoặc 12.5; rỗng là không giới hạn đầu đó; sai dạng báo 2132
        private static decimal? ParseNumber(string? value)
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            RequireCondition(decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var number));
            return number;
        }
    }
}
