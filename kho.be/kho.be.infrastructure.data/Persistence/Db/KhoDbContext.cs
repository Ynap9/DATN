using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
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
