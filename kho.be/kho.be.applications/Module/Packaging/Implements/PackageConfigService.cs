using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Packaging.Dtos.PackageConfig;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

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
    }
}
