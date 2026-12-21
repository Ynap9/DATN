using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    // Chuyển một hoặc nhiều hồ sơ cùng phông sang nhóm nhỏ nhất (hoặc Chưa phân loại) của phông đó
    public class MoveArchiveDossierGroupDto
    {
        public List<int> DossierIds { get; set; } = [];
        public int TargetGroupId { get; set; }
        public string? Reason { get; set; }
    }
}
