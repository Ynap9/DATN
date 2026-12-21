using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class FindPagingSignatureCheckItemDto : BaseRequestPagingDto
    {
        // Lặp lại tham số để lọc nhiều trạng thái: ?status=3&status=4
        [FromQuery(Name = "status")]
        public List<int>? Statuses { get; set; }
        [FromQuery(Name = "fondsId")]
        public int? FondsId { get; set; }
    }

}
