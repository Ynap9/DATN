using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Services;

namespace sh.be.tests.Construction
{
    public class ProjectDocumentFieldSyncTests
    {
        private static readonly DateTime CreatedDate = new(2026, 12, 1, 9, 0, 0);
        private static readonly DateTime SyncedDate = new(2026, 12, 5, 9, 0, 0);

        private static ProjectDocumentTypeDocumentField Create(int documentFieldId, bool isChargeable) =>
            ProjectDocumentTypeDocumentField.Create(1, 1, documentFieldId, $"Cột {documentFieldId}", documentFieldId, isChargeable, "creator", CreatedDate);

        [Fact]
        public void SyncDocumentFields_SoftDeletesRowOfDeletedField()
        {
            var kept = Create(1, true);
            var removed = Create(2, true);

            var sync = ProjectDomainService.SyncDocumentFields([kept, removed], new Dictionary<int, bool> { [1] = true }, "admin", SyncedDate);

            Assert.Equal(1, sync.RemovedCount);
            Assert.Equal(0, sync.ChangedCount);
            Assert.True(removed.Deleted);
            Assert.Equal("admin", removed.DeletedBy);
            Assert.Equal(SyncedDate, removed.DeletedDate);
            Assert.False(kept.Deleted);
        }

        [Fact]
        public void SyncDocumentFields_TakesChargeableFlagOfCurrentField()
        {
            var turnedOff = Create(1, true);
            var turnedOn = Create(2, false);

            var sync = ProjectDomainService.SyncDocumentFields([turnedOff, turnedOn], new Dictionary<int, bool> { [1] = false, [2] = true }, "admin", SyncedDate);

            Assert.Equal(0, sync.RemovedCount);
            Assert.Equal(2, sync.ChangedCount);
            Assert.False(turnedOff.IsChargeable);
            Assert.True(turnedOn.IsChargeable);
            Assert.Equal("admin", turnedOff.ModifiedBy);
            Assert.Equal(SyncedDate, turnedOff.ModifiedDate);
        }

        [Fact]
        public void SyncDocumentFields_LeavesRowWithSameFlagUntouched()
        {
            var unchanged = Create(1, true);

            var sync = ProjectDomainService.SyncDocumentFields([unchanged], new Dictionary<int, bool> { [1] = true }, "admin", SyncedDate);

            Assert.Equal(new ProjectDocumentFieldSync(0, 0), sync);
            Assert.True(unchanged.IsChargeable);
            Assert.Null(unchanged.ModifiedBy);
            Assert.Null(unchanged.ModifiedDate);
        }

        [Fact]
        public void Restore_TakesChargeableFlagOfCurrentField()
        {
            var projectDocumentField = Create(1, true);
            projectDocumentField.Delete("admin", CreatedDate);

            projectDocumentField.Restore(false, "admin", SyncedDate);

            Assert.False(projectDocumentField.Deleted);
            Assert.Null(projectDocumentField.DeletedDate);
            Assert.False(projectDocumentField.IsChargeable);
            Assert.Equal(SyncedDate, projectDocumentField.ModifiedDate);
        }
    }
}
