using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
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
        // OBJID của METS gốc
        public string? Objid { get; set; }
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
}
