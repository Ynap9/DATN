using sh.be.shared.Constants.Cache;

namespace sh.be.shared.Constants.Ai
{
    public static class AiOcrConst
    {
        public const string CONFIG_SECTION = "AiOcr";
        public const string HTTP_CLIENT_NAME = "AiOcr";
        public const string INTERNAL_KEY_HEADER = "X-Internal-Key";
        public const string EXTRACT_PATH = "/v1/ocr/extract";
        public const string HEALTH_PATH = "/health";
        public const int DEFAULT_TIMEOUT_SECONDS = 300;
        public const int FILE_URL_MINUTES = 30;
        public const string MAX_TOKENS_PARAM = "max_tokens";
        public const string CORRELATION_PREFIX = "submission-";

        public const string MODE_COMBINED = "combined";
        public const string MODE_PER_FIELD = "perField";
        public const string SCOPE_FIRST = "first";
        public const string SCOPE_LAST = "last";
        public const string SCOPE_ALL = "all";
        public const string OUTPUT_FREE = "free";
        public const string OVERFLOW_CUT = "cut";
        public const string OVERFLOW_SKIP = "skip";

        // Số trường sh.ai đọc song song trong một văn bản (OCR_FIELD_CONCURRENCY của sh.ai); sh.be gửi kèm số nhỏ hơn khi nhà cung cấp cho ít luồng hơn
        public const int FIELD_CONCURRENCY_DEFAULT = 3;
        // Ước tính token một lời gọi model khi dự án chưa có lượt đọc thành công nào (đo trên Vintern: khoảng 1.000 token vào mỗi ảnh)
        public const int ESTIMATED_TOKENS_PER_CALL = 1000;

        // Văn bản đã sửa khi OCR cả dự án: ghi đè tất cả hoặc bỏ qua
        public const string EDITED_MODE_OVERWRITE = "OVERWRITE";
        public const string EDITED_MODE_SKIP = "SKIP";
        public static readonly IReadOnlyList<string> EDITED_MODES = [EDITED_MODE_OVERWRITE, EDITED_MODE_SKIP];
        public const string EXCLUSIVE_KEY_FORMAT = "AI_OCR_PROJECT:{0}";
        public const string BATCH_CORRELATION_FORMAT = "task-{0}/submission-{1}";

        // Điều phối bằng Redis: giữ chỗ quá thời gian chờ sh.ai cộng biên này thì tự nhả (worker chết không giữ chỗ mãi)
        public const int LEASE_MARGIN_SECONDS = 60;
        public const int RATE_WINDOW_SECONDS = 60;
        public const string GATE_SLOT_KEY_FORMAT = RedisConst.KEY_PREFIX + "ai:ocr:slots:{0}";
        public const string GATE_RATE_KEY_FORMAT = RedisConst.KEY_PREFIX + "ai:ocr:rate:{0}";
        public const string GATE_BUDGET_KEY_FORMAT = RedisConst.KEY_PREFIX + "ai:ocr:budget:{0}";
        public const string GATE_QUEUE_KEY_FORMAT = RedisConst.KEY_PREFIX + "ai:ocr:queue:{0}";
        public const string GATE_QUEUE_SEEN_KEY_FORMAT = RedisConst.KEY_PREFIX + "ai:ocr:queue-seen:{0}";
        public const string GATE_MEMBER_FORMAT = "{0}:{1}:{2}";
        public const string GATE_GRANTED = "GRANTED";
        public const string GATE_WAIT_SLOT = "WAIT_SLOT";
        public const string GATE_WAIT_RATE = "WAIT_RATE";
        public const string GATE_WAIT_BUDGET = "WAIT_BUDGET";
        public const string GATE_UNAVAILABLE_MESSAGE = "Redis chưa cấu hình hoặc đang mất kết nối";
        public const string GATE_WEIGHT_SEPARATOR = "|";
        public const string GATE_SETTLED_SUFFIX = "#settled";

        // Giữ cùng lúc 3 thứ hoặc không giữ gì (nguyên tử trong Redis): chỗ đồng thời và lời gọi / phút của nhà cung cấp, token của dự án.
        // Mỗi tập là sorted set, member "<chủ>|<trọng số>", score = mốc hết hạn (ms) nên chỗ của worker chết tự rơi khi quá hạn.
        // Tập đang trống thì luôn cho giữ để văn bản có trọng số lớn hơn sức chứa không chờ mãi.
        // Chỗ đồng thời chia theo hàng chờ: ai chờ trước được trước, để tác vụ vừa nhả chỗ không giành lại ngay và bỏ đói dự án khác cùng nhà cung cấp.
        // Người chờ không hỏi lại quá hạn (job chết) bị gỡ khỏi hàng; chờ vì lời gọi / phút hoặc token thì ra khỏi hàng để không chặn người khác.
        // KEYS: slots, rate, budget, hàng chờ (score = lúc bắt đầu chờ), lần hỏi cuối của người chờ.
        // ARGV: now, member, số chỗ, sức chứa chỗ, hạn giữ, số lời gọi, giới hạn / phút (0 = không), hạn lời gọi, token, token còn (-1 = không giới hạn), TTL khoá, chủ, hạn bỏ người chờ (ms)
        // Trả {0} giữ được; {1} chờ chỗ; {2, ms} chờ lời gọi / phút; {3} chờ token của văn bản đang đọc
        public const string GATE_ACQUIRE_SCRIPT = @"
local function used(key, now)
  redis.call('ZREMRANGEBYSCORE', key, '-inf', now)
  local total = 0
  for _, member in ipairs(redis.call('ZRANGE', key, 0, -1)) do
    total = total + tonumber(string.match(member, '|(%d+)$'))
  end
  return total
end
local function leaveQueue()
  redis.call('ZREM', KEYS[4], ARGV[12])
  redis.call('ZREM', KEYS[5], ARGV[12])
end
local now = tonumber(ARGV[1])
for _, stale in ipairs(redis.call('ZRANGEBYSCORE', KEYS[5], '-inf', now - tonumber(ARGV[13]))) do
  redis.call('ZREM', KEYS[4], stale)
  redis.call('ZREM', KEYS[5], stale)
end
local slotWeight = tonumber(ARGV[3])
local slotUsed = used(KEYS[1], now)
local head = redis.call('ZRANGE', KEYS[4], 0, 0)[1]
if (head and head ~= ARGV[12]) or (slotUsed > 0 and slotUsed + slotWeight > tonumber(ARGV[4])) then
  redis.call('ZADD', KEYS[4], 'NX', now, ARGV[12])
  redis.call('ZADD', KEYS[5], now, ARGV[12])
  redis.call('PEXPIRE', KEYS[4], ARGV[11])
  redis.call('PEXPIRE', KEYS[5], ARGV[11])
  return {1, 0}
end
leaveQueue()
local rateWeight = tonumber(ARGV[6])
local rateCapacity = tonumber(ARGV[7])
if rateCapacity > 0 then
  local rateUsed = used(KEYS[2], now)
  if rateUsed > 0 and rateUsed + rateWeight > rateCapacity then
    local oldest = redis.call('ZRANGE', KEYS[2], 0, 0, 'WITHSCORES')
    return {2, tonumber(oldest[2]) - now}
  end
end
local budgetWeight = tonumber(ARGV[9])
local budgetCapacity = tonumber(ARGV[10])
if budgetCapacity >= 0 then
  local budgetUsed = used(KEYS[3], now)
  if budgetUsed > 0 and budgetUsed + budgetWeight > budgetCapacity then return {3, 0} end
end
redis.call('ZADD', KEYS[1], ARGV[5], ARGV[2] .. '|' .. slotWeight)
redis.call('PEXPIRE', KEYS[1], ARGV[11])
if rateCapacity > 0 then
  redis.call('ZADD', KEYS[2], ARGV[8], ARGV[2] .. '|' .. rateWeight)
  redis.call('PEXPIRE', KEYS[2], ARGV[11])
end
if budgetCapacity >= 0 then
  redis.call('ZADD', KEYS[3], ARGV[5], ARGV[2] .. '|' .. budgetWeight)
  redis.call('PEXPIRE', KEYS[3], ARGV[11])
end
return {0, 0}";

        // Nhả chỗ đồng thời; lời gọi / phút thay phần ước tính bằng số lời gọi thật (attempts), tính tới hết cửa sổ một phút kể từ lúc trả.
        // KEYS: slots, rate. ARGV: member chỗ, member lời gọi ước tính ('' = không giới hạn), member lời gọi thật ('' = 0 lời gọi), hạn lời gọi thật, TTL khoá
        public const string GATE_RELEASE_CALLS_SCRIPT = @"
redis.call('ZREM', KEYS[1], ARGV[1])
if ARGV[2] ~= '' then
  redis.call('ZREM', KEYS[2], ARGV[2])
  if ARGV[3] ~= '' then
    redis.call('ZADD', KEYS[2], ARGV[4], ARGV[3])
    redis.call('PEXPIRE', KEYS[2], ARGV[5])
  end
end
return 1";
        // Chờ chỗ trống: hỏi lại Redis sau ngần này (ms); tối đa ngần này giây giữa hai lần báo tiến độ khi đang chờ văn bản đang đọc
        public const int GATE_POLL_MIN_MILLISECONDS = 250;
        public const int GATE_QUEUE_STALE_MILLISECONDS = 15000;
        public const int GATE_POLL_MAX_MILLISECONDS = 5000;
        public const int HEARTBEAT_SECONDS = 30;
        // Import đang giữ khoá cặp: thử ghi lại ngần này lần (mỗi lần chờ khoá tối đa 5 giây)
        public const int WRITE_LOCK_ATTEMPTS = 24;

        // Kết quả xử lý một văn bản trong lô
        public const string OUTCOME_WRITTEN = "WRITTEN";
        public const string OUTCOME_UNCHANGED = "UNCHANGED";
        public const string OUTCOME_SKIPPED_EDITED = "SKIPPED_EDITED";
        public const string OUTCOME_SKIPPED = "SKIPPED";
        public const string OUTCOME_FAILED = "FAILED";

        public const string PROGRESS_FORMAT = "Đã xử lý {0}/{1} văn bản · ghi {2} · bỏ qua {3} · lỗi {4}";
        public const string PROGRESS_WAITING_FORMAT = "Đã xử lý {0}/{1} văn bản · đang chờ {2}";
        public const string WAIT_REASON_SLOT = "lượt gọi model trống";
        public const string WAIT_REASON_RATE = "giới hạn số lời gọi mỗi phút";
        public const string WAIT_REASON_BUDGET = "hạn mức token của các văn bản đang đọc";
        public const string BUDGET_STOPPED_FORMAT = "Dự án đã dùng hết hạn mức token AI, đã dừng sau {0}/{1} văn bản. Dữ liệu đã ghi giữ nguyên";
        public const string NOTHING_TO_RUN_NO_TYPE_FORMAT = "Dự án không có loại tài liệu nào đọc OCR được: {0}";
        public const string NOTHING_TO_RUN_NO_SUBMISSION = "Dự án không có văn bản nào cần đọc OCR";
        public const string SKIP_REASON_SEPARATOR = "; ";
        public const string SKIP_REASON_FORMAT = "{0} ({1})";
        public const string SKIP_REASON_NO_CONFIG = "chưa cấu hình AI";
        public const string SKIP_REASON_NO_PROMPT = "chưa có prompt xuất bản";
        public const string SKIP_REASON_NO_FIELD = "không có trường OCR nào trong dự án";
        public const string PROJECT_ACCEPTING_MESSAGE = "Dự án đang nghiệm thu, không chạy OCR ghi vào dữ liệu được";
        public const string PROJECT_DONE_MESSAGE = "Dự án đã hoàn thành, không chạy OCR ghi vào dữ liệu được";
        public const string COORDINATOR_UNAVAILABLE_RUN_MESSAGE = "Bộ điều phối OCR (Redis) không kết nối được, chưa chạy được OCR cả dự án";
        public const string EDITED_MODE_INVALID = "Cách xử lý văn bản đã sửa chỉ nhận OVERWRITE hoặc SKIP";
    }
}
