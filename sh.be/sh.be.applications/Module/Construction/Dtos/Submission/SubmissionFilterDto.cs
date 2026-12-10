using Microsoft.AspNetCore.Mvc;

namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class SubmissionFilterDto : ISubmissionFilter
    {
        [FromQuery(Name = "projectId")]
        public int ProjectId { get; set; }

        [FromQuery(Name = "documentTypeId")]
        public int DocumentTypeId { get; set; }

        [FromQuery(Name = "statusCheck")]
        public int? StatusCheck { get; set; }

        [FromQuery(Name = "statusQa")]
        public int? StatusQa { get; set; }

        [FromQuery(Name = "documentFieldId1")]
        public int? DocumentFieldId1 { get; set; }

        [FromQuery(Name = "fieldValue1")]
        public string? FieldValue1 { get; set; }

        [FromQuery(Name = "isEmpty1")]
        public bool? IsEmpty1 { get; set; }

        [FromQuery(Name = "documentFieldId2")]
        public int? DocumentFieldId2 { get; set; }

        [FromQuery(Name = "fieldValue2")]
        public string? FieldValue2 { get; set; }

        [FromQuery(Name = "isEmpty2")]
        public bool? IsEmpty2 { get; set; }

        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        [FromQuery(Name = "qaTicketId")]
        public int? QaTicketId { get; set; }

        // Chỉ văn bản có dòng QA trong / ngoài mẫu của vòng chấm hiện tại (đi kèm qaTicketId)
        [FromQuery(Name = "isSample")]
        public bool? IsSample { get; set; }

        [FromQuery(Name = "assignmentTicketId")]
        public int? AssignmentTicketId { get; set; }

        // true: chỉ văn bản về pool (bị trả, không còn người nhập giữ); Data / QA gửi lên bị bỏ qua
        [FromQuery(Name = "inPool")]
        public bool? InPool { get; set; }
    }
}
