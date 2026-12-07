using sh.be.applications.Base.Dtos.Ai;

namespace sh.be.applications.Base.Interfaces.External.Ai
{
    // Điều phối lời gọi model dùng chung mọi tác vụ, mọi máy chạy sh.be; không kết nối được thì ném lỗi tạm thời (923), không bao giờ cho qua
    public interface IAiCallGateExternal
    {
        bool IsAvailable { get; }
        Task<AiCallGateResultDto> TryAcquireAsync(AiCallGateRequestDto request);
        Task ReleaseCallsAsync(AiCallLeaseDto lease, int actualCalls);
        Task ReleaseBudgetAsync(AiCallLeaseDto lease);
    }
}
