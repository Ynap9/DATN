using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Loại văn bản theo bảng mã typeName, mỗi loại đủ trường văn bản của SIP_hoso; chỉ thêm phần còn thiếu, không sửa cái quản trị đã đổi
    public static class SeedDocumentType
    {
        // Đọc bảng mã và trường do SeedPackaging tạo nên phải chạy sau nó; trường cần Id loại nên lưu loại trước
        public static void Seed(KhoDbContext dbContext)
        {
            var createdDate = DateTimeUtils.GetVietnamTime();

            var typeCodes = dbContext.PackageCodeValues
                .Where(c => c.CodeGroup == PackageCodeGroupConst.TYPE_NAME)
                .OrderBy(c => c.SortOrder)
                .ToList();
            var documentTypes = dbContext.DocumentTypes.ToList();
            var newDocumentTypes = typeCodes
                .Where(c => !documentTypes.Any(t => t.Code == c.Code))
                .Select(c => new DocumentType
                {
                    Code = c.Code,
                    Name = c.Name,
                    SortOrder = c.SortOrder,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                })
                .ToList();
            dbContext.DocumentTypes.AddRange(newDocumentTypes);
            dbContext.SaveChanges();

            var schemaFields = (from f in dbContext.PackageSchemaFields
                                join s in dbContext.PackageSchemas on f.PackageSchemaId equals s.Id
                                where s.PackageType == PackageConst.SIP_HOSO && s.MetadataType == PackageSchemaConst.METADATA_TEXT
                                orderby f.SortOrder
                                select f).ToList();
            // Trường trong danh sách thứ tự mặc định đứng trước, còn lại theo thứ tự trong lược đồ
            var defaultOrders = DocumentTypeConst.DEFAULT_FIELD_ORDERS.ToList();
            var orderedSchemaFields = schemaFields
                .OrderBy(f => defaultOrders.Contains(f.ElementName) ? defaultOrders.IndexOf(f.ElementName) : defaultOrders.Count + f.SortOrder)
                .ToList();
            var existingFieldKeys = dbContext.DocumentFields
                .Select(f => new { f.DocumentTypeId, f.Code })
                .ToList()
                .Select(f => (f.DocumentTypeId, f.Code))
                .ToHashSet();
            var newFields = documentTypes.Concat(newDocumentTypes)
                .SelectMany(t => orderedSchemaFields.Select((f, index) => new DocumentField
                {
                    DocumentTypeId = t.Id,
                    Code = f.ElementName,
                    Label = f.DisplayName,
                    Source = DocumentTypeConst.SOURCE_TT05,
                    AllowEdit = DocumentTypeConst.DEFAULT_ALLOW_EDIT_FIELDS.Contains(f.ElementName),
                    ShowOnTable = DocumentTypeConst.DEFAULT_SHOW_ON_TABLE_FIELDS.Contains(f.ElementName),
                    Searchable = DocumentTypeConst.DEFAULT_SEARCHABLE_FIELDS.Contains(f.ElementName),
                    SortOrder = index + 1,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                }))
                .Where(f => !existingFieldKeys.Contains((f.DocumentTypeId, f.Code)))
                .ToList();

            if (newDocumentTypes.Count == 0 && newFields.Count == 0)
            {
                return;
            }

            dbContext.DocumentFields.AddRange(newFields);
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_DOCUMENT_TYPE,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo loại văn bản: {newDocumentTypes.Count} loại, {newFields.Count} trường",
                Source = nameof(SeedDocumentType),
                CreatedDate = createdDate,
            });
            dbContext.SaveChanges();
        }
    }
}
