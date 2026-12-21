using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.domain.Module.DigitalSignature.Entities;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    // Chạy lô ký ở nền trong tiến trình API (singleton): giữ phiên, ngân sách RAM và tiến độ của các lô đang ký
    public interface ISigningRunService
    {
        void Start(SigningBatch signingBatch);
        void Stop(int signingBatchId);
        void EnsureNotRunning(int signingBatchId);
        SigningBatchProgressDto? GetProgress(int signingBatchId);
        Task RecoverAsync();
    }
}
