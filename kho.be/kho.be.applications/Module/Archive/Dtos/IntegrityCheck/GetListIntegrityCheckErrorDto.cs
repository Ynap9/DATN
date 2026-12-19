namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class GetListIntegrityCheckErrorDto
    {
        public long Id { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public int? DocumentId { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public string? FileName { get; set; }
        public string? ObjectKey { get; set; }
        public string Message { get; set; } = String.Empty;
        public int FixStatus { get; set; }
        public string FixStatusName { get; set; } = String.Empty;
        public string? FixNote { get; set; }
        public string? FixedByName { get; set; }
        public DateTime? FixedDate { get; set; }
    }
}
