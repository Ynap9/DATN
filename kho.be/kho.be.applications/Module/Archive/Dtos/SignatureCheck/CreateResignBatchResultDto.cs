using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class CreateResignBatchResultDto
    {
        // Mở màn Ký số ?batchId= để ký
        public int SigningBatchId { get; set; }
    }

}
