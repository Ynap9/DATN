namespace sh.be.applications.Module.Construction.Dtos.QaAssignment
{
    public class UpdateQaSamplingConfigDto
    {
        public int ProjectId { get; set; }
        public bool IsEnabled { get; set; }
        public decimal SamplePercent { get; set; }
        public decimal ThresholdPercent { get; set; }
    }
}
