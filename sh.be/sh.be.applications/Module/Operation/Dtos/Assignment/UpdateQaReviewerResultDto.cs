namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class UpdateQaReviewerResultDto
    {
        // Người nhập mới được phân hoặc đổi sang QA khác
        public int AssignedCount { get; set; }
        // Người nhập được bỏ phân (về "chưa phân")
        public int UnassignedCount { get; set; }
        // Người nhập đã đúng trạng thái yêu cầu, không đổi gì
        public int UnchangedCount { get; set; }
    }
}
