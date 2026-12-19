using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Package;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionPackageService
    {
        Task<UploadSubmissionPackageResultDto> UploadPackages(int registrationId, UploadSubmissionPackageDto dto);
        FindSubmissionPackagesDto FindPackages(int registrationId);
        Task DeletePackage(int id);
        Task<SubmissionPackageCheckResultDto> CheckPackageFromJob(SubmissionPackageCheckParametersDto parameters, string? userId, IBackgroundTaskProgress progress);
        void FailInterrupted(SubmissionPackageCheckParametersDto parameters, string message);
        Task UploadAttachments(int registrationId, UploadSubmissionAttachmentDto dto);
        FindSubmissionAttachmentsDto FindAttachments(int registrationId);
        string FindAttachmentUrl(int id);
        Task DeleteAttachment(int id);
    }
}
