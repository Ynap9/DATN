namespace kho.be.applications.Base.Interfaces.External.Storage
{
    // Một object khi liệt kê bucket: khoá, dung lượng, lần sửa cuối (UTC)
    public record StorageObjectInfo(string Key, long Size, DateTime LastModifiedUtc);

    // Kết quả chép một tệp giữa hai bộ: dung lượng, SHA-256 (hex thường) tính trong lúc chép, đã ghi vào đích chưa
    public record BackupCopyResult(long Size, string Sha256, bool Written);
}
