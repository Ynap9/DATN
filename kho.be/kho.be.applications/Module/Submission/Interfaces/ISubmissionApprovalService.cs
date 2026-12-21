using kho.be.domain.Module.Submission.Entities;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Submission.Dtos.Approval;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionApprovalService
    {
        PagingResult<ViewApprovalRegistrationDto> FindApprovalPaging(FindPagingApprovalDto dto);
        Task Approve(int registrationId, ApproveSubmissionDto dto);
        Task SendBack(int registrationId, SendBackSubmissionDto dto);
        List<ViewMinutesDto> FindMinutes(int registrationId);
        IQueryable<SubmissionMinutes> FindApplicableMinutesQuery(SubmissionRegistration registration);
        ViewMinutesDto SaveMinutesInput(int minutesId, SaveMinutesInputDto dto);
        Task<List<ViewMinutesDto>> GenerateMinutes(int registrationId, int? kind);
        ViewArchiveFileUrlDto FindMinutesFileUrl(int minutesId, int version);
        Task<int> CreateSigningBatch(CreateMinutesSigningBatchDto dto);
        List<ViewAgencyMinutesDto> FindAgencyMinutes(int registrationId);
        Task UploadAgencySigned(int minutesId, IFormFile file, CancellationToken cancellationToken);
        ViewReturnZipDto FindReturnZip(int registrationId);
        ViewReturnZipDto RequestReturnZip(int registrationId);
        Task<object?> BuildReturnZipFromJob(SubmissionReturnZipParametersDto parameters, IBackgroundTaskProgress progress);
    }
}
