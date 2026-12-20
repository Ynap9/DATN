using Microsoft.EntityFrameworkCore;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // 11 biểu mẫu có sẵn (không thêm / xoá trên màn); chỉ thêm mã còn thiếu, không đè ô chữ quản trị đã sửa.
    // Căn cứ (Basis) là của hệ thống, màn quản trị không sửa: mẫu đã có thì đồng bộ lại theo DEFINITIONS khi code đổi nguồn
    public static class SeedFormTemplate
    {
        public static void Seed(KhoDbContext dbContext)
        {
            var existingCodes = dbContext.FormTemplates.Select(t => t.Code).ToHashSet();
            var createdDate = DateTimeUtils.GetVietnamTime();
            foreach (var definition in FormTemplateConst.DEFINITIONS.Where(d => existingCodes.Contains(d.Code)))
            {
                dbContext.FormTemplates.Where(t => t.Code == definition.Code && t.Basis != definition.Basis)
                    .ExecuteUpdate(s => s.SetProperty(t => t.Basis, definition.Basis));
            }
            var newTemplates = FormTemplateConst.DEFINITIONS
                .Where(d => !existingCodes.Contains(d.Code))
                .Select(d => new FormTemplate
                {
                    Code = d.Code,
                    Name = d.Name,
                    Source = d.Source,
                    Module = d.Module,
                    Basis = d.Basis,
                    TextValuesJson = AuditLogUtils.ToJson(FormTemplateConst.TextKeysOf(d.Code, d.Source).ToDictionary(k => k, k => FormTemplateConst.TEXT_DEFAULTS[k]))!,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                    CreatedDate = createdDate,
                })
                .ToList();
            if (newTemplates.Count == 0)
            {
                return;
            }

            dbContext.FormTemplates.AddRange(newTemplates);
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_FORM_TEMPLATE,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo {newTemplates.Count} biểu mẫu: {string.Join(", ", newTemplates.Select(t => t.Code))}",
                Source = nameof(SeedFormTemplate),
                CreatedDate = createdDate,
            });
            dbContext.SaveChanges();
        }
    }
}
