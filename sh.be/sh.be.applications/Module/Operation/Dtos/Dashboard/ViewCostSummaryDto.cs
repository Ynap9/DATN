namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostSummaryDto : ViewCostMoneyDto
    {
        public int TotalDocuments { get; set; }
        public int CheckedDocuments { get; set; }
    }
}
