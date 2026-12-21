namespace kho.be.applications.Base.Interfaces.External.Storage
{
    // Bộ sao lưu thứ hai: bucket MinIO riêng (TT05 Đ30.1 lưu hai bộ); chép qua tệp tạm nên hai bộ có thể khác server
    public interface IBackupStorageExternal
    {
        bool IsConfigured { get; }
        Task CheckBucketAsync(CancellationToken cancellationToken = default);
        IAsyncEnumerable<StorageObjectInfo> ListAsync(string prefix, DateTime? modifiedAfterUtc = null, CancellationToken cancellationToken = default);
        Task<BackupCopyResult> CopyFromPrimaryAsync(string primaryKey, string backupKey, CancellationToken cancellationToken = default);
        // Chép về bucket chính; expectedSha256 có mà lệch thì không ghi (Written = false), giữ nguyên tệp đang có ở bucket chính
        Task<BackupCopyResult> CopyToPrimaryAsync(string backupKey, string primaryKey, string? expectedSha256 = null, CancellationToken cancellationToken = default);
        Task UploadAsync(Stream content, string backupKey, string contentType, CancellationToken cancellationToken = default);
        Task<byte[]> DownloadAsync(string backupKey, CancellationToken cancellationToken = default);
        string GetTemporaryUrl(string backupKey, string fileName, TimeSpan lifetime);
        // Xoá một object; object không còn thì bỏ qua, lỗi khác của kho vẫn ném
        Task DeleteAsync(string backupKey, CancellationToken cancellationToken = default);
        Task DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
    }
}
