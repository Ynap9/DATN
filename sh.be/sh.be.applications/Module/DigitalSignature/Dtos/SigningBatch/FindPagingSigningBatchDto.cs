using Microsoft.AspNetCore.Mvc;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class FindPagingSigningBatchDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
        [FromQuery(Name = "createdBy")]
        public string? CreatedBy { get; set; }
    }
}
