using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class ViewSignatureCheckRunDto
    {
        public int BackgroundTaskId { get; set; }
        public int Status { get; set; }
        public int Progress { get; set; }
        public string? ProgressText { get; set; }
        public string? ErrorMessage { get; set; }
        // Job tháng tạo (người tạo "system") hay bấm "Kiểm ngay"
        public bool IsScheduled { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        // Số văn bản đã kiểm và số dòng theo từng trạng thái (đủ mọi trạng thái, 0 vẫn trả)
        public int DocumentCount { get; set; }
        public List<SignatureCheckCountDto> Counts { get; set; } = [];
    }

}
