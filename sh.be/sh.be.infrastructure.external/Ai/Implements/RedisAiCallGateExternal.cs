using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Dtos.Ai;
using sh.be.applications.Base.Interfaces.External.Ai;
using sh.be.infrastructure.external.Cache.Base;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using StackExchange.Redis;

namespace sh.be.infrastructure.external.Ai.Implements
{
    // Redis là chỗ duy nhất mọi tác vụ, mọi máy chạy sh.be cùng thấy nên giữ được giới hạn chung của nhà cung cấp và token đang bay của dự án
    public class RedisAiCallGateExternal : IAiCallGateExternal
    {
        private readonly RedisConnection _redis;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<RedisAiCallGateExternal> _logger;

        public RedisAiCallGateExternal(RedisConnection redis, TimeProvider timeProvider, ILogger<RedisAiCallGateExternal> logger)
        {
            _redis = redis;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public bool IsAvailable => _redis.IsConnected;

        // Giữ cùng lúc chỗ đồng thời, lời gọi / phút và token bằng một lệnh Lua; Redis không trả lời thì ném 923 (lỗi tạm thời, khung tác vụ thử lại)
        public async Task<AiCallGateResultDto> TryAcquireAsync(AiCallGateRequestDto request)
        {
            var database = GetDatabase();
            var now = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
            var leaseMilliseconds = request.LeaseSeconds * 1000L;
            var rateMilliseconds = AiOcrConst.RATE_WINDOW_SECONDS * 1000L;
            var member = String.Format(AiOcrConst.GATE_MEMBER_FORMAT, request.Owner, request.ProviderId, Guid.NewGuid().ToString("N")[..8]);
            RedisResult result;
            try
            {
                result = await database.ScriptEvaluateAsync(AiOcrConst.GATE_ACQUIRE_SCRIPT,
                    [
                        String.Format(AiOcrConst.GATE_SLOT_KEY_FORMAT, request.ProviderId),
                        String.Format(AiOcrConst.GATE_RATE_KEY_FORMAT, request.ProviderId),
                        String.Format(AiOcrConst.GATE_BUDGET_KEY_FORMAT, request.ProjectId),
                        String.Format(AiOcrConst.GATE_QUEUE_KEY_FORMAT, request.ProviderId),
                        String.Format(AiOcrConst.GATE_QUEUE_SEEN_KEY_FORMAT, request.ProviderId),
                    ],
                    [
                        now, member, request.SlotCount, request.SlotCapacity, now + leaseMilliseconds,
                        request.CallCount, request.CallsPerMinute ?? 0, now + rateMilliseconds,
                        request.BudgetTokens, request.BudgetCapacity ?? -1, Math.Max(leaseMilliseconds, rateMilliseconds),
                        request.Owner, AiOcrConst.GATE_QUEUE_STALE_MILLISECONDS,
                    ]);
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                throw Unavailable(ex);
            }

            var values = (RedisResult[])result!;
            var code = (int)values[0];
            if (code != 0)
            {
                return new AiCallGateResultDto
                {
                    Status = code switch
                    {
                        1 => AiOcrConst.GATE_WAIT_SLOT,
                        2 => AiOcrConst.GATE_WAIT_RATE,
                        _ => AiOcrConst.GATE_WAIT_BUDGET,
                    },
                    WaitMilliseconds = (int)Math.Max(0, (long)values[1]),
                };
            }
            return new AiCallGateResultDto
            {
                Status = AiOcrConst.GATE_GRANTED,
                Lease = new AiCallLeaseDto
                {
                    Member = member,
                    ProviderId = request.ProviderId,
                    ProjectId = request.ProjectId,
                    SlotCount = request.SlotCount,
                    CallCount = request.CallCount,
                    HasRate = request.CallsPerMinute.HasValue,
                    BudgetTokens = request.BudgetTokens,
                    HasBudget = request.BudgetCapacity.HasValue,
                },
            };
        }

        // Nhả chỗ đồng thời và chốt số lời gọi thật; lỗi chỉ ghi log vì chỗ tự hết hạn
        public async Task ReleaseCallsAsync(AiCallLeaseDto lease, int actualCalls)
        {
            var now = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
            var rateMilliseconds = AiOcrConst.RATE_WINDOW_SECONDS * 1000L;
            try
            {
                await GetDatabase().ScriptEvaluateAsync(AiOcrConst.GATE_RELEASE_CALLS_SCRIPT,
                    [
                        String.Format(AiOcrConst.GATE_SLOT_KEY_FORMAT, lease.ProviderId),
                        String.Format(AiOcrConst.GATE_RATE_KEY_FORMAT, lease.ProviderId),
                    ],
                    [
                        lease.Member + AiOcrConst.GATE_WEIGHT_SEPARATOR + lease.SlotCount,
                        lease.HasRate ? lease.Member + AiOcrConst.GATE_WEIGHT_SEPARATOR + lease.CallCount : String.Empty,
                        lease.HasRate && actualCalls > 0 ? lease.Member + AiOcrConst.GATE_SETTLED_SUFFIX + AiOcrConst.GATE_WEIGHT_SEPARATOR + actualCalls : String.Empty,
                        now + rateMilliseconds,
                        rateMilliseconds,
                    ]);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(ReleaseCallsAsync)}, member={lease.Member}");
            }
        }

        // Nhả token giữ chỗ sau khi sổ token đã lưu (trước đó token được tính cả ở SQL lẫn Redis, chỉ thừa chứ không thiếu); lỗi chỉ ghi log
        public async Task ReleaseBudgetAsync(AiCallLeaseDto lease)
        {
            if (!lease.HasBudget)
            {
                return;
            }
            try
            {
                await GetDatabase().SortedSetRemoveAsync(String.Format(AiOcrConst.GATE_BUDGET_KEY_FORMAT, lease.ProjectId),
                    lease.Member + AiOcrConst.GATE_WEIGHT_SEPARATOR + lease.BudgetTokens);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(ReleaseBudgetAsync)}, member={lease.Member}");
            }
        }

        private IDatabase GetDatabase()
        {
            // Multiplexer đang nối lại ở nền: coi như Redis chưa trả lời kịp (TimeoutException là lỗi tạm thời của khung tác vụ)
            return _redis.TryGetDatabase() ?? throw Unavailable(new TimeoutException(AiOcrConst.GATE_UNAVAILABLE_MESSAGE));
        }

        private UserFriendlyException Unavailable(Exception ex)
        {
            _redis.LogUnavailable(ex, nameof(RedisAiCallGateExternal));
            // Gắn lỗi Redis làm inner để TransientErrorCodes nhận ra lỗi tạm thời
            return new UserFriendlyException(ErrorCodes.AiErrorOcrCoordinatorUnavailable, ex);
        }
    }
}
