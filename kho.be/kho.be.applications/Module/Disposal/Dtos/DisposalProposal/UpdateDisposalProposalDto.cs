using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    // Items là toàn bộ dòng của đề nghị sau khi sửa; để trống là gỡ hết dòng
    public class UpdateDisposalProposalDto
    {
        public string? Note { get; set; }
        public List<DisposalProposalSelectionDto> Items { get; set; } = [];
    }
}
