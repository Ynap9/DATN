using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    // Ký số văn bản trên kho bằng lô ký thường (token qua plugin): tệp lưu trữ chưa ký của một lần nạp và văn bản do hệ thống sinh
    public interface ISystemSigningService
    {
        AccessionSigningSummaryDto FindAccessionSummary(int accessionId);
        CreateAccessionSigningBatchResultDto CreateForAccession(CreateAccessionSigningBatchDto dto);
        Task<int> CreateBatch(CreateSystemSigningBatchDto dto);
        Task ApplySignedFile(int signingBatchFileId);
        string? FindLatestSignedObjectKey(string refType, int refId);
    }
}
