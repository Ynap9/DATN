using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class FindArchiveDossierByIdDto
    {
        public int Id { get; set; }
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public int GroupId { get; set; }
        public List<ArchiveDossierGroupPathDto> GroupPath { get; set; } = [];
        public string FileCode { get; set; } = String.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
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
        public string? SipObjid { get; set; }
        public DateTime? AipBuiltDate { get; set; }
        public DateTime? AipSealedDate { get; set; }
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
}
