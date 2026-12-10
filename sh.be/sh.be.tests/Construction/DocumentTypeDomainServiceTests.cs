using Moq;
using sh.be.domain.Module.Construction.DocumentTypes.Repositories;
using sh.be.domain.Module.Construction.DocumentTypes.Services;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class DocumentTypeDomainServiceTests
    {
        private static (DocumentTypeDomainService Service, List<int> LockedIds) CreateService()
        {
            var lockedIds = new List<int>();
            var repository = new Mock<IDocumentTypeRepository>(MockBehavior.Strict);
            repository.Setup(r => r.LockAsync(It.IsAny<int>()))
                .Callback<int>(lockedIds.Add)
                .Returns(Task.CompletedTask);
            return (new DocumentTypeDomainService(repository.Object), lockedIds);
        }

        [Fact]
        public async Task LockAllAsync_LocksInAscendingIdOrder()
        {
            var (service, lockedIds) = CreateService();

            await service.LockAllAsync([7, 2, 5]);

            Assert.Equal([2, 5, 7], lockedIds);
        }

        [Fact]
        public async Task LockAllAsync_LocksEachIdOnce()
        {
            var (service, lockedIds) = CreateService();

            await service.LockAllAsync([3, 1, 3, 1, 2]);

            Assert.Equal([1, 2, 3], lockedIds);
        }

        [Fact]
        public async Task LockAllAsync_EmptyListLocksNothing()
        {
            var (service, lockedIds) = CreateService();

            await service.LockAllAsync([]);

            Assert.Empty(lockedIds);
        }

        [Fact]
        public void EnsureAllLocked_AllowsSubsetOfLockedIds()
        {
            DocumentTypeDomainService.EnsureAllLocked([1, 2, 3], [3, 1]);
        }

        [Fact]
        public void EnsureAllLocked_ThrowsConcurrencyConflictWhenTypeAddedAfterRead()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => DocumentTypeDomainService.EnsureAllLocked([1, 2], [1, 2, 4]));

            Assert.Equal(ErrorCodes.ConcurrencyConflict, exception.ErrorCode);
        }
    }
}
