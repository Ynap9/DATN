using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    // Kết quả soi một file lúc tải lên: FileRole null là không nhận; IsSkipped là bỏ qua (không báo lỗi), còn lại là từ chối
    public record PackageUploadCheck(string RelativePath, string FileName, string Extension, string? FileRole, string? Reason, bool IsSkipped)
    {
        public bool IsAccepted => FileRole != null;
    }

    // Kết quả kiểm giá trị theo cấu hình đóng gói; Messages giữ đúng thứ tự phát hiện của cả lỗi lẫn cảnh báo
    public class PackageFieldValidationResult
    {
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public List<string> Messages { get; } = new();

        public void AddError(string message)
        {
            Errors.Add(message);
            Messages.Add(message);
        }

        public void AddWarning(string message)
        {
            Warnings.Add(message);
            Messages.Add(message);
        }
    }

    public record PackageVerifySchema(int MetadataType, string Name, string XsdFileName, string MetadataFilePrefix, List<PackageSchemaField> Fields);

    public record PackageVerifyConfig(List<PackageVerifySchema> Schemas, Dictionary<string, HashSet<string>> CodesByGroup);

    // Sheets null là không đọc được file Excel
    public record PackageExcelWorkbook(PackageDocument Excel, Dictionary<string, SheetTable>? Sheets);

    public record PackageMatchedColumn(string Header, string ElementName, string DisplayName, double Score);

    public record PackageSheetReport(string SheetName, int MetadataType, List<PackageMatchedColumn> Matched, List<string> Missing, List<string> MissingRequired, List<string> Unused);

    public record PackageExcelReport(int ExcelDocumentId, string RelativePath, List<string> Errors, List<PackageSheetReport> Sheets);

    // Columns: thẻ metadata → chỉ số cột trong sheet
    public record PackageSheetMatch(PackageVerifySchema Schema, Dictionary<string, int> Columns, PackageSheetReport Report);

    public record PackageVerifyPlan(List<PackageDossierCheck> Dossiers, List<PackageDocumentCheck> Documents, List<PackageExcelReport> ExcelReports, bool HasErrorOutsideDossier);

    public class PackageDossierCheck(PackageDossier dossier)
    {
        public PackageDossier Dossier { get; } = dossier;
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public bool HasAuthFile { get; set; }
    }

    public class PackageDocumentCheck(PackageDocument document)
    {
        public PackageDocument Document { get; } = document;
        public string FileRole { get; set; } = document.FileRole;
        public PackageDossier? Dossier { get; set; }
        public int? MetadataType { get; set; }
        public string? DocKey { get; set; }
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
    }

    public class PackageDocumentRow(PackageSheetMatch match, SheetRow row, string docKey, PackageDossierCheck? dossierCheck, string? dossierError)
    {
        public PackageSheetMatch Match { get; } = match;
        public SheetRow Row { get; } = row;
        public string DocKey { get; } = docKey;
        public PackageDossierCheck? DossierCheck { get; } = dossierCheck;
        public string? DossierError { get; } = dossierError;
        public bool HasFile { get; set; }
    }

    public class PackageExcelContext(PackageDocument excel, string folder)
    {
        public PackageDocument Excel { get; } = excel;
        public string Folder { get; } = folder;
        public Dictionary<int, (PackageSheetMatch Match, List<SheetRow> Rows)> Sheets { get; } = new();
        public List<PackageDossierCheck> Dossiers { get; } = new();
        public List<PackageDocumentRow> Rows { get; } = new();
    }
}
