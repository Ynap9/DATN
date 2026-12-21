using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class StartSignatureCheckDto
    {
        // Bấm lại cùng RequestId (lỗi mạng) trả lại lượt cũ
        public Guid RequestId { get; set; }
    }

}
