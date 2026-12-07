namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardDocumentsDto
    {
        public int Total { get; set; }
        public int Checked { get; set; }
        public int NotChecked { get; set; }
        public int Returned { get; set; }
        public int ReturnedHeld { get; set; }
        public int ReturnedPool { get; set; }
        public int QaPassed { get; set; }
        public int WaitingQa { get; set; }
        public int CheckedNoQa { get; set; }
    }
}
