namespace sh.be.applications.Module.Construction.Dtos.QaAssignment
{
    public class ViewQaSamplingConfigDto
    {
        public int ProjectId { get; set; }
        public bool IsEnabled { get; set; }
        public decimal SamplePercent { get; set; }
        public decimal ThresholdPercent { get; set; }
        public bool IsDefault { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
