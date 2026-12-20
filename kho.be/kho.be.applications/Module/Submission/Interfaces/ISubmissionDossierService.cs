using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Dossier;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionDossierService
    {
        ViewProcessDossierDto FindProcessDossier(int registrationId);
        ViewProcessDossierZipDto FindProcessZip(int registrationId);
        ViewProcessDossierZipDto RequestProcessZip(int registrationId);
        Task<ViewSubmissionReportDto> SendReport(int registrationId);
        Task<object?> BuildProcessZipFromJob(SubmissionProcessZipParametersDto parameters, IBackgroundTaskProgress progress);
    }
}
