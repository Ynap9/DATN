namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class FindFondsByIdDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public int? AgencyId { get; set; }
        public string? AgencyName { get; set; }
        public int ClassificationType { get; set; }
        public int Status { get; set; }
        public DateTime? ClosedDate { get; set; }
        public string? CloseBasis { get; set; }
        public string? CloseReason { get; set; }
        public string? ClosedBy { get; set; }
        public string? ClosedByName { get; set; }
        public string? Language { get; set; }
        public List<string> LanguageNames { get; set; } = [];
        public bool RiskRecovery { get; set; }
        public string? Note { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int DossierCount { get; set; }
        public int TotalDocumentCount { get; set; }
        public int AccessionCount { get; set; }
        public int GroupCount { get; set; }
        public bool HasAccession { get; set; }
    }
}
