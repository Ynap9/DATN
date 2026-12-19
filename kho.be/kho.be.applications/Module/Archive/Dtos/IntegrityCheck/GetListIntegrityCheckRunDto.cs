namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class GetListIntegrityCheckRunDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public string Device { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int? BackgroundTaskId { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int ErrorCount { get; set; }
        public string? CreatedByName { get; set; }
    }
}
