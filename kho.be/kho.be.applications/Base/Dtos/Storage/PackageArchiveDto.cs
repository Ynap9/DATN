using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Base.Dtos.Storage
{
    public class PackageArchiveDto
    {
        public int PackageType { get; set; }
        public string Objid { get; set; } = String.Empty;
        public string PackageCode { get; set; } = String.Empty;
        // Mã đăng ký yêu cầu nộp của gói SIP; null là chưa có đăng ký
        public string? RegistrationCode { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string BuiltBy { get; set; } = String.Empty;
        // Tài khoản người đóng gói, ghi thành tác nhân trong PREMIS
        public string? BuiltByUserId { get; set; }
        public string? ArchiveCode { get; set; }
        public string? ArchiveName { get; set; }
        public string MetadataFilePrefix { get; set; } = String.Empty;
        public List<PackageArchiveElementDto> Metadata { get; set; } = new();
        public List<PackageArchiveSchemaDto> Schemas { get; set; } = new();
        public List<PackageArchiveFileDto> Files { get; set; } = new();
        public PackageArchiveFileDto? DocumentationFile { get; set; }
        // OBJID của gói nộp đã đưa hồ sơ vào kho, trước khi kho cấp mã gói mới
        public string? SipObjid { get; set; }
        // RECORDSTATUS của METS: gói mới hay gói thay cho gói đã dựng trước đó
        public string RecordStatus { get; set; } = PackageBuildConst.RECORD_STATUS_NEW;
        // Lịch sử bảo quản của gói kho dựng, gồm cả sự kiện tạo gói này; null là gói đóng ở màn Đóng gói
        public List<PackageArchiveEventDto>? Events { get; set; }
        // Sự kiện niêm phong gói bằng dấu thời gian; null là gói không cần niêm phong
        public PackageArchiveEventDto? SealEvent { get; set; }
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
        public string EventId { get; set; } = Guid.NewGuid().ToString();
        public string EventType { get; set; } = String.Empty;
        public DateTime EventDate { get; set; }
        // Tài khoản người làm; null là hệ thống tự chạy
        public string? AgentUserId { get; set; }
        public string AgentName { get; set; } = String.Empty;
        public string? Detail { get; set; }
        public bool IsSuccess { get; set; }
        // Mã tài liệu của sự kiện văn bản; null là sự kiện của cả hồ sơ
        public string? DocKey { get; set; }
    }
}
