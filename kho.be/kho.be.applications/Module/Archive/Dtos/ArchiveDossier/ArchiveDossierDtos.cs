using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class ViewArchiveTreeDto
    {
        public int PendingDuplicateCount { get; set; }
        public List<ViewArchiveTreeFondsDto> Fonds { get; set; } = [];
    }

    public class ViewArchiveTreeFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public int DossierCount { get; set; }
        public List<ViewArchiveTreeGroupDto> Groups { get; set; } = [];
    }

    public class ViewArchiveTreeGroupDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public int Level { get; set; }
        public string? Number { get; set; }
        public string Name { get; set; } = String.Empty;
        public bool IsSystem { get; set; }
        public bool HasChildren { get; set; }
        public int DossierCount { get; set; }
    }

    public class FindPagingArchiveDossierDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "fondsId")]
        public int? FondsId { get; set; }
        [FromQuery(Name = "groupId")]
        public int? GroupId { get; set; }
        [FromQuery(Name = "mode")]
        public string? Mode { get; set; }
        [FromQuery(Name = "maintenance")]
        public string? Maintenance { get; set; }
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        [FromQuery(Name = "publishLevel")]
        public int? PublishLevel { get; set; }
    }

    public class GetListArchiveDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public int GroupId { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int DocumentCount { get; set; }
        public int NumberOfPage { get; set; }
        public string Maintenance { get; set; } = String.Empty;
        public string? MaintenanceName { get; set; }
        public int? ExpiryYear { get; set; }
        public string Mode { get; set; } = String.Empty;
        public string? ModeName { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool AipOutdated { get; set; }
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
    }

    public class FindArchiveDossierByIdDto
    {
        public int Id { get; set; }
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public int GroupId { get; set; }
        public List<ArchiveDossierGroupPathDto> GroupPath { get; set; } = [];
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string Mode { get; set; } = String.Empty;
        public string? ModeName { get; set; }
        public string Maintenance { get; set; } = String.Empty;
        public string? MaintenanceName { get; set; }
        public int? ExpiryYear { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool AipOutdated { get; set; }
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
        public DateTime? AipBuiltDate { get; set; }
        public int? DuplicateOfId { get; set; }
        public string? DecisionNote { get; set; }
        public int AccessionId { get; set; }
        public int? AccessionNo { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public int EditCount { get; set; }
        public int EditLogCount { get; set; }
        public DateTime? LastEditDate { get; set; }
        public string? LastEditByName { get; set; }
        public List<ArchiveDossierFieldDto> Fields { get; set; } = [];
    }

    public class ArchiveDossierGroupPathDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
    }

    public class ArchiveDossierFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public string? CodeGroup { get; set; }
        public bool AllowMultipleValues { get; set; }
        public int? MaxLength { get; set; }
        public string? Value { get; set; }
        public string? ValueName { get; set; }
        public List<ArchiveFilterCodeDto> Codes { get; set; } = [];
    }

    public class FindPagingArchiveDossierDocumentDto : BaseRequestPagingDto
    {
    }

    public class GetListArchiveDossierDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
        public string? IssuedDate { get; set; }
        public string? NumberOfPage { get; set; }
        public string FileName { get; set; } = String.Empty;
        public long FileSize { get; set; }
        public string Sha256 { get; set; } = String.Empty;
        public string? Warning { get; set; }
    }

    public class ViewArchiveFileUrlDto
    {
        public string Url { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
