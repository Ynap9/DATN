using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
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
}
