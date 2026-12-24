using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    // Luật dùng để đọc một gói: trường SIP_hoso (kiểm giá trị), trường AIP_hoso (cảnh báo thiếu trường bắt buộc), mã hợp lệ, loại tài liệu.
    // Trường SIP_tailieu chỉ có ở đường thu nộp; null thì gói tài liệu bị từ chối (nạp gói của kho chỉ nhận SIP_hoso).
    // RegistrationCode: mã đăng ký yêu cầu nộp của lần nộp đang kiểm (đường thu nộp), null ở nạp gói của kho.
    // RejectAipMissing: thu nộp chấm Không đạt gói thiếu trường bắt buộc của AIP để cơ quan bổ sung; nạp gói của kho chỉ cảnh báo, viên chức điền sau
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
        string? RegistrationCode = null,
        bool RejectAipMissing = false);
}
