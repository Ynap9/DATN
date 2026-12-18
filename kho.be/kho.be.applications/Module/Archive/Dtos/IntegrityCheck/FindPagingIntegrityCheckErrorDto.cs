using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class FindPagingIntegrityCheckErrorDto : BaseRequestPagingDto
    {
        public int? Kind { get; set; }
        public int? FixStatus { get; set; }
    }
}
