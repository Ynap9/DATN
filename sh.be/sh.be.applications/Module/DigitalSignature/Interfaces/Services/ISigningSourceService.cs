namespace sh.be.applications.Module.DigitalSignature.Interfaces.Services
{
    // Cổng ghi kết quả ký về văn bản, Construction triển khai; không mở và không commit transaction
    public interface ISigningSourceService
    {
        // Đánh dấu đã ký mọi văn bản cùng dự án và cùng link PDF với văn bản đại diện; dự án đã rời nghiệm thu / xong thì bỏ qua, trả số văn bản được đánh dấu
        Task<int> MarkSigned(int representativeSubmissionId, int signingBatchId, string signedObjectKey, DateTime signedDate);
        // Gỡ dấu đã ký của mọi văn bản thuộc lô vừa bị xoá (bản ký của lô bị xoá theo), trả số văn bản được gỡ
        Task<int> ClearSigned(int signingBatchId);
        // Chặn xoá lô khi bản ký của lô là bản duy nhất (văn bản đã giải phóng file gốc, hoặc dự án đang giải phóng kho) → 372
        Task EnsureBatchDeletable(int signingBatchId);
        // Đọc PDF của văn bản đại diện (ưu tiên object key trên kho của hệ thống, không khớp thì tải qua HTTP), quá maxBytes thì báo lỗi
        Task<byte[]> ReadPdf(int submissionId, long maxBytes, CancellationToken cancellationToken);
    }
}
