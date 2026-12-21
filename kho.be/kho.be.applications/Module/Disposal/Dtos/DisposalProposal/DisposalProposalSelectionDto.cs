using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    // WarningAcknowledged: đã tích "Đã xem cảnh báo", bắt buộc với dòng có cảnh báo
    public class DisposalProposalSelectionDto
    {
        public int ListItemId { get; set; }
        public bool WarningAcknowledged { get; set; }
    }
}
