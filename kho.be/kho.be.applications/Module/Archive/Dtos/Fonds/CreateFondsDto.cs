namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class CreateFondsDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public int? AgencyId { get; set; }
        public int ClassificationType { get; set; }
        public string? Language { get; set; }
        public bool RiskRecovery { get; set; }
        public string? Note { get; set; }
    }
}
