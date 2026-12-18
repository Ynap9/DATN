using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    // Giá trị dạng như EAD: ngày dd/MM/yyyy, số nguyên, mã "01"; rỗng là bỏ giá trị
    public class UpdateArchiveDossierDto
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string? Language { get; set; }
        public string? Keyword { get; set; }
        public string? NumberOfPaper { get; set; }
        public string? Maintenance { get; set; }
        public string? Mode { get; set; }
        public string? Format { get; set; }
        public string? InforSign { get; set; }
        public string? ConfidenceLevel { get; set; }
        public string? PaperFileCode { get; set; }
        public string? Description { get; set; }
        public string? Reason { get; set; }
    }

    // Values theo mã trường của loại văn bản; trường không gửi giữ nguyên, gửi rỗng là xoá giá trị
    public class UpdateArchiveDocumentDto
    {
        public int Id { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
        public string? Reason { get; set; }
    }

    public class RestoreArchiveEditLogDto
    {
        public string? Reason { get; set; }
    }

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

    public class ArchiveRestorePreviewItemDto
    {
        public string Field { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public string? Current { get; set; }
        public string? AfterRestore { get; set; }
    }

    public class ViewArchiveRebuildAipDto
    {
        public int BackgroundTaskId { get; set; }
    }

    public class FindArchiveDocumentForEditDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
        public int DossierId { get; set; }
        public string DossierFileCode { get; set; } = String.Empty;
        public int DossierStatus { get; set; }
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public List<ArchiveDossierGroupPathDto> GroupPath { get; set; } = [];
        public int DocumentTypeId { get; set; }
        public string DocumentTypeCode { get; set; } = String.Empty;
        public string DocumentTypeName { get; set; } = String.Empty;
        public int Position { get; set; }
        public int Total { get; set; }
        public int? PreviousId { get; set; }
        public int? NextId { get; set; }
        public string FileUrl { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
        public string? Warning { get; set; }
        public int EditableCount { get; set; }
        public int LockedCount { get; set; }
        public List<ArchiveDocumentEditFieldDto> Fields { get; set; } = [];
    }

    public class ArchiveDocumentEditFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public string? CodeGroup { get; set; }
        public bool AllowMultipleValues { get; set; }
        public int? MaxLength { get; set; }
        public bool AllowEdit { get; set; }
        public bool IsRequired { get; set; }
        public int Source { get; set; }
        public string? Value { get; set; }
        public List<ArchiveFilterCodeDto> Codes { get; set; } = [];
    }

    // Chuyển một hoặc nhiều hồ sơ cùng phông sang nhóm nhỏ nhất (hoặc Chưa phân loại) của phông đó
    public class MoveArchiveDossierGroupDto
    {
        public List<int> DossierIds { get; set; } = [];
        public int TargetGroupId { get; set; }
        public string? Reason { get; set; }
    }
}
