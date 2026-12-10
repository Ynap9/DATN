namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class UpdateQaReviewerDto
    {
        public List<string> DataUserIds { get; set; } = new();
        // null = bỏ phân QA của các người nhập đã chọn
        public string? QaUserId { get; set; }
    }
}
