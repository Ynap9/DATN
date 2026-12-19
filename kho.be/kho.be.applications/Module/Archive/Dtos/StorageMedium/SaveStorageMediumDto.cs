namespace kho.be.applications.Module.Archive.Dtos.StorageMedium
{
    public class SaveStorageMediumDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public string? SerialNumber { get; set; }
        public decimal? CapacityGb { get; set; }
        public int Purpose { get; set; }
        public string? Location { get; set; }
        public DateTime? InUseDate { get; set; }
        public int? DurabilityYears { get; set; }
        public DateTime? DurabilityEndDate { get; set; }
        public string? Note { get; set; }
    }
}
