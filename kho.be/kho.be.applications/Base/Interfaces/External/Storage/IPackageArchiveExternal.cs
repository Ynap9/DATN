using kho.be.applications.Base.Dtos.Storage;

namespace kho.be.applications.Base.Interfaces.External.Storage
{
    public interface IPackageArchiveExternal
    {
        // onStepDone (tuỳ chọn) gọi sau mỗi file tải xong và sau khi nén, để nơi gọi báo nhịp sống khi một gói chạy lâu
        Task<long> BuildAsync(PackageArchiveDto dto, string objectKey, Func<Task>? onStepDone = null);
    }
}
