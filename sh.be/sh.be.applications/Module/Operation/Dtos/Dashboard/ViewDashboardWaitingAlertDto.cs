namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardWaitingAlertDto
    {
        public int Count { get; set; }
        public DateTime? OldestBatchDate { get; set; }
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
    }
}
