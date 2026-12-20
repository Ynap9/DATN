using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Packaging.Dtos.PackageConfig;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Packaging.Implements
{
    public class PackageConfigService : BaseService, IPackageConfigService
    {
        private readonly IExcelExternal _excelExternal;

        public PackageConfigService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PackageConfigService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IExcelExternal excelExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _excelExternal = excelExternal;
        }

        // Loại gói kèm các schema metadata của loại đó; loại chưa có schema thì ẩn
        public List<GetListPackageTypeDropDownDto> GetPackageTypeDropDown()
        {
            _logger.LogInformation($"{nameof(GetPackageTypeDropDown)}");
            var schemas = _khoDbContext.PackageSchemas.AsNoTracking()
                .OrderBy(s => s.PackageType)
                .ThenBy(s => s.MetadataType)
                .Select(s => new GetListPackageSchemaDropDownDto
                {
                    PackageSchemaId = s.Id,
                    PackageType = s.PackageType,
                    MetadataType = s.MetadataType,
                    Name = s.Name,
                })
                .ToList();
            return PackageConst.PACKAGE_TYPES
                .Select(packageType => new GetListPackageTypeDropDownDto
                {
                    PackageType = packageType,
                    Code = PackageConst.PACKAGE_TYPE_CODES[packageType],
                    Name = PackageConst.PACKAGE_TYPE_NAMES[packageType],
                    Schemas = schemas.Where(s => s.PackageType == packageType).ToList(),
                })
                .Where(p => p.Schemas.Count > 0)
                .ToList();
        }

        // Trường metadata của một loại gói (lọc loại metadata, từ khoá theo tên hiển thị / thẻ), kèm danh mục mã của trường có mã
        public PagingResult<GetListPackageSchemaFieldDto> FindFieldPaging(FindPagingPackageSchemaFieldDto dto)
        {
            _logger.LogInformation($"{nameof(FindFieldPaging)} dto={JsonSerializer.Serialize(dto)}");
            EnsureValidPackageType(dto.PackageType);
            EnsureValidMetadataTypes(dto.MetadataType.HasValue ? [dto.MetadataType.Value] : []);
            var query = from field in _khoDbContext.PackageSchemaFields.AsNoTracking()
                        join schema in _khoDbContext.PackageSchemas.AsNoTracking() on field.PackageSchemaId equals schema.Id
                        where schema.PackageType == dto.PackageType
                            && (dto.MetadataType == null || schema.MetadataType == dto.MetadataType)
                            && (string.IsNullOrEmpty(dto.Keyword) || field.DisplayName.Contains(dto.Keyword) || field.ElementName.Contains(dto.Keyword))
                        orderby schema.MetadataType, field.SortOrder, field.Id
                        select new GetListPackageSchemaFieldDto
                        {
                            Id = field.Id,
                            PackageSchemaId = field.PackageSchemaId,
                            PackageType = schema.PackageType,
                            MetadataType = schema.MetadataType,
                            SchemaName = schema.Name,
                            ElementName = field.ElementName,
                            DisplayName = field.DisplayName,
                            DataType = field.DataType,
                            MaxLength = field.MaxLength,
                            Requirement = field.Requirement,
                            ConditionElement = field.ConditionElement,
                            ConditionValues = field.ConditionValues,
                            CodeGroup = field.CodeGroup,
                            AllowMultipleValues = field.AllowMultipleValues,
                            Description = field.Description,
                            SortOrder = field.SortOrder,
                        };
            var total = query.Count();
            var fields = query.Paging(dto).ToList();

            var codeGroups = fields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList();
            if (codeGroups.Count > 0)
            {
                var codesByGroup = _khoDbContext.PackageCodeValues.AsNoTracking()
                    .Where(c => codeGroups.Contains(c.CodeGroup))
                    .OrderBy(c => c.CodeGroup)
                    .ThenBy(c => c.SortOrder)
                    .ThenBy(c => c.Code)
                    .Select(c => new { c.CodeGroup, c.Code, c.Name })
                    .ToList()
                    .ToLookup(c => c.CodeGroup, c => new GetListPackageCodeValueDto { Code = c.Code, Name = c.Name });
                foreach (var field in fields.Where(f => f.CodeGroup != null))
                {
                    field.Codes = codesByGroup[field.CodeGroup!].ToList();
                }
            }
            return new PagingResult<GetListPackageSchemaFieldDto> { Items = fields, TotalItems = total };
        }

        // File Excel mẫu: mỗi loại metadata chọn là một sheet, cột là tên hiển thị các trường theo thứ tự .xsd
        public ExportFileDto ExportExcelTemplate(ExportPackageExcelTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(ExportExcelTemplate)} dto={JsonSerializer.Serialize(dto)}");
            EnsureValidPackageType(dto.PackageType);
            EnsureValidMetadataTypes(dto.MetadataTypes);

            var sheets = GetTemplateSheets(dto.PackageType, dto.MetadataTypes.Distinct().ToList());
            if (sheets.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorSchemaFieldNotFound);
            }
            return _excelExternal.CreateMultiSheetTemplate(string.Format(PackageConst.EXCEL_TEMPLATE_NAME_FORMAT, PackageConst.PACKAGE_TYPE_CODES[dto.PackageType]), sheets);
        }

        // Sheet mẫu theo loại gói; không truyền loại metadata thì lấy mọi loại
        public List<ExcelSheetTemplateDto> GetTemplateSheets(int packageType, IReadOnlyCollection<int> metadataTypes)
        {
            var headers = (from field in _khoDbContext.PackageSchemaFields.AsNoTracking()
                           join schema in _khoDbContext.PackageSchemas.AsNoTracking() on field.PackageSchemaId equals schema.Id
                           where schema.PackageType == packageType && (metadataTypes.Count == 0 || metadataTypes.Contains(schema.MetadataType))
                           orderby schema.MetadataType, field.SortOrder, field.Id
                           select new { schema.MetadataType, SchemaName = schema.Name, field.DisplayName })
                .ToList();
            return headers
                .GroupBy(h => new { h.MetadataType, h.SchemaName })
                .Select(g => new ExcelSheetTemplateDto
                {
                    SheetName = g.Key.SchemaName,
                    Headers = g.Select(h => h.DisplayName).ToList(),
                })
                .ToList();
        }

        // Schema + trường + tập mã hợp lệ theo nhóm mã, dùng để kiểm và dựng gói
        public PackageVerifyConfig GetVerifyConfig(int packageType, List<int> metadataTypes)
        {
            var schemas = _khoDbContext.PackageSchemas.AsNoTracking()
                .Where(s => s.PackageType == packageType && metadataTypes.Contains(s.MetadataType))
                .OrderBy(s => s.MetadataType)
                .ToList();
            var schemaIds = schemas.Select(s => s.Id).ToList();
            var fields = _khoDbContext.PackageSchemaFields.AsNoTracking()
                .Where(f => schemaIds.Contains(f.PackageSchemaId))
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Id)
                .ToList();
            var codeGroups = fields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList();
            var codeValues = _khoDbContext.PackageCodeValues.AsNoTracking()
                .Where(c => codeGroups.Contains(c.CodeGroup))
                .Select(c => new { c.CodeGroup, c.Code })
                .ToList();

            return new PackageVerifyConfig(
                schemas.Select(s => new PackageVerifySchema(s.MetadataType, s.Name, s.XsdFileName, s.MetadataFilePrefix, fields.Where(f => f.PackageSchemaId == s.Id).ToList())).ToList(),
                codeValues.GroupBy(c => c.CodeGroup).ToDictionary(g => g.Key, g => g.Select(c => c.Code).ToHashSet()));
        }

        public static void EnsureValidPackageType(int packageType)
        {
            if (!PackageConst.PACKAGE_TYPES.Contains(packageType))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorPackageTypeInvalid);
            }
        }

        public static void EnsureValidMetadataTypes(List<int> metadataTypes)
        {
            if (metadataTypes.Any(metadataType => !PackageSchemaConst.METADATA_TYPES.Contains(metadataType)))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorMetadataTypeInvalid);
            }
        }

        public Dictionary<(string Group, string Code), string> FindCodeNames(List<string> codeGroups)
        {
            return _khoDbContext.PackageCodeValues.Where(c => codeGroups.Contains(c.CodeGroup))
                .Select(c => new { c.CodeGroup, c.Code, c.Name }).AsEnumerable()
                .GroupBy(c => (c.CodeGroup, c.Code)).ToDictionary(g => g.Key, g => g.First().Name);
        }

        public string? FindCodeName(Dictionary<(string Group, string Code), string> codeNames, string? codeGroup, string? code)
        {
            return codeGroup != null && code != null && codeNames.TryGetValue((codeGroup, code), out var name) ? name : null;
        }

        // Giá trị 18 thẻ hồ sơ theo DB, định dạng như EAD: ngày dd/MM/yyyy, số nguyên, 0-1
        public Dictionary<string, string> BuildDossierElementValues(ArchiveDossier dossier)
        {
            return new Dictionary<string, string>
            {
                [ArchiveConst.ELEMENT_TITLE] = dossier.Title,
                [ArchiveConst.ELEMENT_MAINTENANCE] = dossier.Maintenance,
                [ArchiveConst.ELEMENT_MODE] = dossier.Mode,
                [ArchiveConst.ELEMENT_LANGUAGE] = dossier.Language,
                [ArchiveConst.ELEMENT_START_DATE] = dossier.StartDate?.ToString(ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_END_DATE] = dossier.EndDate?.ToString(ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_KEYWORD] = dossier.Keyword ?? String.Empty,
                [ArchiveConst.ELEMENT_TOTAL_DOC] = dossier.TotalDoc.ToString(CultureInfo.InvariantCulture),
                [ArchiveConst.ELEMENT_NUMBER_OF_PAPER] = dossier.NumberOfPaper?.ToString(CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_NUMBER_OF_PAGE] = dossier.NumberOfPage.ToString(CultureInfo.InvariantCulture),
                [ArchiveConst.ELEMENT_FORMAT] = dossier.Format ?? String.Empty,
                [ArchiveConst.ELEMENT_INFOR_SIGN] = dossier.InforSign ?? String.Empty,
                [ArchiveConst.ELEMENT_CONFIDENCE_LEVEL] = dossier.ConfidenceLevel ?? String.Empty,
                [ArchiveConst.ELEMENT_PAPER_FILE_CODE] = dossier.PaperFileCode ?? String.Empty,
                [ArchiveConst.ELEMENT_DESCRIPTION] = dossier.Description ?? String.Empty,
                [ArchiveConst.ELEMENT_RISK_RECOVERY] = dossier.RiskRecovery ? ArchiveConst.BOOLEAN_TRUE : ArchiveConst.BOOLEAN_FALSE,
                [ArchiveConst.ELEMENT_RISK_RECOVERY_STATUS] = dossier.RiskRecoveryStatus ?? String.Empty,
            };
        }

        // Dạng mã văn bản của SIP chỉ là cảnh báo: đóng gói coi là lỗi, kho chỉ cảnh báo
        public PackageFieldValidationResult ValidateFields(int packageType, IEnumerable<PackageSchemaField> fields, Func<string, string> getValue,
            Dictionary<string, HashSet<string>> codesByGroup, string? packageCode)
        {
            var result = new PackageFieldValidationResult();
            foreach (var field in fields)
            {
                var label = String.Format(PackageSessionConst.FIELD_LABEL_FORMAT, field.DisplayName, field.ElementName);
                var value = getValue(field.ElementName);
                if (value.Length == 0)
                {
                    var isRequired = field.Requirement == PackageSchemaFieldConst.REQUIRED
                        || (field.Requirement == PackageSchemaFieldConst.CONDITIONAL
                            && field.ConditionElement != null
                            && (field.ConditionValues ?? String.Empty).Split(',', StringSplitOptions.TrimEntries)
                                .Contains(getValue(field.ConditionElement)));
                    if (isRequired)
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_REQUIRED_FORMAT, label));
                    }
                    continue;
                }

                if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_TOO_LONG_FORMAT, label, field.MaxLength));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER && !value.All(char.IsAsciiDigit))
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_NOT_NUMBER_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_BOOLEAN && value != "1" && value != "0")
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_NOT_BOOLEAN_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_DATE)
                {
                    var formats = GetDateFormats(packageType, field.ElementName);
                    if (!DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_DATE_INVALID_FORMAT, label, string.Join(", ", formats), value));
                    }
                }
                if (field.CodeGroup != null)
                {
                    var codes = codesByGroup.GetValueOrDefault(field.CodeGroup) ?? new HashSet<string>();
                    var values = field.AllowMultipleValues ? value.Split(',', StringSplitOptions.TrimEntries) : new[] { value };
                    var invalidValues = values.Where(v => !codes.Contains(v)).ToList();
                    if (invalidValues.Count > 0)
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_CODE_INVALID_FORMAT, label, string.Join(",", invalidValues)));
                    }
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_HOSO
                    && !Regex.IsMatch(value, $"^{Regex.Escape(packageCode ?? String.Empty)}\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    result.AddWarning(String.Format(PackageSessionConst.SIP_HOSO_DOC_CODE_INVALID_FORMAT, label, packageCode, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_TAILIEU
                    && !Regex.IsMatch(value, $"\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    result.AddWarning(String.Format(PackageSessionConst.SIP_TAILIEU_DOC_CODE_INVALID_FORMAT, label, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
            }
            return result;
        }

        // AIP nhận ngày rút gọn (MM/yyyy, yyyy) ở thời gian bắt đầu / kết thúc / ngày văn bản
        public string[] GetDateFormats(int packageType, string elementName)
        {
            var isShortDateAllowed = PackageSessionConst.SHORT_DATE_PACKAGE_TYPES.Contains(packageType)
                && PackageSessionConst.SHORT_DATE_ELEMENTS.Contains(elementName);
            return isShortDateAllowed ? PackageSessionConst.SHORT_DATE_FORMATS : PackageSessionConst.FULL_DATE_FORMATS;
        }
    }
}
