using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    // Luật dùng để đọc một gói: trường SIP_hoso (kiểm giá trị), trường AIP_hoso (cảnh báo thiếu trường bắt buộc), mã hợp lệ, loại tài liệu.
    // Trường SIP_tailieu chỉ có ở đường thu nộp; null thì gói tài liệu bị từ chối (nạp gói của kho chỉ nhận SIP_hoso).
    // RegistrationCode: mã đăng ký yêu cầu nộp của lần nộp đang kiểm (đường thu nộp), null ở nạp gói của kho
    public record ArchivePackageReadContext(
        string FondsCode,
        List<PackageSchemaField> PackageFields,
        List<PackageSchemaField> TextFields,
        List<PackageSchemaField> AipPackageFields,
        List<PackageSchemaField> AipTextFields,
        Dictionary<string, HashSet<string>> CodesByGroup,
        HashSet<string> DocumentTypeCodes,
        List<PackageSchemaField>? TailieuPackageFields = null,
        List<PackageSchemaField>? TailieuTextFields = null,
        string? RegistrationCode = null);

    public class ArchivePackageDocument
    {
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public Dictionary<string, string> Values { get; set; } = new();
        public string PdfEntryPath { get; set; } = String.Empty;
        public string Sha256 { get; set; } = String.Empty;
        public long Size { get; set; }
        public string? Warning { get; set; }
    }

    public class ArchivePackageReadResult
    {
        // SIP_hoso hoặc SIP_tailieu, đọc từ thuộc tính TYPE của METS gốc
        public int PackageType { get; set; } = PackageConst.SIP_HOSO;
        public string? FondsCode { get; set; }
        // fileCode trong EAD.xml
        public string? FileCode { get; set; }
        // altRecordID của metsHdr gốc: TT05 ghi mã đăng ký yêu cầu nộp, gói mẫu FPT ghi mã hồ sơ
        public string? SubmissionAgreementCode { get; set; }
        // RECORDSTATUS của metsHdr gốc; không có hoặc ngoài 5 giá trị TT05 thì là NEW
        public string RecordStatus { get; set; } = ArchiveConst.RECORD_STATUS_NEW;
        public Dictionary<string, string> DossierValues { get; set; } = new();
        public List<ArchivePackageDocument> Documents { get; set; } = new();
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        // Số tệp METS ghi kèm mã băm và đã khớp SHA-256
        public int VerifiedFileCount { get; set; }
        public int CheckedFileCount { get; set; }
        // SIP để trống trường bắt buộc của AIP_hoso: hồ sơ vào kho nhưng chưa dựng được AIP
        public bool HasAipMissingFields { get; set; }
        public bool IsValid => Errors.Count == 0;
    }

    // Kết quả từng ZIP lưu ở Accession.ResultJson
    public class ArchiveImportPackageResultDto
    {
        public int AccessionPackageId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string? FileCode { get; set; }
        public int? DossierId { get; set; }
        public int DocumentCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class ArchiveImportResultDto
    {
        public int AccessionId { get; set; }
        public int? AccessionNo { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int PendingDuplicateCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedPackageCount { get; set; }
        public List<ArchiveImportPackageResultDto> Packages { get; set; } = new();
    }

    public class ArchiveImportTaskParametersDto
    {
        public int AccessionId { get; set; }
    }

    public class ArchiveAipTaskParametersDto
    {
        public int DossierId { get; set; }
    }

    // Một gói đã đọc đạt, chờ ghi thành hồ sơ: trạng thái, mã hồ sơ và khoá PDF do nơi gọi quyết
    public record ArchivePackageWriteItem(
        ArchivePackageReadResult Read,
        AccessionPackage Package,
        int Status,
        int? DuplicateOfId,
        Func<string, string> DocumentObjectKey);
}
