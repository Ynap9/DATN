using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Dossier;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionDossierService
    {
        ViewProcessDossierDto FindProcessDossier(int registrationId);
        Task<ExportFileDto> DownloadProcessFile(int registrationId, int group, int? refId);
        ViewProcessDossierZipDto FindProcessZip(int registrationId);
        ViewProcessDossierZipDto RequestProcessZip(int registrationId);
        Task<ViewSubmissionReportDto> SendReport(int registrationId);
        Task<object?> BuildProcessZipFromJob(SubmissionProcessZipParametersDto parameters, IBackgroundTaskProgress progress);
    }
}
