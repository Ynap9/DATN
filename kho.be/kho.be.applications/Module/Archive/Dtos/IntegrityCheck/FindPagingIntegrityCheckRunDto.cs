using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class FindPagingIntegrityCheckRunDto : BaseRequestPagingDto
    {
        public int? Year { get; set; }
        public int? FondsId { get; set; }
    }
}
