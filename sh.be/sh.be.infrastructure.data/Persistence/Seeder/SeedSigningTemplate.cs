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
        private const double RatioTolerance = 0.0001;

        // Luôn có sẵn một mẫu TT05 kèm khối chữ ký ở góc trên bên phải trang đầu, dùng ký được ngay
        public static async Task SeedAsync(ShDbContext dbContext)
        {
            await CreateDefaultAsync(dbContext);
            await SyncArchivePositionsAsync(dbContext);
        }

        private static async Task CreateDefaultAsync(ShDbContext dbContext)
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

        // Khối chữ ký của mẫu TT05 do hệ thống quy định, người dùng không kéo được: mẫu đã lưu lệch vị trí chuẩn thì đặt lại
        private static async Task SyncArchivePositionsAsync(ShDbContext dbContext)
        {
            var outdated = await (from position in dbContext.TemplatePositions
                                  join template in dbContext.Templates on position.TemplateId equals template.Id
                                  where !template.Deleted && !position.Deleted
                                      && template.Kind == TemplateConst.KIND_ARCHIVE
                                      && position.Kind == TemplatePositionConst.DIGITAL_SIGNATURE
                                      && (Math.Abs(position.XRatio - TemplateConst.ARCHIVE_SIGNATURE_X_RATIO) > RatioTolerance
                                          || Math.Abs(position.YRatio - TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO) > RatioTolerance)
                                  select new { Position = position, Template = template })
                .ToListAsync();
            if (outdated.Count == 0)
            {
                return;
            }

            var createdDate = DateTimeUtils.GetVietnamTime();
            foreach (var item in outdated)
            {
                dbContext.TemplatePositions.Remove(item.Position);
                dbContext.TemplatePositions.Add(item.Template.CreateArchiveSignaturePosition(CreatedBy, createdDate));
            }
            await dbContext.SaveChangesAsync();
        }
    }
}
