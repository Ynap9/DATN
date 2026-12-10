namespace sh.be.applications.Module.Construction.Dtos.QaAssignment
{
    // Phiếu nhập liệu mà phiếu chấm mẫu chấm: người giữ và các văn bản chưa xoá còn thuộc phiếu
    public class SampleTicketSourceDto
    {
        public int DataTicketId { get; set; }
        public string EntryUserId { get; set; } = String.Empty;
        public List<SampleSourceDocumentDto> Documents { get; set; } = new();
    }

    public class SampleSourceDocumentDto
    {
        public int SubmissionId { get; set; }
        public int StatusCheck { get; set; }
        public int StatusQa { get; set; }
    }
}
