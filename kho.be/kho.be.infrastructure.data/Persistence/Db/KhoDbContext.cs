using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.domain.Module.Disposal.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.domain.Module.Submission.Entities;
using kho.be.domain.Module.Usage.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.infrastructure.data.Persistence.Db
{
    public class KhoDbContext : IdentityUserContext<AppUser>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public KhoDbContext(DbContextOptions<KhoDbContext> options, IHttpContextAccessor httpContextAccessor) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<BackgroundTask> BackgroundTasks { get; set; }
        public DbSet<UserNotification> UserNotifications { get; set; }
        public DbSet<Template> Templates { get; set; }
        public DbSet<TemplatePosition> TemplatePositions { get; set; }
        public DbSet<SigningBatch> SigningBatches { get; set; }
        public DbSet<SigningBatchFile> SigningBatchFiles { get; set; }
        public DbSet<SystemSigningItem> SystemSigningItems { get; set; }
        public DbSet<PackageSchema> PackageSchemas { get; set; }
        public DbSet<PackageSchemaField> PackageSchemaFields { get; set; }
        public DbSet<PackageCodeValue> PackageCodeValues { get; set; }
        public DbSet<PackageSession> PackageSessions { get; set; }
        public DbSet<PackageDossier> PackageDossiers { get; set; }
        public DbSet<PackageDocument> PackageDocuments { get; set; }
        public DbSet<PreservationEvent> PreservationEvents { get; set; }
        public DbSet<Accession> Accessions { get; set; }
        public DbSet<AccessionPackage> AccessionPackages { get; set; }
        public DbSet<ArchiveDossier> ArchiveDossiers { get; set; }
        public DbSet<ArchiveDocument> ArchiveDocuments { get; set; }
        public DbSet<ArchiveDocumentVersion> ArchiveDocumentVersions { get; set; }
        public DbSet<ArchiveDocumentData> ArchiveDocumentDatas { get; set; }
        public DbSet<ArchiveEditLog> ArchiveEditLogs { get; set; }
        public DbSet<Agency> Agencies { get; set; }
        public DbSet<AgencyUser> AgencyUsers { get; set; }
        public DbSet<DocumentType> DocumentTypes { get; set; }
        public DbSet<DocumentField> DocumentFields { get; set; }
        public DbSet<BusinessRule> BusinessRules { get; set; }
        public DbSet<HolidayRule> HolidayRules { get; set; }
        public DbSet<HolidayYear> HolidayYears { get; set; }
        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<FormTemplate> FormTemplates { get; set; }
        public DbSet<kho.be.domain.Module.Archive.Entities.Fonds> Fonds { get; set; }
        public DbSet<FondsGroup> FondsGroups { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<TopicDossier> TopicDossiers { get; set; }
        public DbSet<DocumentFileLink> DocumentFileLinks { get; set; }
        public DbSet<SearchOutbox> SearchOutboxes { get; set; }
        public DbSet<DocumentPageText> DocumentPageTexts { get; set; }
        public DbSet<IntegrityCheckPlan> IntegrityCheckPlans { get; set; }
        public DbSet<IntegrityCheckRun> IntegrityCheckRuns { get; set; }
        public DbSet<IntegrityCheckError> IntegrityCheckErrors { get; set; }
        public DbSet<StorageMedium> StorageMedia { get; set; }
        public DbSet<BackupRun> BackupRuns { get; set; }
        public DbSet<BackupIncident> BackupIncidents { get; set; }
        public DbSet<SignatureCheckItem> SignatureCheckItems { get; set; }
        public DbSet<PublishRequest> PublishRequests { get; set; }
        public DbSet<PublishRequestDossier> PublishRequestDossiers { get; set; }
        public DbSet<Reader> Readers { get; set; }
        public DbSet<UsageRequest> UsageRequests { get; set; }
        public DbSet<UsageRequestItem> UsageRequestItems { get; set; }
        public DbSet<UsageCopy> UsageCopies { get; set; }
        public DbSet<TrackingReminder> TrackingReminders { get; set; }
        public DbSet<AccessLog> AccessLogs { get; set; }
        public DbSet<SearchKeywordLog> SearchKeywordLogs { get; set; }
        public DbSet<SubmissionRegistration> SubmissionRegistrations { get; set; }
        public DbSet<SubmissionCatalogItem> SubmissionCatalogItems { get; set; }
        public DbSet<SubmissionStatusHistory> SubmissionStatusHistories { get; set; }
        public DbSet<SubmissionAttachment> SubmissionAttachments { get; set; }
        public DbSet<kho.be.domain.Module.Submission.Entities.SubmissionMinutes> SubmissionMinutes { get; set; }
        public DbSet<SubmissionDocumentReview> SubmissionDocumentReviews { get; set; }
        public DbSet<DisposalListItem> DisposalListItems { get; set; }
        public DbSet<DisposalProposal> DisposalProposals { get; set; }
        public DbSet<DisposalProposalItem> DisposalProposalItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.UseOpenIddict();

            // Dòng đã xoá mềm bị lọc ở mọi truy vấn; xoá cứng hoặc đọc lại dòng đã xoá phải gọi IgnoreQueryFilters()
            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<Permission>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<UserRole>(entity =>
            {
                entity.HasKey(e => new { e.UserId, e.RoleId });
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(e => new { e.RoleId, e.PermissionKey });
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<BackgroundTask>(entity =>
            {
                // Khoá độc quyền chỉ giữ khi tác vụ chưa xong; xong / lỗi đặt null để cặp chạy tác vụ mới
                entity.HasIndex([nameof(BackgroundTask.ExclusiveKey)], BackgroundTask.UniqueExclusiveKeyIndexName)
                    .HasFilter("[ExclusiveKey] IS NOT NULL");
            });
            modelBuilder.Entity<Template>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<TemplatePosition>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<SigningBatch>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<SigningBatchFile>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<SystemSigningItem>(entity =>
            {
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<ArchiveDocumentVersion>(entity =>
            {
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<PackageSchema>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(PackageSchema.PackageType), nameof(PackageSchema.MetadataType)], PackageSchema.UniqueTypeIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<PackageSchemaField>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(PackageSchemaField.PackageSchemaId), nameof(PackageSchemaField.ElementName)], PackageSchemaField.UniqueElementIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<PackageCodeValue>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(PackageCodeValue.CodeGroup), nameof(PackageCodeValue.Code)], PackageCodeValue.UniqueCodeIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<DocumentType>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(DocumentType.Code)], DocumentType.UniqueCodeIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<DocumentField>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(DocumentField.DocumentTypeId), nameof(DocumentField.Code)], DocumentField.UniqueCodeIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<BusinessRule>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(BusinessRule.Code)], BusinessRule.UniqueCodeIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<FormTemplate>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(FormTemplate.Code)], FormTemplate.UniqueCodeIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<HolidayRule>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<HolidayYear>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(HolidayYear.Year)], HolidayYear.UniqueYearIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<Holiday>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<kho.be.domain.Module.Archive.Entities.Fonds>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(kho.be.domain.Module.Archive.Entities.Fonds.Code)], kho.be.domain.Module.Archive.Entities.Fonds.UniqueCodeIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<SubmissionRegistration>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(SubmissionRegistration.Code)], SubmissionRegistration.UniqueCodeIndexName)
                    .IsUnique().HasFilter($"[{nameof(SubmissionRegistration.Code)}] IS NOT NULL AND [Deleted] = 0");
            });
            modelBuilder.Entity<SubmissionCatalogItem>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<SubmissionAttachment>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<kho.be.domain.Module.Submission.Entities.SubmissionMinutes>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<SubmissionDocumentReview>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<DisposalListItem>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                // SQL Server coi các NULL là bằng nhau trong unique index: (hồ sơ, NULL) cũng chỉ một dòng mở
                entity.HasIndex([nameof(DisposalListItem.DossierId), nameof(DisposalListItem.DocumentId)], DisposalListItem.UniqueOpenIndexName)
                    .IsUnique().HasFilter($"[Status] = {DisposalConst.STATUS_REVIEW} AND [Deleted] = 0");
            });
            modelBuilder.Entity<DisposalProposal>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<FondsGroup>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<Topic>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(Topic.Name)], Topic.UniqueNameIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<TopicDossier>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(TopicDossier.TopicId), nameof(TopicDossier.DossierId)], TopicDossier.UniqueTopicDossierIndexName)
                    .HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<IntegrityCheckPlan>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(IntegrityCheckPlan.Year)], IntegrityCheckPlan.UniqueYearIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<StorageMedium>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(StorageMedium.Code)], StorageMedium.UniqueCodeIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<BackupRun>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(BackupRun.Status)], BackupRun.UniqueRunningIndexName).IsUnique().HasFilter("[Status] = 1 AND [Deleted] = 0");
            });
            modelBuilder.Entity<BackupIncident>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<IntegrityCheckRun>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<PublishRequest>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<UsageRequest>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<UsageRequestItem>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<UsageCopy>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(UsageCopy.AuthNo)], UsageCopy.UniqueAuthNoIndexName).IsUnique().HasFilter($"[{nameof(UsageCopy.AuthNo)}] IS NOT NULL");
            });
            modelBuilder.Entity<Reader>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                // Một số định danh chỉ một đơn Chờ duyệt / Đã duyệt; đơn Từ chối không giữ chỗ để đăng ký lại
                entity.HasIndex([nameof(Reader.IdentityNo)], Reader.UniqueActiveIdentityIndexName)
                    .IsUnique().HasFilter($"[{nameof(Reader.Status)}] IN ({ReaderConst.STATUS_PENDING}, {ReaderConst.STATUS_APPROVED}) AND [Deleted] = 0");
            });
            modelBuilder.Entity<DocumentFileLink>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(DocumentFileLink.FondsId), nameof(DocumentFileLink.Sha256)], DocumentFileLink.UniqueFileIndexName)
                    .IsUnique().HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<Accession>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(Accession.AgencyId), nameof(Accession.AccessionNo)], Accession.UniqueAccessionNoIndexName)
                    .HasFilter("[AccessionNo] IS NOT NULL");
            });
            modelBuilder.Entity<AccessionPackage>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<ArchiveDossier>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                // Dòng có sẵn trước khi tách loại đều là hồ sơ
                entity.Property(e => e.Kind).HasDefaultValue(ArchiveConst.KIND_DOSSIER);
                entity.HasIndex([nameof(ArchiveDossier.FileCode)], ArchiveDossier.UniqueActiveFileCodeIndexName)
                    .IsUnique().HasFilter($"[{nameof(ArchiveDossier.Status)}] = {ArchiveConst.STATUS_ACTIVE} AND [Deleted] = 0");
                entity.Property(e => e.PublishLevel).HasDefaultValue(PublishConst.LEVEL_HIDDEN);
            });
            modelBuilder.Entity<ArchiveDocument>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<ArchiveEditLog>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<PackageSession>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<PackageDossier>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<PackageDocument>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
            });
            modelBuilder.Entity<Agency>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(Agency.Code)], Agency.UniqueCodeIndexName).HasFilter("[Deleted] = 0");
            });
            modelBuilder.Entity<AgencyUser>(entity =>
            {
                entity.HasQueryFilter(e => !e.Deleted);
                entity.Property(e => e.Deleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("getdate()");
                entity.HasIndex([nameof(AgencyUser.UserId)], AgencyUser.UniqueUserIndexName).HasFilter("[Deleted] = 0");
            });
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            FillAuditFields();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            FillAuditFields();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // Điền người / ngày tạo khi thêm và người / ngày xoá khi xoá mềm; chỉ điền chỗ service chưa gán để job / seed tự ghi được
        private void FillAuditFields()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue(Claims.Subject);
            var now = DateTimeUtils.GetVietnamTime();

            foreach (var entry in ChangeTracker.Entries<ISoftDelted>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedBy ??= userId;
                    entry.Entity.CreatedDate ??= now;
                }
                else if (entry.State == EntityState.Modified && entry.Entity.Deleted)
                {
                    entry.Entity.DeletedBy ??= userId;
                    entry.Entity.DeletedDate ??= now;
                }
            }
        }
    }
}
