using sh.be.domain.Module.Construction.DocumentTypes.Repositories;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Construction.DocumentTypes.Services
{
    public class DocumentTypeDomainService
    {
        private readonly IDocumentTypeRepository _documentTypeRepository;

        public DocumentTypeDomainService(IDocumentTypeRepository documentTypeRepository)
        {
            _documentTypeRepository = documentTypeRepository;
        }

        public async Task EnsureUniqueNameAsync(string name, int? excludedId = null)
        {
            if (await _documentTypeRepository.ExistsByNameAsync(name, excludedId))
            {
                throw new UserFriendlyException(ErrorCodes.Found, "Tên loại văn bản đã tồn tại");
            }
        }

        public async Task EnsureAllExistAsync(List<int> ids)
        {
            var existingCount = await _documentTypeRepository.CountActiveAsync(ids);
            if (existingCount != ids.Count)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotFound);
            }
        }

        public async Task EnsureNotUsedByProjectAsync(int id)
        {
            if (await _documentTypeRepository.IsUsedByProjectAsync(id))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeInUse);
            }
        }

        // Admin xem mọi loại văn bản; người khác chỉ loại thuộc dự án mình được phân, ngoài phạm vi trả 301 như không tồn tại
        public async Task EnsureViewableAsync(int id, string userId, bool isAdmin)
        {
            if (!isAdmin && !await _documentTypeRepository.IsAssignedToUserAsync(id, userId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotFound);
            }
        }

        // Khoá dòng các loại văn bản theo Id tăng dần, cùng chiều khoá của luồng trường để hai bên không chờ vòng nhau
        public async Task LockAllAsync(IEnumerable<int> documentTypeIds)
        {
            foreach (var documentTypeId in documentTypeIds.Distinct().Order())
            {
                await _documentTypeRepository.LockAsync(documentTypeId);
            }
        }

        // Danh sách loại đọc sau khoá có loại chưa khoá (người khác vừa gắn thêm giữa lúc đọc và lúc khoá) thì báo trùng thao tác để người dùng bấm lại
        public static void EnsureAllLocked(IEnumerable<int> lockedDocumentTypeIds, IEnumerable<int> currentDocumentTypeIds)
        {
            if (currentDocumentTypeIds.Except(lockedDocumentTypeIds).Any())
            {
                throw new UserFriendlyException(ErrorCodes.ConcurrencyConflict);
            }
        }
    }
}
