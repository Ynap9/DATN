using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Submission.Dtos.Registration;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.domain.Module.Submission.Entities;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionRegistrationService
    {
        PagingResult<ViewRegistrationDto> FindRegistrationPaging(FindPagingRegistrationDto dto);
        FindRegistrationByIdDto FindRegistrationById(int id);
        int CreateRegistration(SaveRegistrationDto dto);
        void UpdateRegistration(UpdateRegistrationDto dto);
        void ReplaceCatalog(int registrationId, List<SaveCatalogItemDto> items);
        Task<int> ImportCatalogFromExcel(int registrationId, ImportCatalogDto dto);
        ExportFileDto ExportCatalogTemplate(int catalogType);
        ExportFileDto ExportCatalog(int registrationId);
        ExportFileDto BuildCatalogFile(SubmissionRegistration registration);
        Task UploadRequestLetter(int registrationId, UploadRequestLetterDto dto);
        Task<SubmitRegistrationResultDto> SubmitRegistration(int id);
        void CommentCatalogItem(int itemId, CommentCatalogItemDto dto);
        Task ReturnRegistration(int id, ReturnRegistrationDto dto);
        Task AgreeRegistration(int id, AgreeRegistrationDto dto);
        Task RejectRegistration(int id, RejectRegistrationDto dto);
        List<RegistrationFondsDto> FindFondsForRegistration();
        List<RegistrationFondsDto> FindFondsForReview(int registrationId);
        RegistrationAgencyDto? FindCurrentAgency();
        List<RegistrationAgencyOptionDto> FindAgencyOptions();
        Task DeleteRegistration(int id);
        FindHandoverDto FindHandover(int registrationId);
        void SaveHandover(int registrationId, SaveHandoverDto dto);
        ExportFileDto ExportHandoverReport(int registrationId);
        ExportFileDto BuildHandoverFile(SubmissionRegistration registration);
    }
}
