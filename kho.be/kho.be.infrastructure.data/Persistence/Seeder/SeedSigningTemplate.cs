using kho.be.domain.Module.Core.Entities;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Luôn có sẵn mẫu TT05 và mẫu bản sao có xác thực, khối chữ ký ở góc trên bên phải trang đầu, dùng ký được ngay
    public static class SeedSigningTemplate
    {
        private const double RatioTolerance = 0.0001;

        // Tạo hai mẫu mặc định nếu chưa có, rồi đặt lại khối chữ ký của mọi mẫu TT05 đã lệch vị trí chuẩn
        public static void Seed(KhoDbContext dbContext)
        {
            CreateDefault(dbContext, TemplateConst.DEFAULT_ARCHIVE_NAME, TemplateConst.DEFAULT_ARCHIVE_DESCRIPTION, TemplateConst.KIND_ARCHIVE);
            CreateDefault(dbContext, TemplateConst.DEFAULT_COPY_NAME, TemplateConst.DEFAULT_COPY_DESCRIPTION, TemplateConst.KIND_COPY);
            SyncArchivePositions(dbContext);
        }

        // Mẫu cần Id trước khi thêm khối nên lưu 2 lần, chung một transaction
        private static void CreateDefault(KhoDbContext dbContext, string name, string description, int kind)
        {
            if (dbContext.Templates.Any(t => t.Name == name))
            {
                return;
            }

            using var transaction = dbContext.Database.BeginTransaction();
            var template = new Template
            {
                Name = name,
                Description = description,
                Kind = kind,
                CreatedBy = AuditLogConstants.SYSTEM_USER,
            };
            dbContext.Templates.Add(template);
            dbContext.SaveChanges();

            dbContext.TemplatePositions.Add(kind == TemplateConst.KIND_COPY ? CreateCopyPosition(template.Id) : CreateArchivePosition(template.Id));
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_TEMPLATE_CREATE,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo mẫu chữ ký {template.Name}",
                NewData = AuditLogUtils.ToJson(new { template.Name, template.Description, template.Kind }),
                Source = nameof(SeedSigningTemplate),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
            transaction.Commit();
        }

        // Khối chữ ký của mẫu TT05 do hệ thống quy định, người dùng không kéo được: mẫu đã lưu lệch vị trí chuẩn thì đặt lại
        private static void SyncArchivePositions(KhoDbContext dbContext)
        {
            var outdated = (from position in dbContext.TemplatePositions
                            join template in dbContext.Templates on position.TemplateId equals template.Id
                            where template.Kind == TemplateConst.KIND_ARCHIVE
                                && position.Kind == TemplatePositionConst.DIGITAL_SIGNATURE
                                && (Math.Abs(position.XRatio - TemplateConst.ARCHIVE_SIGNATURE_X_RATIO) > RatioTolerance
                                    || Math.Abs(position.YRatio - TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO) > RatioTolerance)
                            select position)
                .ToList();
            if (outdated.Count == 0)
            {
                return;
            }

            dbContext.TemplatePositions.RemoveRange(outdated);
            dbContext.TemplatePositions.AddRange(outdated.Select(position => CreateArchivePosition(position.TemplateId)));
            dbContext.SaveChanges();
        }

        private static TemplatePosition CreateCopyPosition(int templateId)
        {
            return new TemplatePosition
            {
                TemplateId = templateId,
                Kind = TemplatePositionConst.DIGITAL_SIGNATURE,
                PageNumber = TemplateConst.ARCHIVE_SIGNATURE_PAGE,
                XRatio = TemplateConst.COPY_SIGNATURE_X_RATIO,
                YRatio = TemplateConst.COPY_SIGNATURE_Y_RATIO,
                WidthRatio = TemplateConst.COPY_SIGNATURE_WIDTH_RATIO,
                HeightRatio = TemplateConst.COPY_SIGNATURE_HEIGHT_RATIO,
                CreatedBy = AuditLogConstants.SYSTEM_USER,
            };
        }

        private static TemplatePosition CreateArchivePosition(int templateId)
        {
            return new TemplatePosition
            {
                TemplateId = templateId,
                Kind = TemplatePositionConst.DIGITAL_SIGNATURE,
                PageNumber = TemplateConst.ARCHIVE_SIGNATURE_PAGE,
                XRatio = TemplateConst.ARCHIVE_SIGNATURE_X_RATIO,
                YRatio = TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO,
                WidthRatio = TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO,
                HeightRatio = TemplateConst.ARCHIVE_SIGNATURE_HEIGHT_RATIO,
                CreatedBy = AuditLogConstants.SYSTEM_USER,
            };
        }
    }
}
