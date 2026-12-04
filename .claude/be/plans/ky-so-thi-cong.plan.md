# Plan thi công ký số: mục lục và thứ tự

> Trạng thái: **sửa lại 02/12 sau rà soát, đã duyệt 02/12** (bản 28/11 đã duyệt, chưa code). Mô hình đích: [../ky-so/06-de-xuat-mo-hinh.md](../ky-so/06-de-xuat-mo-hinh.md); lỗi và số đo
> mới: [../ky-so/07-ra-soat-truoc-thi-cong.md](../ky-so/07-ra-soat-truoc-thi-cong.md). Plan cũ [ky-so-local.plan.md](ky-so-local.plan.md) (runner 3 chặng, cầu dao TSA) giữ nguyên, plan này nối tiếp.
> Danh sách task gốc: `Downloads\Cường\M3_KySo_KhoLuuTru_DanhSachTask.txt` (KS-01…KS-16).
> Hiện trạng 04/12/2026: các đợt đã thi công và ký thật bằng token; phần còn lại là kiểm chứng sâu (Adobe, veraPDF, rút token giữa lô, PDF lớn, chứng thư thứ hai).

## Bộ plan

| Phần | Nội dung | Mã |
|---|---|---|
| [ky-so-thi-cong-0-nen.plan.md](ky-so-thi-cong-0-nen.plan.md) | Nền vận hành: font trong container, cấu hình CA / TSA, trần cỡ file, test, thử PDF thật | R1–R3, R11 |
| [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md) | Máy chủ: bỏ signing-time, chuỗi CA ghim, OCSP, kiểm chữ ký thô, DSS (B-LT), 2 kiểu mẫu, PDF/A, một phiên một lúc | KY-01…05, 07, 08, SV-01 |
| [ky-so-thi-cong-2-plugin.plan.md](ky-so-thi-cong-2-plugin.plan.md) | Plugin Windows 3.1.0: lọc Host, hộp đồng ý, mã phiên, lọc SET OF, mã lỗi; vé ký ở đợt H | PL-01…06, 08 |
| [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md) | Bộ kiểm 5 điều kiện, hồ sơ bằng chứng (đổi schema), màn Kiểm tra chữ ký số | KT-01, KT-02, NV-02 |
| [ky-so-thi-cong-4-fe-va-thu.plan.md](ky-so-thi-cong-4-fe-va-thu.plan.md) | FE ký số, chạy token thật, ký theo dự án, đánh dấu đã ký | KS-01…16, NV-01, 03, 04 |

## Thứ tự làm và vì sao

| Đợt | Việc | Giờ | Vì sao xếp vậy |
|---|---|---|---|
| 0 | Phần 0 | ~24 (+8 nếu phải tối ưu RAM) | Lỗi vận hành (font, RAM, PDF lạ) làm hỏng ký thật; phải lộ ra trước khi sửa mật mã |
| A | Phần 1 bước 1–4, 8 + Phần 3 bước 1 | ~22 | Đúng chuẩn và chặn sớm, có bộ kiểm để tự đo, không cần token |
| B | Phần 3 bước 2 (schema) + Phần 1 bước 5–7 | ~23 | Migration một lần, trước khi có dữ liệu ký thật. **Đã thi công 02/12** (migration `Add_Signing_Evidence`) |
| C | Phần 2 | ~16 | Đổi giao thức plugin trước khi FE gọi, để FE viết một lần |
| D | Phần 4 bước 1–6 | ~51 | Theo giao thức mới |
| E | Phần 4 bước 7 (KS-07) | ~8 | Cột mốc "ký số demo được": Adobe, pyHanko, veraPDF, container, lô 1.000 file |
| G | Phần 4 bước 8 + Phần 3 bước 3 | ~48 | Lấp BE, ký theo dự án, màn kiểm, tài liệu |
| H | Vé ký PL-07 (tuỳ chọn) | ~22 | Chỉ khi còn thời gian sau demo (Q7) |

Tổng ≈ **192 giờ** (đã cộng NV-05 và các việc từ đối chiếu pháp lý) không kể đợt H (bản 28/11: 163 giờ gồm vé ký). Chênh do thêm đợt 0, OCSP / DSS kỹ hơn, kiểm chữ ký thô, mã lỗi plugin, trần RAM; bớt vé ký.
Kho (KHO-*) không nằm trong plan này. KY-06 (B-LTA) làm ở KHO-18 / KHO-23, dùng lại bộ kiểm của Phần 3.

## Ràng buộc nghiệp vụ plan phải giữ

| Ràng buộc | Nguồn | Chỗ áp dụng |
|---|---|---|
| Ký theo dự án chỉ khi `ACCEPTING` / `DONE`; Admin hoặc Leader của dự án mới tạo lô (`337`) | [22](../nghiep-vu/22-nghiem-thu-du-an.md), danh sách task 26/11 | Phần 4 KS-12 |
| Chữ ký là của **cơ quan có thẩm quyền quản lý tài liệu gốc**: dòng hiển thị tên cơ quan nếu chứng thư có, không thì tên người | TT05 Điều 8.1.c, Q5 | Phần 1 KY-05, Phần 4 NV-04 |
| Chữ đen Times New Roman 10, thường, đứng, góc trên phải trang đầu, không hình dấu, ISO 8601 `+07:00` | TT05 Điều 8.1.c, 8.2.a | Phần 0 bước 1, Phần 1 KY-05 |
| Chỉ chứng thư Ban Cơ yếu hiện tại; thêm CA khác bằng cấu hình (CA thương mại theo NĐ 23/2025, dùng TSA của chính CA) | Q6, [01](../ky-so/01-phap-ly-va-chuan.md) | Phần 0 bước 2 |
| Chứng thư công vụ thuộc cơ quan nhà nước, không cấp cho nhà thầu: người ký là người của cơ quan có thẩm quyền, có xác nhận chủ chứng thư / uỷ quyền | NĐ 68 Điều 2, 10; TT05 Điều 8.1.c | Phần 4 NV-05 |
| Kiểm trước khi ký: hạn, trạng thái **cả CA trung gian**, phạm vi sử dụng (policy); gắn dấu thời gian | NĐ 68 Điều 29, 31, 32 | Phần 1 KY-02 |
| Bằng chứng nhúng đủ ba tầng (người ký, trung gian, gốc) kèm CRL / OCSP và dấu thời gian | QCVN 16:2025 mục 2.1.2 | Phần 1 KY-04 |
| Chỉ file PDF đã ký mới coi là "Đã ký"; đổi file thì mất dấu | R13 | Phần 4 KS-13 |
| Bản ký là file đóng gói SIP: để sau cùng đóng gói theo dự án (chốt 03/12), hiện đóng gói chỉ nhận file tải lên | TT05 Chương IV–VII | Ngoài plan ký số |
| Một người một lô đang ký (plugin chỉ có một phiên) | R8 | Phần 1 SV-01 |

## Quyết định đã có

- Ký ở máy người ký, khoá không rời chip; máy chủ dựng PDF và ghép CMS (không đổi). Hàng đợi ký trong RAM, chạy 1 instance.
- Xuất PAdES-B-LT; đổi schema lưu bằng chứng; có màn Kiểm tra chữ ký số; macOS hoãn (chốt 28/11).

## Đã chốt

| # | Điểm | Chốt |
|---|---|---|
| Q1 | Thuật toán ký vé (đợt H) | **ECDSA P-256 + SHA-256**, không dùng Ed25519 (28/11) |
| Q2 | Thư viện OCSP / DSS / bộ kiểm | **Thêm `BouncyCastle.Cryptography`** chỉ vào `sh.be.infrastructure.external` (28/11) |
| Q3 | Đổi schema | **Duyệt cả bảng** ở [Phần 3](ky-so-thi-cong-3-kiem-tra.plan.md#đổi-schema-kt-02), một migration (28/11) |
| Q4 | Màn Kiểm tra chữ ký số | **Chỉ Admin**: key `Function.DigitalSignature.Verify` (28/11) |
| Q5 | Dòng hiển thị TT05 | Cơ quan nếu có (`OU` đầu, rồi `O`), không thì `CN` (02/12) |
| Q6 | Phạm vi CA | Ban Cơ yếu, mở rộng bằng cấu hình; sau này nghiên cứu Viettel, VNPT, FPT, MISA (02/12) |
| Q7 | Vé ký PL-07 | Dời sang đợt H, làm PL-01…06 và PL-08 trước (02/12) |
| Q8 | Font | Times New Roman thật chép vào image Linux, không đưa lên git (02/12) |

## Mã lỗi mới (hỏi duyệt khi viết code vì là hợp đồng với FE)

`636` chứng thư bị thu hồi · `637` không kiểm được trạng thái · `638` kiểu mẫu chữ ký không hợp lệ · `639` thiếu khoá vé (đợt H) · `640` đang ký lô khác · `641` khoá không phải RSA · `642` chứng thư sai phạm vi sử dụng (policy; chỉ chặn khi bật `Trust:EnforcePolicies`) · `643` mẫu đặt khối ở trang không có trong file · `651` mở phiên chưa xác nhận chủ chứng thư / được uỷ quyền (03/12).

> **Tiếp:** [ky-so-thi-cong-0-nen.plan.md](ky-so-thi-cong-0-nen.plan.md) — đợt 0: nền vận hành.
