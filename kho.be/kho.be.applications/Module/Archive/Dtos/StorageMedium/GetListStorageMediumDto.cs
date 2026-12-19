namespace kho.be.applications.Module.Archive.Dtos.StorageMedium
{
    public class GetListStorageMediumDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public int Purpose { get; set; }
        public string PurposeName { get; set; } = String.Empty;
        public decimal? CapacityGb { get; set; }
        public DateTime InUseDate { get; set; }
        public int? DurabilityYears { get; set; }
        public DateTime? DurabilityEndDate { get; set; }
        public DateTime ConvertDeadline { get; set; }
        public int DeadlineState { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int? ReplacedById { get; set; }
        public string? ReplacedByCode { get; set; }
        public DateTime? ConvertedDate { get; set; }
    }
}
