namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class DecideArchiveDuplicateDto
    {
        // ArchiveConst.DUPLICATE_DECISION_*
        public int Decision { get; set; }
        public string Reason { get; set; } = String.Empty;
    }
}
