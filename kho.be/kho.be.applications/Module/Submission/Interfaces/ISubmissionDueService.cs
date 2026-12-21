using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Submission.Dtos.Due;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Interfaces
{
    public interface ISubmissionDueService
    {
        PagingResult<ViewSubmissionDueDto> FindDuePaging(FindPagingSubmissionDueDto dto);
        ExportFileDto ExportDue(FindPagingSubmissionDueDto dto);
        List<ViewSubmissionDueDto> FindDueAgencies(DateTime today);
        Task<SubmissionDueRemindResultDto> RemindDue();
    }
}
