using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    // Values theo mã trường của loại văn bản; trường không gửi giữ nguyên, gửi rỗng là xoá giá trị
    public class UpdateArchiveDocumentDto
    {
        public int Id { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
        public string? Reason { get; set; }
    }
}
