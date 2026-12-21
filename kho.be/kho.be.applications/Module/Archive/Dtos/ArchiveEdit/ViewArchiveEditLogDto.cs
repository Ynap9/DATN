using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    public class ArchiveEditChangeDto
    {
        public string Field { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? OldText { get; set; }
        public string? NewText { get; set; }
    }

    public class ViewArchiveEditLogDto
    {
        // 0 cho dòng Giá trị ban đầu (không lưu trong bảng)
        public int Id { get; set; }
        public int Kind { get; set; }
        public bool IsInitial { get; set; }
        public string? Note { get; set; }
        public List<ArchiveEditChangeDto> Changes { get; set; } = [];
        public string? Reason { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedByName { get; set; }
        public int? RestoreOfId { get; set; }
        public bool CanRestore { get; set; }
    }
}
