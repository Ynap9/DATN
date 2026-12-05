using AutoMapper;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;

namespace sh.be.infrastructure.data.Module.Operation.Queries
{
    public class DashboardCostQuery : BaseQuery, IDashboardCostQuery
    {
        public DashboardCostQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        // Dự án chưa xoá kèm số văn bản, đã kiểm, đã kiểm + QA đạt; projectId / keyword (tên dự án) null = không lọc
        public Task<List<CostProjectDto>> FindProjects(int? projectId, string? keyword, List<int> statuses)
        {
            return _shDbContext.Projects
                .AsNoTracking()
                .Where(p => statuses.Contains(p.Status) && (projectId == null || p.Id == projectId)
                    && (string.IsNullOrEmpty(keyword) || p.Name.Contains(keyword)))
                .Select(p => new CostProjectDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Status = p.Status,
                    IsQaEnabled = p.IsQaEnabled,
                    EndedAt = p.EndedAt,
                    TotalDocuments = _shDbContext.Submissions.Count(s => s.ProjectId == p.Id),
                    CheckedDocuments = _shDbContext.Submissions.Count(s => s.ProjectId == p.Id && s.StatusCheck == SubmissionConst.CHECKED),
                    QaPassedDocuments = _shDbContext.Submissions.Count(s => s.ProjectId == p.Id && s.StatusCheck == SubmissionConst.CHECKED
                        && s.StatusQa == SubmissionConst.QA_PASSED),
                })
                .ToListAsync();
        }

        // Văn bản Đã kiểm không ai giữ Data theo loại văn bản, kèm số ô có dữ liệu của trường tính tiền theo cờ của dự án (cùng luật khối lượng tiền công)
        public async Task<List<CostUnassignedDto>> FindUnassigned(int projectId)
        {
            var rows = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.StatusCheck == SubmissionConst.CHECKED
                    && !_shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA))
                .Select(s => new
                {
                    s.DocumentTypeId,
                    FieldCount = _shDbContext.SubmissionDatas.Count(d => d.SubmissionId == s.Id && d.Data.Trim() != ""
                        && _shDbContext.ProjectDocumentTypeDocumentFields.Any(pf => pf.ProjectId == projectId && pf.DocumentTypeId == s.DocumentTypeId
                            && pf.DocumentFieldId == d.DocumentFieldId && pf.IsChargeable)),
                })
                .GroupBy(x => x.DocumentTypeId)
                .Select(g => new { DocumentTypeId = g.Key, DocumentCount = g.Count(), FieldCount = g.Sum(x => x.FieldCount) })
                .ToListAsync();
            var documentTypeIds = rows.Select(r => r.DocumentTypeId).ToList();
            // Truy vấn riêng: IgnoreQueryFilters tắt lọc xoá mềm cho cả câu, gộp vào câu đếm sẽ đếm cả văn bản đã xoá
            var nameById = await _shDbContext.DocumentTypes
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(d => documentTypeIds.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Name);

            return rows
                .OrderBy(r => r.DocumentTypeId)
                .Select(r => new CostUnassignedDto
                {
                    DocumentTypeId = r.DocumentTypeId,
                    DocumentTypeName = nameById.GetValueOrDefault(r.DocumentTypeId) ?? String.Empty,
                    DocumentCount = r.DocumentCount,
                    FieldCount = r.FieldCount,
                })
                .ToList();
        }

        // Văn bản đang giữ theo (người, vai trò, dự án, loại văn bản) ở dự án chưa xoá; chưa xong: Data = chưa Đã kiểm, QA = Đã kiểm chưa chấm
        public Task<List<CostHeldDto>> FindHeld(int? projectId, string? userId)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking() on u.SubmissionId equals s.Id
                    join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                    where (u.Role == RoleConstants.ROLE_DATA || u.Role == RoleConstants.ROLE_QA)
                        && (projectId == null || s.ProjectId == projectId) && (userId == null || u.UserId == userId)
                    select new
                    {
                        u.UserId,
                        u.Role,
                        s.ProjectId,
                        s.DocumentTypeId,
                        IsNotDone = u.Role == RoleConstants.ROLE_DATA
                            ? s.StatusCheck != SubmissionConst.CHECKED
                            : s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_NOT_REVIEWED,
                    })
                .GroupBy(x => new { x.UserId, x.Role, x.ProjectId, x.DocumentTypeId })
                .Select(g => new CostHeldDto
                {
                    UserId = g.Key.UserId,
                    Role = g.Key.Role,
                    ProjectId = g.Key.ProjectId,
                    DocumentTypeId = g.Key.DocumentTypeId,
                    HeldDocuments = g.Count(),
                    NotDoneDocuments = g.Count(x => x.IsNotDone),
                })
                .ToListAsync();
        }
    }
}
