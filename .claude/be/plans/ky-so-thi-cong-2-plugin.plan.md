# Plan thi công ký số, phần 2: plugin Windows

> **Phần 2/4** · trước: [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **sửa lại 02/12, đã duyệt 02/12; bước 1–5 và 7 (PL-01…05, PL-08, khay) đã thi công 02/12 (đợt C), bước 6 (PL-06) đã đóng gói bản phát hành 3.1.0 ngày 04/12, chép vào `sh.be.api/Plugins/` (ksts / kssm giữ bản cũ vì chưa theo giao thức mới), máy khác chép tay; 04/12 đã ký thật qua token, rút token giữa lô chưa thử** (bản 28/11 có vé ký PL-07; Q7 dời vé sang đợt H). Review gốc: [../ky-so/05-plugin.md](../ky-so/05-plugin.md) (W1–W7) và
> [../ky-so/07-ra-soat-truoc-thi-cong.md](../ky-so/07-ra-soat-truoc-thi-cong.md) (R6–R9). Code plugin ở repo riêng `workspace/Ký số Plugin/Window/ks.plugin` (.NET 9 + WinForms khay).

## Input

- Plugin 3.0.0: `mo-phien {thumbprint}` mở handle và bật PIN, `ky {yeuCau[]}` ký mọi chuỗi base64, `dong-phien`; một phiên cho cả máy, tự đóng sau 15 phút rảnh hoặc khi rút token.
- Bản phát hành là **một file exe, không kèm `appsettings.json`**: mọi giá trị bảo mật phải nằm trong mã hoặc bộ cài. `PluginConstants.OriginMacDinh` chưa có origin FE của sh.
- sh.be: `GET {id}/requests` trả `List<SignatureRequestDto>`, `POST {id}/signatures` nhận `[{requestId, signatureBase64, error, isSessionLost}]`. API này **giữ nguyên** ở phần này.

## Steps

1. **PL-01 lọc Host** (0,5 giờ, W1). Đặt `HostFilteringOptions.AllowedHosts = ["localhost", "127.0.0.1"]` **trong mã** (không dựa `appsettings.json`) và `app.UseHostFiltering()`.
   Thử `curl -H "Host: evil.test" http://127.0.0.1:17739/api/plugin/trang-thai` → 400.
2. **PL-05 chỉ nhận khoá RSA trên token** (1,5 giờ, R6). `mo-phien` từ chối khi khoá không phải RSA (`ECDSA` P1363 sai định dạng CMS) hoặc
   `KeyProviders.IsHardwareProvider` = sai (khoá phần mềm). Trước đây việc này chỉ ở `kiem-tra-token`, nên FE nào quên gọi là lọt.
3. **PL-02 + PL-03 hộp đồng ý và mã phiên** (6 giờ). `mo-phien {thumbprint, soFile}`: lấy header `Origin`, phải nằm trong `OriginMacDinh`. Hiện hộp WinForms TopMost trên
   luồng khay: "Trang <origin> xin ký <soFile> file bằng chứng thư <CN>", 60 giây không bấm → từ chối. Đồng ý mới mở handle + bật PIN; trả `maPhien` (32 byte ngẫu nhiên,
   base64url). `ky` / `dong-phien` bắt buộc header `X-Phien-Ky` đúng và cùng `Origin` lúc mở; số lượt ký tối đa = `soFile`, hết lượt → từ chối.
4. **PL-04 lọc dữ liệu ký** (2 giờ). Mỗi yêu cầu phải là DER SET OF thuộc tính: `contentType` = data, `messageDigest` 32 byte, `signingCertificateV2` có băm khớp chứng thư
   phiên, không thuộc tính lạ (3 thuộc tính sau KY-01). Sai → lỗi cho **đúng yêu cầu đó**, không đóng phiên.
5. **PL-08 mã lỗi, origin, phiên bản** (3 giờ, R7, R9). `KetQuaKyDto` thêm `Ma`: `PHIEN_DONG`, `TOKEN_RUT`, `HET_LUOT`, `DU_LIEU_SAI`, `TU_CHOI`, `KY_LOI` (`Loi` giữ làm câu cho người đọc).
   FE đổi `PHIEN_DONG` / `TOKEN_RUT` thành `isSessionLost = true` để lô tạm dừng chứ không đốt cả đợt thành file lỗi. Thêm origin FE của sh (production + localhost dev) vào
   `OriginMacDinh`. Preflight có `Access-Control-Request-Private-Network` thì trả `Access-Control-Allow-Private-Network: true`; thử Chrome và Edge hiện hành. Nâng `Version` lên
   **3.1.0** (giao thức `mo-phien` / `ky` đổi) và sửa `Plugin:SupportedVersions` của sh.be thành `["3.1.0"]`.
6. **PL-06 bộ cài** (2 giờ, W4, W6). `dong-goi.ps1`: `Get-AuthenticodeSignature` của bộ cài bit4id / TokenManager phải `Valid` và đúng nhà phát hành, sai thì dừng.
   `bo-cai.nsi`: ẩn trang chọn môi trường, chỉ bật bằng tham số `/ENV=`. Build exe mới chép vào `sh.be.api/Plugins/` (đã gitignore).
   Lưu ý: `dong-goi.ps1` chép đè bộ cài vào cả `ksts.be` / `kssm.be`. Hai backend đó chưa theo giao thức 3.1.0 (mã phiên, số lượt ký), và exe không nằm trong git nên đè rồi không lấy lại được. Khi chỉ phát cho sh, chạy bản sao script có `$targets` chỉ gồm sh.be.
7. **Khay và tài liệu** (1 giờ). Khay hiện "Đã ký x / soFile cho <origin>". `Window/docs/bao-mat-agent-ky-so.md` thêm DNS rebinding, hộp đồng ý, mã phiên; cập nhật
   [../ky-so/05-plugin.md](../ky-so/05-plugin.md) bỏ câu "plugin từ chối khoá phần mềm" thành mô tả đúng sau bước 2.
8. Build `ks.plugin.sln` sạch; thử tay 6 ca ở Expected output; `dotnet build` sh.be sạch (chỉ đổi `Plugin:SupportedVersions`).

## Expected output

- Gọi `ky` không có mã phiên, mã phiên sai, vượt `soFile`, origin khác, dữ liệu không đúng SET OF: đều bị từ chối, token không ký.
- Trang khác origin hoặc người dùng bấm Từ chối: không có hộp PIN. Khoá ECDSA hoặc khoá phần mềm: `mo-phien` từ chối ngay.
- Rút token giữa lô: plugin trả `TOKEN_RUT`, lô tạm dừng, ký tiếp được sau khi mở phiên mới. Lô 200 file chạy hết với 1 lần đồng ý + 1 lần PIN.

## Điểm cần chú ý

- `Origin` do bên gọi tự đặt (curl, mã độc đặt tuỳ ý): nó chỉ chọn hộp đồng ý và CORS, **không** là hàng rào. Hàng rào thật là Host filter, hộp đồng ý, mã phiên và lọc SET OF.
- Còn lại sau phần này: mã độc cùng quyền người dùng gọi thẳng `ky` khi phiên đang mở vẫn ký được những SET OF hợp lệ có chứng thư đúng. Vé ký (đợt H) mới chặn được; ghi vào rủi ro tồn dư.
- `maPhien` chỉ sống trong bộ nhớ tab FE. F5 giữa lô thì mất mã nhưng plugin vẫn giữ phiên tới khi rảnh 15 phút; mở phiên mới đóng phiên cũ (một phiên một máy, SV-01 chặn ở máy chủ).
- `fetch` đóng tab (`keepalive`) có header riêng thì kích hoạt preflight; Chrome có thể bỏ. Không dựa vào `dong-phien` lúc đóng tab: phiên tự đóng sau 15 phút rảnh là lưới an toàn.
- Lệch phiên bản: FE bản cũ gọi plugin 3.1.0 sẽ bị từ chối vì thiếu `maPhien`; `GET plugin/version` báo lỗi thời để người dùng cài lại.

## Đợt H (tuỳ chọn, Q7): vé ký PL-07

Chỉ làm sau khi ký được thật và demo xong. Máy chủ ký một vé ECDSA P-256 (Q1) gồm `aud` (origin), `sid` (SHA-256 `maPhien`), `thumb`, `exp`, `nonce` và danh sách SHA-256 của từng `DataBase64`; plugin chỉ ký dữ liệu có băm trong vé,
mỗi băm một lần. Điều kiện bắt buộc trước khi làm: (1) khoá công khai ghim theo origin nằm **trong mã hoặc bộ cài** (không phải `appsettings.json`), nhiều `kid` để đổi khoá; (2) khoá riêng
của máy chủ ngoài repo, thiếu khoá → mã `639`; (3) API `requests` / `signatures` đổi sang `{ ticket, requests }`, `POST session` thêm `pluginSessionHash`, origin lấy từ **header** `Origin` đối chiếu danh sách, không tin thân request.
Ước ~22 giờ (plugin 8, máy chủ 6, FE 4, thử 4). Không chặn được máy chủ sh bị chiếm.

> **Tiếp:** [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md) — bộ kiểm 5 điều kiện và hồ sơ bằng chứng.
