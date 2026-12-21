using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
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
}
