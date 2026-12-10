namespace sh.be.applications.Module.Construction.Dtos.QaAssignment
{
    // Phiếu chấm mẫu vừa sẵn sàng bốc mẫu (tạo chờ / đổi QA / vòng sau), dùng để báo QA sau khi commit
    public class SampleReadyDto
    {
        public int QaTicketId { get; set; }
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public string QaUserId { get; set; } = String.Empty;
        public string EntryUserId { get; set; } = String.Empty;
        public string? EntryUserName { get; set; }
        public int DocumentCount { get; set; }
        public bool IsNextRound { get; set; }
    }
}
