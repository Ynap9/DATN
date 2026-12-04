using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Utils;

namespace sh.be.infrastructure.data.Persistence.Seeder
{
    public static class SeedSigningTemplate
    {
        private const string CreatedBy = "system";

        // Luôn có sẵn một mẫu TT05 kèm khối chữ ký ở góc trên bên phải trang đầu, dùng ký được ngay
        public static async Task SeedAsync(ShDbContext dbContext)
        {
            if (await dbContext.Templates.AnyAsync(t => !t.Deleted && t.Name == TemplateConst.DEFAULT_ARCHIVE_NAME))
            {
                return;
            }

            var createdDate = DateTimeUtils.GetVietnamTime();
            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            var template = Template.Create(TemplateConst.DEFAULT_ARCHIVE_NAME, TemplateConst.DEFAULT_ARCHIVE_DESCRIPTION,
                TemplateConst.KIND_ARCHIVE, CreatedBy, createdDate);
            dbContext.Templates.Add(template);
            await dbContext.SaveChangesAsync();

            dbContext.TemplatePositions.Add(template.CreateArchiveSignaturePosition(CreatedBy, createdDate));
            dbContext.AuditLogs.Add(AuditLog.Create(
                null,
                AuditLogConstants.ACTION_TEMPLATE_CREATE,
                AuditLogConstants.ACTION_TYPE_CREATE,
                $"Khởi tạo mẫu chữ ký {template.Name}",
                null,
                new { template.Name, template.Description, template.Kind },
                nameof(SeedSigningTemplate),
                null,
                createdDate));
            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();
        }
    }
}
