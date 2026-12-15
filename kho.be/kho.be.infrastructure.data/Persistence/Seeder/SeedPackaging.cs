using kho.be.domain.Module.Core.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Danh mục mã, schema và trường metadata theo TT05; chỉ thêm phần còn thiếu, không sửa dòng đã có
    public static class SeedPackaging
    {
        // Trường cần Id schema nên lưu schema trước; chạy lại thì bù phần còn thiếu nên không cần transaction
        public static void Seed(KhoDbContext dbContext)
        {
            var createdDate = DateTimeUtils.GetVietnamTime();

            var existingCodeKeys = dbContext.PackageCodeValues
                .Select(c => new { c.CodeGroup, c.Code })
                .ToList()
                .Select(c => (c.CodeGroup, c.Code))
                .ToHashSet();
            var newCodeValues = PackagingSeedData.CodeGroups
                .SelectMany(g => g.Values.Select((value, index) => new PackageCodeValue
                {
                    CodeGroup = g.CodeGroup,
                    Code = value.Code,
                    Name = value.Name,
                    SortOrder = index + 1,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                }))
                .Where(c => !existingCodeKeys.Contains((c.CodeGroup, c.Code)))
                .ToList();
            dbContext.PackageCodeValues.AddRange(newCodeValues);

            var schemas = dbContext.PackageSchemas.ToList();
            var newSchemas = PackagingSeedData.Schemas
                .Where(s => !schemas.Any(e => e.PackageType == s.PackageType && e.MetadataType == s.MetadataType))
                .Select(s => new PackageSchema
                {
                    PackageType = s.PackageType,
                    MetadataType = s.MetadataType,
                    Name = s.Name,
                    XsdFileName = s.XsdFileName,
                    MetadataFilePrefix = s.MetadataFilePrefix,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                })
                .ToList();
            dbContext.PackageSchemas.AddRange(newSchemas);
            dbContext.SaveChanges();

            var schemaIds = schemas.Concat(newSchemas).ToDictionary(s => (s.PackageType, s.MetadataType), s => s.Id);
            var existingFieldKeys = dbContext.PackageSchemaFields
                .Select(f => new { f.PackageSchemaId, f.ElementName })
                .ToList()
                .Select(f => (f.PackageSchemaId, f.ElementName))
                .ToHashSet();
            var newFields = PackagingSeedData.Schemas
                .SelectMany(s => s.Fields.Select((field, index) => new PackageSchemaField
                {
                    PackageSchemaId = schemaIds[(s.PackageType, s.MetadataType)],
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
                    SortOrder = index + 1,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                }))
                .Where(f => !existingFieldKeys.Contains((f.PackageSchemaId, f.ElementName)))
                .ToList();

            if (newCodeValues.Count == 0 && newSchemas.Count == 0 && newFields.Count == 0)
            {
                return;
            }

            dbContext.PackageSchemaFields.AddRange(newFields);
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_PACKAGING,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo cấu hình đóng gói: {newCodeValues.Count} mã, {newSchemas.Count} schema, {newFields.Count} trường",
                Source = nameof(SeedPackaging),
                CreatedDate = createdDate,
            });
            dbContext.SaveChanges();
        }
    }
}
