using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.PreservationEvent
{
    public class FindPagingPreservationEventDto : BaseRequestPagingDto
    {
        public int DossierId { get; set; }
        public string? EventType { get; set; }
        // PreservationEventConst.SCOPE_*: 0 hồ sơ và tài liệu, 1 chỉ hồ sơ, 2 chỉ tài liệu
        public int Scope { get; set; }
    }
}
