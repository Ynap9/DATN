using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.shared.Utils;
using SigningBatchFile = kho.be.domain.Module.DigitalSignature.Entities.SigningBatchFile;

namespace kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    // Trạng thái trong bộ nhớ của một lô đang ký và file đi qua các chặng chuẩn bị → ký → hoàn tất
    public record SigningPreparedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, long HeldBytes);

    public record SigningSignedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, byte[] Signature, long HeldBytes);

    public class SigningRunningBatch(domain.Module.DigitalSignature.Entities.SigningBatch signingBatch, long budgetBytes)
    {
        private int _signedFiles = signingBatch.SignedFiles;
        private int _failedFiles = signingBatch.FailedFiles;
        private int _timestampFailures;

        public int Id { get; } = signingBatch.Id;
        public int TemplateId { get; } = signingBatch.TemplateId;
        public string? CreatedBy { get; } = signingBatch.CreatedBy;
        public int TotalFiles { get; } = signingBatch.TotalFiles;
        public int SignedFiles => Volatile.Read(ref _signedFiles);
        public int FailedFiles => Volatile.Read(ref _failedFiles);
        public bool AllowSigningSignedPdf { get; set; }
        public string? PauseReason { get; private set; }
        public CancellationTokenSource Cancellation { get; } = new();
        public ByteBudget Budget { get; } = new(budgetBytes);

        public void CountSigned()
        {
            Interlocked.Increment(ref _signedFiles);
        }

        public void CountFailed()
        {
            Interlocked.Increment(ref _failedFiles);
        }

        public int CountTimestampFailure()
        {
            return Interlocked.Increment(ref _timestampFailures);
        }

        public void ResetTimestampFailures()
        {
            Interlocked.Exchange(ref _timestampFailures, 0);
        }

        // Lô đã bị dừng từ ngoài (người dùng tạm dừng / huỷ, phiên đã đóng) thì lỗi phiên của worker chỉ là hệ quả, không ghi lý do:
        // ghi vào thì lúc thoát đóng phiên thêm lần nữa, trúng phiên mới người dùng vừa mở để ký tiếp
        public void Pause(string reason)
        {
            if (Cancellation.IsCancellationRequested)
            {
                return;
            }
            PauseReason ??= reason;
            Cancellation.Cancel();
        }
    }
}
