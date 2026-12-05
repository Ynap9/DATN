using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using sh.be.applications.Base.Interfaces.External.Cache;
using sh.be.infrastructure.external.Cache.Base;
using sh.be.shared.Constants.Auth;
using StackExchange.Redis;

namespace sh.be.infrastructure.external.Cache.Implements
{
    // Redis là nguồn bền của danh sách thu hồi, mỗi instance giữ bản sao trong RAM để kiểm mỗi request không phải gọi mạng
    public sealed class RedisTokenRevocationExternal : BackgroundService, ITokenRevocationExternal
    {
        private readonly RedisConnection _redis;
        private readonly TimeProvider _timeProvider;
        // Định danh token → giây Unix token hết hạn
        private readonly ConcurrentDictionary<string, long> _revokedTokens = new();
        // Mã người dùng → mốc giây Unix: token cấp tại hoặc trước mốc này hết hiệu lực
        private readonly ConcurrentDictionary<string, long> _userCutoffs = new();
        private bool _subscribed;

        public RedisTokenRevocationExternal(RedisConnection redis, TimeProvider timeProvider)
        {
            _redis = redis;
            _timeProvider = timeProvider;
        }

        // Chỉ đọc RAM, không I/O; cùng giây với mốc vẫn tính là thu hồi
        public bool IsRevoked(string? tokenId, string? userId, DateTimeOffset issuedAt)
        {
            if (!String.IsNullOrEmpty(tokenId) && _revokedTokens.ContainsKey(tokenId))
            {
                return true;
            }
            return !String.IsNullOrEmpty(userId)
                && _userCutoffs.TryGetValue(userId, out var cutoff)
                && issuedAt.ToUnixTimeSeconds() <= cutoff;
        }

        // Thu hồi một token tới đúng lúc nó hết hạn; token đã hết hạn thì không cần ghi
        public async Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt)
        {
            var expiresAtSeconds = expiresAt.ToUnixTimeSeconds();
            var ttlSeconds = expiresAtSeconds - NowSeconds();
            if (ttlSeconds <= 0)
            {
                return;
            }
            _revokedTokens[tokenId] = expiresAtSeconds;
            await WriteAsync(TokenRevocationConst.TOKEN_KEY_PREFIX + tokenId, expiresAtSeconds, ttlSeconds, TokenRevocationConst.MESSAGE_TYPE_TOKEN, tokenId);
        }

        // Thu hồi mọi token của người dùng cấp tới thời điểm này; khoá chỉ cần sống bằng đời access token vì token cũ hơn đã tự hết hạn
        public async Task RevokeUserTokensAsync(string userId)
        {
            var cutoff = NowSeconds();
            ApplyUserCutoff(userId, cutoff);
            await WriteAsync(TokenRevocationConst.USER_KEY_PREFIX + userId, cutoff,
                TokenRevocationConst.ACCESS_TOKEN_LIFETIME_SECONDS + TokenRevocationConst.USER_CUTOFF_TTL_MARGIN_SECONDS, TokenRevocationConst.MESSAGE_TYPE_USER, userId);
        }

        // Nạp lại toàn bộ từ Redis lúc khởi động rồi định kỳ, để bù tin pub/sub bị lỡ khi mất kết nối và dọn mục đã hết hạn
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Lần nối Redis đầu tiên chặn tới vài giây khi Redis tắt, nhường luồng để không giữ khởi động ứng dụng
            await Task.Yield();
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(TokenRevocationConst.SYNC_INTERVAL_MINUTES), _timeProvider);
            try
            {
                do
                {
                    var now = NowSeconds();
                    foreach (var entry in _revokedTokens.Where(entry => entry.Value <= now))
                    {
                        _revokedTokens.TryRemove(entry);
                    }
                    foreach (var entry in _userCutoffs.Where(entry => entry.Value + TokenRevocationConst.ACCESS_TOKEN_LIFETIME_SECONDS < now))
                    {
                        _userCutoffs.TryRemove(entry);
                    }

                    var multiplexer = _redis.TryGetMultiplexer();
                    if (multiplexer == null)
                    {
                        continue;
                    }
                    try
                    {
                        // Multiplexer tự đăng ký lại kênh sau khi nối lại nên chỉ cần đăng ký một lần
                        if (!_subscribed)
                        {
                            await multiplexer.GetSubscriber().SubscribeAsync(RedisChannel.Literal(TokenRevocationConst.CHANNEL), (_, message) => ApplyMessage(message));
                            _subscribed = true;
                        }
                        // Quét khoá bằng SCAN (không chặn Redis như KEYS) rồi đọc giá trị một lượt
                        var database = multiplexer.GetDatabase();
                        foreach (var server in multiplexer.GetServers().Where(server => server.IsConnected && !server.IsReplica))
                        {
                            var keys = new List<RedisKey>();
                            await foreach (var key in server.KeysAsync(pattern: TokenRevocationConst.KEY_PATTERN, pageSize: TokenRevocationConst.SCAN_PAGE_SIZE))
                            {
                                keys.Add(key);
                            }
                            if (keys.Count == 0)
                            {
                                continue;
                            }
                            var values = await database.StringGetAsync(keys.ToArray());
                            for (var i = 0; i < keys.Count; i++)
                            {
                                if (!values[i].TryParse(out long value))
                                {
                                    continue;
                                }
                                var key = keys[i].ToString();
                                if (key.StartsWith(TokenRevocationConst.TOKEN_KEY_PREFIX) && value > now)
                                {
                                    _revokedTokens[key[TokenRevocationConst.TOKEN_KEY_PREFIX.Length..]] = value;
                                }
                                else if (key.StartsWith(TokenRevocationConst.USER_KEY_PREFIX))
                                {
                                    ApplyUserCutoff(key[TokenRevocationConst.USER_KEY_PREFIX.Length..], value);
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _redis.LogUnavailable(ex, TokenRevocationConst.REDIS_SYNC_FAILED_MESSAGE);
                    }
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        // Ghi RAM trước ở nơi gọi rồi mới thử Redis: Redis lỗi thì thu hồi vẫn có hiệu lực trên instance này, chỉ ghi log
        private async Task WriteAsync(string key, long value, long ttlSeconds, string messageType, string id)
        {
            var database = _redis.TryGetDatabase();
            if (database == null)
            {
                _redis.LogUnavailable(null, TokenRevocationConst.REDIS_WRITE_FAILED_MESSAGE);
                return;
            }
            try
            {
                await database.StringSetAsync(key, value, TimeSpan.FromSeconds(ttlSeconds));
                var separator = TokenRevocationConst.MESSAGE_SEPARATOR;
                await database.PublishAsync(RedisChannel.Literal(TokenRevocationConst.CHANNEL), $"{messageType}{separator}{id}{separator}{value}");
            }
            catch (Exception ex)
            {
                _redis.LogUnavailable(ex, TokenRevocationConst.REDIS_WRITE_FAILED_MESSAGE);
            }
        }

        // Tin dạng "loại|định danh|giá trị"; tin hỏng bỏ qua vì lượt đồng bộ định kỳ sẽ nạp lại từ khoá
        private void ApplyMessage(RedisValue message)
        {
            var parts = message.ToString().Split(TokenRevocationConst.MESSAGE_SEPARATOR);
            if (parts.Length != 3 || !long.TryParse(parts[2], out var value))
            {
                return;
            }
            if (parts[0] == TokenRevocationConst.MESSAGE_TYPE_TOKEN)
            {
                _revokedTokens[parts[1]] = value;
            }
            else if (parts[0] == TokenRevocationConst.MESSAGE_TYPE_USER)
            {
                ApplyUserCutoff(parts[1], value);
            }
        }

        // Giữ mốc muộn nhất: tin đến trễ của lần thu hồi cũ không được kéo lùi mốc
        private void ApplyUserCutoff(string userId, long cutoff)
        {
            _userCutoffs.AddOrUpdate(userId, cutoff, (_, current) => Math.Max(current, cutoff));
        }

        // Giây Unix hiện tại theo giờ UTC, cùng đơn vị với iat / exp của JWT
        private long NowSeconds()
        {
            return _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        }
    }
}
