# Plan thi công ký số: mục lục và thứ tự

> Trạng thái: **đã duyệt 28/11**, chưa code. Mô hình đích đã chốt ở
> [../ky-so/06-de-xuat-mo-hinh.md](../ky-so/06-de-xuat-mo-hinh.md). Plan cũ
> [ky-so-local.plan.md](ky-so-local.plan.md) (runner 3 chặng, cầu dao TSA) giữ nguyên, plan này nối tiếp.
> Danh sách task gốc: `Downloads\Cường\M3_KySo_KhoLuuTru_DanhSachTask.txt` (KS-01…KS-16).

## Bộ plan

| Phần | Nội dung | Mã cải tiến |
|---|---|---|
| [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md) | Máy chủ: bỏ signing-time, chuỗi CA ghim, OCSP trước khi ký, DSS (B-LT), 2 kiểu mẫu, PDF/A | KY-01…05, KY-07 |
| [ky-so-thi-cong-2-ve-ky.plan.md](ky-so-thi-cong-2-ve-ky.plan.md) | Plugin Windows + vé ký (job ticket) giữa máy chủ và plugin | PL-01…07 |
| [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md) | Bộ kiểm 5 điều kiện, hồ sơ bằng chứng (đổi schema), màn Kiểm tra chữ ký số | KT-01, KT-02, NV-02 |
| [ky-so-thi-cong-4-fe-va-thu.plan.md](ky-so-thi-cong-4-fe-va-thu.plan.md) | FE ký số (KS-01…06) kèm NV-01, 03, 04; chạy thử token thật; đợt 2 KS-08…16 | NV-01, 03, 04 |

## Thứ tự làm và vì sao

| Đợt | Việc | Giờ | Vì sao xếp vậy |
|---|---|---|---|
| A | Phần 1 bước 1–4 + Phần 3 bước 1 (bộ kiểm) | ~24 | Đúng chuẩn trước, có bộ kiểm để tự đo từng bước, không cần token |
| B | Phần 3 bước 2 (schema bằng chứng) + Phần 1 bước 5–6 | ~12 | Migration một lần, trước khi có dữ liệu ký thật |
| C | Phần 2 (plugin + vé ký) | ~30 | Đổi giao thức plugin trước khi FE gọi, để FE viết một lần |
| D | Phần 4 bước 1–6 (FE KS-01…06) | ~42 | Theo giao thức mới |
| E | Phần 4 bước 7 (KS-07 chạy token thật, đo, Adobe / pyHanko / veraPDF) | ~6 | Cột mốc "ký số demo được" |
| G | Phần 4 bước 8 (KS-08…16) + Phần 3 bước 3 (màn kiểm) | ~49 | Lấp BE, ký theo dự án, tài liệu |

Tổng ≈ 163 giờ (KS-01…16 ~88 giờ + cải tiến ~75 giờ). Trùng việc với KS-07 / KS-15 đã trừ.
Lưu ý: kho (KHO-*) không nằm trong plan này. KY-06 (B-LTA) làm ở KHO-18 / KHO-23, dùng lại bộ kiểm của Phần 3.

## Quyết định đã có

- Ký ở máy người ký, khoá không rời chip; máy chủ dựng PDF và ghép CMS (không đổi).
- PL-01…07 có vé ký; xuất PAdES-B-LT; đổi schema lưu bằng chứng; có màn Kiểm tra chữ ký số; macOS hoãn (chốt 28/11).
- Hàng đợi ký trong RAM, chạy 1 instance (plan cũ, quyết định G).

## Đã chốt 28/11

| # | Điểm | Chốt |
|---|---|---|
| Q1 | Thuật toán ký vé | **ECDSA P-256 + SHA-256** (có sẵn .NET 9 hai phía), không dùng Ed25519 |
| Q2 | Thư viện OCSP / DSS / bộ kiểm | **Thêm `BouncyCastle.Cryptography`** chỉ vào `sh.be.infrastructure.external` |
| Q3 | Đổi schema | **Duyệt cả bảng** ở [Phần 3](ky-so-thi-cong-3-kiem-tra.plan.md#đổi-schema-kt-02), gồm `Template.Kind`, 1 migration |
| Q4 | Màn Kiểm tra chữ ký số | **Chỉ Admin**: key mới `Function.DigitalSignature.Verify` chỉ nằm trong bộ quyền đầy đủ Admin / SuperAdmin |

> **Tiếp:** [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md): sửa phần mật mã ở máy chủ.
