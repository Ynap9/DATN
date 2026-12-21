namespace kho.be.applications.Base.Interfaces.External.Storage
{
    public interface IFileStorageExternal
    {
        Task UploadPrivateAsync(Stream content, string objectKey, string contentType, CancellationToken cancellationToken = default);
        Task<byte[]> DownloadAsync(string objectKey, CancellationToken cancellationToken = default);
        Task DownloadToAsync(string objectKey, Stream destination, CancellationToken cancellationToken = default);
        string GetTemporaryUrl(string objectKey, string fileName, TimeSpan lifetime, bool isInline = false);
        // Object còn trên kho không (đã bị dọn thì false); lỗi khác của kho vẫn ném
        Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken = default);
        // Dung lượng object (byte); object không còn thì null, lỗi khác của kho vẫn ném
        Task<long?> TryGetSizeAsync(string objectKey, CancellationToken cancellationToken = default);
        // Không ném lỗi: xoá hỏng chỉ ghi log
        Task DeleteAsync(string objectKey);
        Task DeleteByPrefixAsync(string objectKeyPrefix);
        // Kho file và bucket còn truy cập được không; lỗi của kho thì ném
        Task CheckBucketAsync(CancellationToken cancellationToken = default);
        // Liệt kê object theo prefix (null / trống là cả bucket); modifiedAfterUtc có thì chỉ lấy object sửa sau mốc
        IAsyncEnumerable<StorageObjectInfo> ListAsync(string? prefix, DateTime? modifiedAfterUtc = null, CancellationToken cancellationToken = default);
    }
}
