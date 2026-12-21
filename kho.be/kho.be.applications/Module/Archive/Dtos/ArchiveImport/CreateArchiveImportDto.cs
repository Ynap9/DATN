using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    public class CreateArchiveImportDto
    {
        public int FondsId { get; set; }
        public int AgencyId { get; set; }
        public List<IFormFile> Files { get; set; } = new();
        // Gửi lại cùng RequestId trả lần nộp cũ, không tạo lần nộp mới
        public Guid RequestId { get; set; }
    }
}
