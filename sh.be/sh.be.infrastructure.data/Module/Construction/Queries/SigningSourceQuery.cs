using AutoMapper;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;

namespace sh.be.infrastructure.data.Module.Construction.Queries
{
    public class SigningSourceQuery : BaseQuery, ISigningSourceQuery
    {
        public SigningSourceQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        // Số văn bản có PDF, đã ký, còn phải ký (theo link khác nhau) và chưa đạt điều kiện nghiệm thu của từng dự án ký được
        public async Task<List<GetListSignableProjectDto>> FindSignableProjects(string? leaderUserId)
        {
            var projects = await _shDbContext.Projects
                .AsNoTracking()
                .Where(p => ProjectConst.SIGNABLE_STATUSES.Contains(p.Status)
                    && (leaderUserId == null || _shDbContext.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == leaderUserId
                        && m.Role == RoleConstants.ROLE_LEADER && m.IsActive)))
                .OrderBy(p => p.Name)
                .Select(p => new GetListSignableProjectDto { ProjectId = p.Id, Name = p.Name, Status = p.Status, IsQaEnabled = p.IsQaEnabled })
                .ToListAsync();
            var projectIds = projects.Select(p => p.ProjectId).ToList();

            var counts = (await _shDbContext.Submissions
                    .AsNoTracking()
                    .Where(s => projectIds.Contains(s.ProjectId) && s.FileUrlS3Object != string.Empty)
                    .GroupBy(s => s.ProjectId)
                    .Select(g => new
                    {
                        ProjectId = g.Key,
                        Total = g.Count(),
                        Signed = g.Count(s => s.SignedObjectKey != null),
                        NotChecked = g.Count(s => s.StatusCheck != SubmissionConst.CHECKED),
                        CheckedNotPassed = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa != SubmissionConst.QA_PASSED),
                    })
                    .ToListAsync())
                .ToDictionary(c => c.ProjectId);
            var pendingFiles = (await _shDbContext.Submissions
                    .AsNoTracking()
                    .Where(s => projectIds.Contains(s.ProjectId) && s.FileUrlS3Object != string.Empty && s.SignedObjectKey == null)
                    .Select(s => new { s.ProjectId, s.FileUrlS3Object })
                    .Distinct()
                    .GroupBy(s => s.ProjectId)
                    .Select(g => new { ProjectId = g.Key, Files = g.Count() })
                    .ToListAsync())
                .ToDictionary(c => c.ProjectId, c => c.Files);

            foreach (var project in projects)
            {
                if (counts.TryGetValue(project.ProjectId, out var count))
                {
                    project.TotalDocuments = count.Total;
                    project.SignedDocuments = count.Signed;
                    project.PendingDocuments = count.Total - count.Signed;
                    project.NotReadyDocuments = count.NotChecked + (project.IsQaEnabled ? count.CheckedNotPassed : 0);
                }
                project.PendingFiles = pendingFiles.GetValueOrDefault(project.ProjectId);
            }
            return projects;
        }

        public Task<List<GetListProjectSigningDocumentDto>> FindUnsignedDocuments(int projectId)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.FileUrlS3Object != string.Empty && s.SignedObjectKey == null)
                .OrderBy(s => s.Id)
                .Select(s => new GetListProjectSigningDocumentDto
                {
                    SubmissionId = s.Id,
                    FileName = s.FileName,
                    FileUrl = s.FileUrlS3Object,
                    Box = s.Box,
                    ProfileRange = s.ProfileRange,
                })
                .ToListAsync();
        }

        public Task<string?> FindFileUrl(int submissionId)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.Id == submissionId)
                .Select(s => (string?)s.FileUrlS3Object)
                .FirstOrDefaultAsync();
        }
    }
}
