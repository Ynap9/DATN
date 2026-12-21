using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class CreateResignBatchDto
    {
        public List<int> DocumentIds { get; set; } = [];
        public int TemplateId { get; set; }
    }

}
