namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    // Một người nhập của cặp và QA đang chấm người đó; qaUserId null = chưa phân
    public class GetListQaReviewerDto
    {
        public string DataUserId { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public bool IsActive { get; set; }
        // Số phiếu nhập liệu đang hoạt động của người nhập trong cặp
        public int HeldTicketCount { get; set; }
        public string? QaUserId { get; set; }
        public string? QaUserName { get; set; }
        public string? QaFullName { get; set; }
    }
}
