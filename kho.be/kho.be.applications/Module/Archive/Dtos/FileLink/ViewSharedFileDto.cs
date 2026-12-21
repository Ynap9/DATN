namespace kho.be.applications.Module.Archive.Dtos.FileLink
{
    public class ViewSharedFileDto
    {
        public string FileName { get; set; } = String.Empty;
        public string Sha256 { get; set; } = String.Empty;
        public List<ViewSharedFileItemDto> Items { get; set; } = [];
    }

    public class ViewSharedFileItemDto
    {
        public int DocumentId { get; set; }
        public int OrderNo { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string FondsCode { get; set; } = String.Empty;
        // Ngày hồ sơ vào kho
        public DateTime? ImportedDate { get; set; }
        public bool IsOriginal { get; set; }
    }
}
