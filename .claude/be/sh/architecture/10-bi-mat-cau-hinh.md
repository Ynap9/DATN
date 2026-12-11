# Bí mật cấu hình (user-secrets)

Sáu giá trị bí mật của `sh.be.api` chuyển từ `appsettings.json` (đang commit, repo công khai) sang **dotnet user-secrets** trên từng máy.
`sh.be.api.csproj` đã có `UserSecretsId`; `WebApplication.CreateBuilder` tự nạp user-secrets khi `ASPNETCORE_ENVIRONMENT=Development`
(cả hai profile trong `launchSettings.json`), và user-secrets **đè** `appsettings.json`.

| Khoá | Là gì |
|---|---|
| `ConnectionStrings:SO_HOA_DB` | Chuỗi kết nối SQL Server (có mật khẩu `sa`) |
| `AuthServer:SecretKey` | Khoá ký token đăng nhập |
| `Email:Smtp:Password` | Mật khẩu SMTP gửi mail |
| `S3:S3_ACCESS_KEY` | Khoá truy cập MinIO |
| `S3:S3_SECRET_KEY` | Khoá bí mật MinIO |
| `ConnectionStrings:Redis` | Chuỗi kết nối Redis (có mật khẩu), dạng `127.0.0.1:<cổng>,password=<mật khẩu>`; để trống thì chạy không Redis ([05](05-infrastructure-external.md#cache--redis)). Thêm sau 5 khoá đầu: `appsettings.json` mặc định `127.0.0.1:6379` (Redis bản Windows 5.0.14.1 của tporadowski trên GitHub, cài thành service, không mật khẩu, chỉ nghe máy cục bộ); máy chạy Redis Docker có mật khẩu thì đặt user-secrets đè lên |

Lưu ý: `AiOcr:InternalKey` (khoá nội bộ gọi sh.ai) hiện để giá trị local trong `appsettings.json` theo quyết định của người dùng; chưa chuyển user-secrets, nên không nằm trong 6 khoá trên.

## Tiến độ

`appsettings.json` **vẫn giữ giá trị thật** tới khi cả ba máy làm xong bước dưới, để API của ai chưa làm vẫn chạy.

| Máy | Trạng thái |
|---|---|
| Cường | Xong 2026-12-03 (5 khoá) |
| Quân | Chưa |
| Ánh | Chưa |

## Việc cho agent sau khi pull code (Quân / Ánh)

Agent đọc file này thì làm đúng các bước sau, **không in giá trị bí mật** ra terminal hay chat:

1. Đứng ở `sh.be/sh.be.api`. Chạy `dotnet user-secrets list`: đã có đủ 5 khoá ở bảng trên thì bỏ qua tới bước 4.
2. Chép 5 giá trị **đang dùng trên máy mình** vào user-secrets. Máy nào sửa chuỗi kết nối riêng (DB local) thì lấy đúng chuỗi đang chạy được,
   không lấy dòng bị comment. Script chép từ `appsettings.json` hiện tại (bỏ dòng `//`, không in giá trị):

   ```python
   import json, re, subprocess
   KEYS = ["ConnectionStrings:SO_HOA_DB", "AuthServer:SecretKey", "Email:Smtp:Password", "S3:S3_ACCESS_KEY", "S3:S3_SECRET_KEY"]
   text = open("appsettings.json", encoding="utf-8-sig").read()
   text = "\n".join(l for l in text.splitlines() if not l.strip().startswith("//"))
   cfg = json.loads(re.sub(r",(\s*[}\]])", r"\1", text))
   for key in KEYS:
       node = cfg
       for part in key.split(":"):
           node = node[part]
       ok = subprocess.run(["dotnet", "user-secrets", "set", key, node], capture_output=True).returncode == 0
       print(key, "OK" if ok else "LOI")
   ```

3. Kiểm `dotnet user-secrets list` có đủ 5 dòng (chỉ đếm, không dán nội dung).
4. Chạy API (profile Development), gọi thử đăng nhập và một màn đọc DB để chắc user-secrets được nạp.
5. Báo Cường "đã xong user-secrets" để Cường tick bảng Tiến độ.

Bẫy: `appsettings.Development.json` cũng là file commit, **không** chép bí mật vào đó.

## Bước cuối (Cường làm khi bảng Tiến độ đủ)

1. Thay giá trị của 5 khoá trong `appsettings.json` bằng chuỗi rỗng, giữ nguyên tên khoá.
2. Server Docker chạy `Production` nên **không** nạp user-secrets: đặt biến môi trường trước khi deploy bản đã xoá giá trị —
   `ConnectionStrings__SO_HOA_DB`, `AuthServer__SecretKey`, `Email__Smtp__Password`, `S3__S3_ACCESS_KEY`, `S3__S3_SECRET_KEY`, `ConnectionStrings__Redis`
   (dấu `:` thành `__`).
3. Lịch sử git vẫn còn giá trị cũ; khi đưa lên dùng thật thì đổi mật khẩu `sa`, khoá MinIO, SMTP, `SecretKey`
   (người dùng chốt 03/12: đồ án chưa cần đổi).

Lưu ý: khoá mới thêm sau này mà là bí mật thì đặt giá trị rỗng trong `appsettings.json`, ghi tên vào bảng đầu file này và báo team
`dotnet user-secrets set`.
