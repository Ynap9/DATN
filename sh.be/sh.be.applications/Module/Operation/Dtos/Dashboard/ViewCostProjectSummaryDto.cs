namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    // Tổng theo bộ lọc của danh sách dự án: tiền + số văn bản; QA đạt chỉ cộng dự án bật QA, null khi không dự án nào bật
    public class ViewCostProjectSummaryDto : ViewCostMoneyDto
    {
        public int TotalDocuments { get; set; }
        public int? QaPassedDocuments { get; set; }
    }
}
