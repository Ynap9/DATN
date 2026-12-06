namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardProgressDto
    {
        public decimal Percent { get; set; }
        public decimal DeltaPoints { get; set; }
        public int CheckedInPeriod { get; set; }
        public decimal AveragePerDay { get; set; }
        public int? EtaDays { get; set; }
    }
}
