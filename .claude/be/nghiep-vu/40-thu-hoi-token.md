# Thu hồi token (Auth)

> Đăng xuất, xoá người dùng, đổi mật khẩu, đổi vai trò làm access token đang còn hạn bị từ chối ngay (401) trên mọi instance API.
> Redis là nơi lưu bền, mỗi instance giữ bản sao trong RAM. Đối chiếu code và kiểm thật ngày 2026-12-05.

## Vì sao cần

Access token là JWT tự chứa, sống 1 giờ: chữ ký và hạn đúng thì máy chủ không có lý do từ chối. Trước đây đăng xuất chỉ xoá cookie, xoá
người dùng chỉ chặn refresh, nên token đã cấp vẫn dùng được tới khi hết hạn. Refresh token do OpenIddict giữ trong DB, thu hồi bằng
`IOpenIddictTokenManager`; phần này chỉ lo access token.

## Hai loại khoá

Hằng ở `TokenRevocationConst` (`sh.be.shared/Constants/Auth/`), tiền tố `sh:` lấy từ `RedisConst.KEY_PREFIX`.

| Khoá Redis | Thu hồi gì | Giá trị | TTL |
|---|---|---|---|
| `sh:auth:revoked-token:{jti}` (`TOKEN_KEY_PREFIX`) | Một access token (đăng xuất) | Giây Unix token hết hạn (`exp`) | `exp` trừ bây giờ, tự mất đúng lúc token hết hạn |
| `sh:auth:revoked-user:{userId}` (`USER_KEY_PREFIX`) | Mọi token của một người dùng | Mốc giây Unix lúc thu hồi | 3600 + 300 giây (`ACCESS_TOKEN_LIFETIME_SECONDS` + `USER_CUTOFF_TTL_MARGIN_SECONDS`) |

Kênh pub/sub `sh:auth:revocation` (`CHANNEL`) báo tin dạng `loại|định danh|giá trị` (`token|{jti}|{exp}` hoặc `user|{userId}|{mốc}`).

## Luật `iat`

Token bị coi là thu hồi khi `jti` nằm trong danh sách token, **hoặc** `sub` có mốc người dùng và `iat` của token **nhỏ hơn hoặc bằng** mốc.
Bằng nhau vẫn thu hồi: `iat` và mốc đều tính theo giây, token cấp cùng giây với lúc thu hồi không được lọt. Hệ quả: token cấp **sau**
mốc (đăng nhập lại) dùng bình thường. Khoá người dùng chỉ cần sống bằng đời access token vì token cũ hơn đã tự hết hạn. Mốc đến
muộn của lần thu hồi cũ không kéo lùi mốc mới (giữ giá trị lớn hơn).

## Bản sao RAM và đồng bộ

`RedisTokenRevocationExternal` (singleton, cũng là `BackgroundService`) cài `ITokenRevocationExternal`:

| Hàm | Việc |
|---|---|
| `IsRevoked(tokenId, userId, issuedAt)` | Chỉ đọc RAM, không I/O: gọi ở `JwtBearerEvents.OnTokenValidated` trong `Program.cs`, thu hồi thì `context.Fail("Token đã bị thu hồi")` → 401 |
| `RevokeTokenAsync(tokenId, expiresAt)` | Ghi RAM, ghi khoá, publish. Token đã hết hạn thì bỏ qua |
| `RevokeUserTokensAsync(userId)` | Ghi mốc = bây giờ vào RAM, ghi khoá, publish |

Nạp lại từ Redis bằng `SCAN` (không dùng `KEYS`, trang 500) lúc khởi động và mỗi 5 phút (`SYNC_INTERVAL_MINUTES`); cùng lượt dọn mục RAM
đã hết hạn. Pub/sub (đăng ký một lần, multiplexer tự đăng ký lại sau khi nối lại) giúp instance khác nhận tin trong vài chục mili giây;
lượt 5 phút bù tin bị lỡ lúc mất kết nối.

## Redis sập

Thu hồi ghi **RAM trước, Redis sau**; Redis lỗi thì chỉ ghi log (`LogUnavailable`, tối đa 1 dòng / phút) và request vẫn xử lý bình thường. Hệ quả:

- Mọi màn và đăng nhập vẫn chạy khi Redis tắt; không thêm độ trễ đáng kể.
- Thu hồi mới lúc Redis tắt **chỉ có hiệu lực ở instance đã nhận**, không bao giờ được đẩy lại sau khi Redis bật.
- Thu hồi đã ghi trước lúc tắt vẫn còn ở RAM mọi instance đang chạy.
- Instance khởi động lúc Redis tắt không nạp được; bật Redis thì nạp ở lượt đồng bộ kế (tối đa 5 phút kể từ lúc instance khởi động, không phải
  kể từ lúc Redis bật).

Lưu ý: Thu hồi làm lúc Redis tắt không lan sang instance khác (hiện tượng: token đã đăng xuất ở instance A vẫn dùng được ở B tới khi hết
hạn). Nguyên nhân: tin pub/sub và khoá chỉ ghi khi Redis nhận được, không có hàng đợi ghi lại. Cách tránh: coi Redis là bắt buộc ở môi
trường nhiều instance và giám sát health check `redis` (Degraded khi mất kết nối). Đừng "sửa" bằng cách chặn request khi Redis sập: đã chọn cho
qua để API không chết theo Redis.

## Điểm phát sự kiện

| Nơi | Gọi | Ghi chú |
|---|---|---|
| `POST /connect/logout` (`AuthorizationController.Logout`) | `RevokeTokenAsync` cho access token hợp lệ trong header / cookie | Thu hồi thêm mọi token của `authorization` phiên đó (`RevokeByAuthorizationIdAsync` + `TryRevokeAsync`), nên refresh sau đó trả `400`; phiên khác của cùng người vẫn dùng |
| `UserService.Delete` | `RevokeUserTokensAsync` sau commit | Security stamp cũng đổi nên refresh bị chặn |
| `UserService.ChangePassword` | `RevokeUserTokensAsync` sau khi đổi | Kể cả phiên đang đổi; stamp đổi nên refresh cũ bị chặn |
| `UserService.UpdateRoleUser` | `RevokeUserTokensAsync` sau commit | Stamp không đổi: refresh vẫn được và lấy token mang vai trò mới (đúng ý) |

Đăng xuất luôn xoá cookie và trả `200`, kể cả không có cookie, token rác, hay gọi lần hai. Chỉ còn cookie refresh (access đã hết hạn): giải mã
refresh bằng khoá của `OpenIddictServerOptions`, tra token trong DB để lấy `authorization`, rồi thu hồi như trên. Lỗi lúc thu hồi chỉ ghi log.
Hub SignalR nhận token qua query `access_token` nên cũng đi qua `OnTokenValidated`.

Lưu ý: Kết nối WebSocket SignalR **đang mở** không bị cắt khi token bị thu hồi (hiện tượng: người đã đăng xuất còn nhận sự kiện tới khi hub
nối lại). Nguyên nhân: token chỉ được kiểm lúc `negotiate` / kết nối. Chưa kiểm thật trường hợp này; muốn cắt phải thêm bước ngắt kết nối
theo người dùng, việc riêng.

## Biên bản kiểm 2026-12-05

DB riêng `ZZTEST115`, hai API cổng 5265 và 5266 cùng DB và cùng Redis (Docker `sh-redis`, AOF bật); người dùng thử đuôi `@example.com`.

| Ca | Kết quả |
|---|---|
| K1 đăng xuất: token cũ, phiên khác | Token cũ `401`; phiên khác `200` |
| K2 refresh cũ sau đăng xuất | `400` |
| K3 xoá / đổi mật khẩu / đổi vai trò, token cấp trước và sau | Trước: `401`; sau (đăng nhập lại): `200`; xoá thì đăng nhập lại `400`. Refresh cũ: `400` (xoá, mật khẩu), `200` và vai trò mới (vai trò) |
| K4 đăng nhập lại sau đăng xuất | `200` |
| K5 Redis sập | Xem mục dưới |
| K6 đăng xuất không cookie, token rác, lần hai, chỉ có cookie refresh | Đều `200`; refresh sau đó `400` |
| K7 hub `negotiate` | Không token `401`; token hợp lệ `200`; token đã thu hồi `401` ở cả hai instance |
| 116.1 hai instance | Token cấp ở A dùng được ở B. Đăng xuất / xoá người dùng ở A: B từ chối ngay ở request đầu sau khi A trả lời (lượt đo: `183`, `142`, `135` ms tính từ lúc gọi đăng xuất, gồm cả thời gian đăng xuất của A; xoá người dùng 108 ms). Dưới 1 giây |
| 116.2 Redis tắt | Đăng nhập và `/me` vẫn `200`. Đăng xuất ở A: A `401`, B còn `200`; đăng xuất ở B: ngược lại; thu hồi trước lúc tắt vẫn `401` ở cả hai. Log 1 cảnh báo, 2 dòng "đã kết nối lại" |
| 116.2 Redis bật lại | Sau 6 giây, thu hồi mới ở A tới B ngay (pub/sub nối lại). Thu hồi làm lúc tắt không bao giờ tới B (còn `200` sau 5 phút). Instance D khởi động lúc Redis tắt: nhận `200` với token đã thu hồi, từ chối sau **287 giây** kể từ lúc Redis bật (lượt đồng bộ 5 phút của chính D) |
| 116.3 khởi động lại | Instance khởi động lại: token thu hồi trước đó vẫn `401` ngay request đầu. `docker restart sh-redis`: 9 khoá trước và sau, cùng tên; pub/sub sau đó vẫn truyền (`123`, `202`, `126` ms) |
| 116.4 độ trễ | Trung vị 20 lượt `GET /api/v1/auth/user/me` có token, lấy trung vị của 15 vòng, hai bản dựng cùng cách từ git worktree: trước `5,12` ms, sau `5,66` ms, thêm khoảng `0,5` ms. Redis tắt: A `8,0`, B `9,1` ms (5 vòng), cùng mức nhiễu với lúc Redis bật (`7,0`–`7,4`) |
| 116.5 khoá hết hạn | Khoá `revoked-token` có TTL `3599` giây khi `exp − now` = `3599`, giá trị = `exp`; đặt `EXPIRE 3` thì sau 4 giây `EXISTS` = 0. Chưa chờ đủ 1 giờ cho token hết hạn thật (không có cách rút ngắn đời token mà không sửa cấu hình) |

Lưu ý: Đo độ trễ phải so hai bản dựng cùng nơi, cùng cách chạy. Bản chạy từ cây làm việc chính chậm hơn khoảng 2–3 ms so với bản dựng
từ worktree **kể cả ở request không token** (không đi qua `OnTokenValidated`), nên chênh đó không do thu hồi token; chưa rõ nguyên nhân.
Đừng so bản chạy cây chính với worktree rồi kết luận thu hồi token chậm 2 ms.

> **Tiếp:** [41-chi-phi.md](41-chi-phi.md) — màn Chi phí của Admin: tổng, theo dự án, theo người.
