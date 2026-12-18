namespace kho.be.applications.Base.Dtos.Storage
{
    public class PackageArchiveDto
    {
        public int PackageType { get; set; }
        public string Objid { get; set; } = String.Empty;
        public string PackageCode { get; set; } = String.Empty;
        public string FondsCode { get; set; } = String.Empty;
        public string BuiltBy { get; set; } = String.Empty;
        public string? ArchiveCode { get; set; }
        public string? ArchiveName { get; set; }
        public string MetadataFilePrefix { get; set; } = String.Empty;
        public List<PackageArchiveElementDto> Metadata { get; set; } = new();
        public List<PackageArchiveSchemaDto> Schemas { get; set; } = new();
        public List<PackageArchiveFileDto> Files { get; set; } = new();
        public PackageArchiveFileDto? DocumentationFile { get; set; }
        // Sự kiện bảo quản ghi thêm vào PREMIS.xml của gói (gói kho dựng); null thì chỉ ghi sự kiện dựng gói như cũ
        public List<PackageArchiveEventDto>? Events { get; set; }
    }

    public class PackageArchiveSchemaDto
    {
        public string XsdFileName { get; set; } = String.Empty;
        public List<string> ElementNames { get; set; } = new();
    }

    public class PackageArchiveFileDto
    {
        public int MetadataType { get; set; }
        public string DocKey { get; set; } = String.Empty;
        public string Extension { get; set; } = String.Empty;
        public string MimeType { get; set; } = String.Empty;
        public string ObjectKey { get; set; } = String.Empty;
        public string Sha256 { get; set; } = String.Empty;
        public string MetadataFilePrefix { get; set; } = String.Empty;
        public List<PackageArchiveElementDto> Metadata { get; set; } = new();
    }

    public class PackageArchiveEventDto
    {
        public string EventType { get; set; } = String.Empty;
        public DateTime EventDate { get; set; }
        public string AgentName { get; set; } = String.Empty;
        public string? Detail { get; set; }
        public bool IsSuccess { get; set; }
        // Định danh đối tượng của sự kiện: OBJID gói (hồ sơ) hoặc mã tài liệu (văn bản)
        public string ObjectIdentifier { get; set; } = String.Empty;
    }

    public class PackageArchiveElementDto
    {
        public string ElementName { get; set; } = String.Empty;
        public string Value { get; set; } = String.Empty;
    }
}
