using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Ai.Dtos.AiOcr;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;

namespace sh.be.infrastructure.data.Module.Ai.Queries
{
    public class AiOcrQuery : IAiOcrQuery
    {
        private readonly ShDbContext _shDbContext;

        public AiOcrQuery(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Loại tài liệu đang gắn với dự án (cặp và loại chưa xoá), theo tên
        public Task<List<AiOcrDocumentTypeNameDto>> GetProjectDocumentTypes(int projectId)
        {
            return _shDbContext.ProjectDocumentTypes.AsNoTracking()
                .Where(pd => pd.ProjectId == projectId)
                .Join(_shDbContext.DocumentTypes, pd => pd.DocumentTypeId, d => d.Id, (pd, d) => new AiOcrDocumentTypeNameDto
                {
                    DocumentTypeId = d.Id,
                    Name = d.Name,
                })
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        // Văn bản của các loại tài liệu cần đọc, kèm cờ đã sửa (cùng luật AiOcrBatchDomainService.IsEdited, viết lại trong SQL để đếm cả dự án một lượt) và đã ký số.
        // Dữ liệu chỉ có khoảng trắng coi là trống (LTRIM / RTRIM); khoảng trắng không ngắt chỉ bỏ được ở C#, lần kiểm lại trước khi ghi dùng luật C#
        public Task<List<AiOcrCandidateDto>> GetCandidates(int projectId, List<int> documentTypeIds, List<int> ocrFieldIds)
        {
            return _shDbContext.Submissions.AsNoTracking()
                .Where(s => s.ProjectId == projectId && documentTypeIds.Contains(s.DocumentTypeId))
                .OrderBy(s => s.DocumentTypeId).ThenBy(s => s.Id)
                .Select(s => new AiOcrCandidateDto
                {
                    SubmissionId = s.Id,
                    DocumentTypeId = s.DocumentTypeId,
                    IsSigned = s.SignedDate != null,
                    IsEdited = s.StatusCheck != SubmissionConst.NOT_CHECKED
                        || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA)
                        || _shDbContext.SubmissionDatas.Any(d => d.SubmissionId == s.Id && ocrFieldIds.Contains(d.DocumentFieldId) && d.Data.Trim() != ""),
                })
                .ToListAsync();
        }

        // Một văn bản của lô kèm cờ đã sửa / đã ký số, đọc không theo dõi để lần đọc có khoá sau đó lấy giá trị mới từ DB
        public Task<AiOcrSubmissionDto?> FindBatchSubmission(int submissionId, List<int> ocrFieldIds)
        {
            return _shDbContext.Submissions.AsNoTracking()
                .Where(s => s.Id == submissionId)
                .Select(s => new AiOcrSubmissionDto
                {
                    SubmissionId = s.Id,
                    DocumentTypeId = s.DocumentTypeId,
                    FileName = s.FileName,
                    FileUrlS3Object = s.FileUrlS3Object,
                    IsSigned = s.SignedDate != null,
                    IsEdited = s.StatusCheck != SubmissionConst.NOT_CHECKED
                        || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA)
                        || _shDbContext.SubmissionDatas.Any(d => d.SubmissionId == s.Id && ocrFieldIds.Contains(d.DocumentFieldId) && d.Data.Trim() != ""),
                })
                .FirstOrDefaultAsync();
        }
    }
}
