using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Submission.Dtos.Receive;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionReceiveService
    {
        PagingResult<ViewReceiveRegistrationDto> FindReceivePaging(FindPagingReceiveDto dto);
        ReceiveSummaryDto FindReceiveSummary(int registrationId);
        Task ReceiveRegistration(int registrationId);
        PagingResult<ViewReceiveDossierDto> FindReceiveDossiers(int registrationId, FindPagingReceiveDossierDto dto);
        List<ViewReceiveDocumentDto> FindReceiveDocuments(int dossierId);
        void ReviewDocuments(int dossierId, ReviewDocumentsDto dto);
        void ReviewDossier(int dossierId, ReviewDossierDto dto);
        void DecideDuplicate(int dossierId, DecideArchiveDuplicateDto dto);
        ProcessReportDto FindProcessReport(int registrationId);
        void SaveProcessReport(int registrationId, SaveProcessReportDto dto);
        ExportFileDto ExportProcessReport(int registrationId);
        Task SubmitForApproval(int registrationId);
        List<SubmissionDossierResultDto> FindDossierResults(int registrationId);
        Dictionary<string, object?> BuildApprovedProcessReportData(int registrationId);
    }
}
