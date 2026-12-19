namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class GetListPublishRequestDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Reason { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? ProposedByName { get; set; }
        public DateTime ProposedDate { get; set; }
        public int DossierCount { get; set; }
        // Người đang xem là người đề xuất: không được tự duyệt
        public bool IsMine { get; set; }
    }
}
