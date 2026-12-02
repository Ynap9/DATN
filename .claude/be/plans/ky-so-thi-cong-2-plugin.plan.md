# Plan thi công ký số, phần 2: plugin Windows và vé ký

> **Phần 2/4** · trước: [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **đã duyệt 28/11**, chưa code. Review gốc: [../ky-so/05-plugin.md](../ky-so/05-plugin.md) (W1–W7).
> Code plugin ở repo riêng `workspace/Ký số Plugin/Window/ks.plugin` (.NET 9 + WinForms khay), sửa ở repo đó.

## Input

- Plugin: `mo-phien {thumbprint}` mở handle + bật PIN, `ky {yeuCau[]}` ký mọi chuỗi base64, `dong-phien`; CORS theo
  `OriginMacDinh` + `Cors:AllowedOrigins`; không kiểm Host; phiên tự đóng sau 15 phút rảnh hoặc khi rút token.
- sh.be: `GET {id}/requests` trả `List<SignatureRequestDto>` (RequestId, DataBase64 = signedAttributes), `POST {id}/signatures`.

## Vé ký là gì

Mỗi lần máy chủ đưa một đợt yêu cầu ký (tối đa 8), nó kèm một **vé** do chính máy chủ ký bằng khoá riêng. Plugin chỉ
ký những dữ liệu có băm nằm trong vé. Trang web độc, tiện ích trình duyệt hay mã độc trên máy không có khoá riêng
của máy chủ nên không tự làm vé được, dù gọi thẳng vào `127.0.0.1:17739`.

```jsonc
// payload (JSON, base64url), chữ ký ECDSA P-256 / SHA-256 trên đúng chuỗi payload đó
{ "v": 1, "kid": "sh-2026-11", "aud": "https://<origin FE>", "sid": "<SHA-256 mã phiên plugin>",
  "bid": 123, "thumb": "<thumbprint chứng thư phiên>", "iat": 1764300000, "exp": 1764300600,
  "nonce": "<16 byte ngẫu nhiên>", "h": ["<SHA-256 hex của từng DataBase64 đã giải mã>", "..."] }
```

## Steps — plugin

1. **PL-01** (0,5 giờ). `AllowedHosts = localhost;127.0.0.1` (HostFiltering). Thử `curl -H "Host: evil.test"` → 400.
2. **PL-05** (0,5 giờ). `mo-phien`: khoá không phải RSA → từ chối "Chứng thư không phải RSA".
3. **PL-02 + PL-03** (6 giờ). `mo-phien {thumbprint, soFile}`: đọc header `Origin`, phải nằm trong danh sách tin cậy.
   Hiện hộp đồng ý WinForms TopMost trên luồng khay: "Trang <origin> xin ký <soFile> file bằng chứng thư <CN>",
   60 giây không bấm → từ chối. Đồng ý mới mở handle + bật PIN. Trả `maPhien` (32 byte ngẫu nhiên, base64url).
   `ky` / `dong-phien` bắt buộc `maPhien` đúng và cùng `Origin` lúc mở. Lượt ký tối đa = `soFile`.
4. **PL-04** (2 giờ). Mỗi yêu cầu phải là DER SET OF thuộc tính: có `contentType` = data, `messageDigest` 32 byte,
   `signingCertificateV2` có băm khớp chứng thư phiên; không có thuộc tính lạ. Sai → `loi` cho đúng yêu cầu đó.
5. **PL-07 phía plugin** (8 giờ). `ky {maPhien, ve: {payload, sig}, yeuCau[]}`. Kiểm theo thứ tự, sai một điểm là từ
   chối cả đợt: `kid` có trong khoá ghim của `Origin`; chữ ký vé đúng; `aud` = `Origin`; `sid` = SHA-256(`maPhien`);
   `thumb` = chứng thư phiên; `iat - 5 phút ≤ giờ máy ≤ exp + 5 phút`; `nonce` chưa dùng trong phiên; mỗi yêu cầu có
   băm trong `h` và mỗi băm chỉ ký một lần. Khoá ghim nằm trong `appsettings.json` của plugin:
   `KySo:NguonTinCay: [{ "origin": "...", "khoa": [{ "kid": "...", "spki": "<base64>" }] }]`, nhiều `kid` để đổi khoá.
6. **PL-06** (2 giờ). `dong-goi.ps1`: `Get-AuthenticodeSignature` bộ cài bit4id / TokenManager phải `Valid` và đúng nhà
   phát hành, sai thì dừng. `bo-cai.nsi`: ẩn trang Environment, chỉ bật bằng tham số `/ENV=`.
7. Khay hiển thị "Đã ký x / soFile cho <origin>"; tài liệu `Window/docs/bao-mat-agent-ky-so.md` thêm DNS rebinding + vé.

## Steps — sh.be

8. **PL-07 phía máy chủ** (6 giờ). `ISigningTicketExternal.Issue(batchId, sid, thumbprint, origin, dataList)` trong
   `infrastructure.external/DigitalSignature`. Khoá riêng PEM đọc từ đường dẫn cấu hình `DigitalSignature:Ticket:KeyPath`
   (ngoài repo, `.gitignore`), `kid` cấu hình; thiếu khoá → mở phiên báo `639`. Script `tools/tao-khoa-ve.ps1` sinh cặp
   khoá và in `spki` để dán vào plugin.
9. Đổi API (FE chưa có màn nên chưa gãy ai): `POST {id}/session` thêm `pluginSessionHash` (SHA-256 `maPhien`, máy chủ
   không giữ mã gốc) + `origin`; `GET {id}/requests` và `POST {id}/signatures` trả `{ ticket, requests }` thay vì mảng.
10. Build sạch cả hai solution; thử 5 ca ở Expected output.

## Expected output

- Gọi `ky` không vé, vé hết hạn, vé dùng lại, vé của origin khác, dữ liệu ngoài vé: đều bị từ chối, token không ký.
- Trang khác origin gọi `mo-phien`: không có hộp PIN; cùng origin mà người dùng bấm Từ chối: không có hộp PIN.
- Lô 200 file chạy hết với 1 lần đồng ý + 1 lần PIN; thời gian kiểm vé < 5 ms / đợt (đo ở KS-07).

## Điểm cần chú ý

- Vé **không** chặn được máy chủ sh bị chiếm (máy chủ vẫn là bên dựng PDF): ghi vào rủi ro tồn dư của tài liệu 05.
- Mã độc cùng quyền người dùng vẫn có thể thay file plugin (W5, đã chấp nhận) hoặc sửa `appsettings.json` để ghim khoá
  giả. Khi ký mã bộ cài (sau đồ án) thì chuyển danh sách khoá ghim vào trong exe.
- Lệch đồng hồ máy người ký: dung sai 5 phút; `nonce` một lần mới là thứ chặn dùng lại vé.
- `Origin` có thể bị mã độc giả, nên vé (không phải `Origin`) là lớp bảo vệ thật; `Origin` chỉ để chọn khoá ghim và hiện hộp đồng ý.

> **Tiếp:** [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md): bộ kiểm và hồ sơ bằng chứng.
