using Microsoft.AspNetCore.Mvc;

namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ExportSubmissionDto : SubmissionFilterDto
    {
        [FromQuery(Name = "columns")]
        public List<string>? Columns { get; set; }

        [FromQuery(Name = "includeProfileSummary")]
        public bool IncludeProfileSummary { get; set; }

        // Chỉ route tạo tác vụ: gửi lại cùng giá trị thì nhận lại tác vụ cũ, không tạo thêm
        [FromQuery(Name = "requestId")]
        public Guid? RequestId { get; set; }
    }
}
