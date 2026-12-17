using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class FindPagingFondsDto : BaseRequestPagingDto
    {
        public int? Type { get; set; }
        public int? AgencyId { get; set; }
        public int? Status { get; set; }
    }
}
