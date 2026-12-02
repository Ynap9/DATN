# Plan thi công ký số, phần 4: FE, chạy thử token thật, đợt 2

> **Phần 4/4** · trước: [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **đã duyệt 28/11**, chưa code. Chi tiết từng KS ở `Downloads\Cường\M3_KySo_KhoLuuTru_DanhSachTask.txt`;
> mục dưới chỉ ghi **phần đổi** do mô hình mới. Giao diện bám màn ký số của soHoaSaoMai (chốt thiết kế theo soHoaSaoMai).

## Input

- FE: `DIGITAL_SIGNATURE_ROUTES = []`, chưa có `pluginUrl`, chưa có pdf.js. Quy ước FE: [../../fe/architecture/README.md](../../fe/architecture/README.md).
- Phần 1–3 xong: API trả `{ ticket, requests }`, mở phiên nhận `pluginSessionHash` + `origin`, có `verify`.

## Steps

1. **KS-01 nền** (4 giờ): như danh sách task.
2. **KS-02 PluginService** (5 giờ + 1 giờ NV-03). Thêm `openSession(thumbprint, fileCount)` trả `maPhien`, giữ
   `maPhien` trong service (không localStorage), `sign(maPhien, ticket, requests)`. **NV-03**: phân biệt 3 trạng thái:
   gọi được; không kết nối (`TypeError` sau ≥ 3 giây) → "Chưa cài / chưa chạy plugin"; Chrome chặn quyền mạng cục bộ
   (đọc `navigator.permissions.query({ name: 'loopback-network' })` nếu có, trạng thái `denied`) → hướng dẫn mở lại
   quyền trong biểu tượng ổ khoá. Thử trên Chrome bản hiện tại, ghi kết quả.
3. **KS-03 + KS-04 mẫu chữ ký** (16 giờ + 1 giờ). Thêm chọn kiểu mẫu khi tạo (không đổi sau khi tạo):
   **Tài liệu lưu trữ (TT05)** thì màn cấu hình chỉ còn khối chữ ký số, khoá vị trí góc trên phải trang 1, ẩn
   màu / font / cỡ / ảnh, hiện dòng "Theo TT05/2025 Điều 8"; **Văn bản thường** giữ đủ như danh sách task.
4. **KS-05 tạo lô** (5 giờ): như danh sách task.
5. **KS-06 vòng ký** (10 giờ + 3 giờ NV-01 + 1 giờ NV-04).
   - **NV-01** trước khi mở phiên: khung xem trước file đầu (pdf.js) có vẽ khối chữ ký theo mẫu, tóm tắt
     "N file · chứng thư <CN> (hạn <ngày>) · mẫu <tên> · kiểu <TT05 / thường>", nút "Ký N file".
   - **NV-04**: mẫu TT05 mà chứng thư có vẻ cá nhân (subject không có `O=` / `OU=` cơ quan) → hộp vàng cảnh báo,
     vẫn cho ký.
   - Vòng ký: `openSession` plugin (hộp đồng ý + PIN ở máy người ký) → `POST session` gửi `pluginSessionHash`
     (SHA-256 của `maPhien`, tính bằng `crypto.subtle`) + `origin` → start → lặp `requests` → plugin `ky` kèm vé →
     `signatures`. Lỗi `636` / `637` (thu hồi / không kiểm được OCSP) hiện câu riêng, không cho thử lại ngay.
6. **Chi tiết lô** thêm cột "Bằng chứng" mở dialog: băm trước / sau, giờ TSA, OCSP, mức PAdES (cột Phần 3).
   **NV-02 FE** (3 giờ, menu chỉ hiện với Admin): màn Ký số › Kiểm tra chữ ký: kéo thả 1 PDF, bảng 5 điều kiện mỗi chữ ký, kết luận
   Hợp lệ / Chưa xác định / Không hợp lệ, tải báo cáo JSON.
7. **KS-07 chạy token thật + đo** (6 giờ). Kịch bản 02-kiem-chung + 5 bài thử ở 05-plugin, thêm:
   - Adobe "Signature is LTV enabled"; pyHanko chế độ LTV không mạng: valid / trusted / intact;
   - veraPDF PDF/A-2b trên file nguồn PDF/A sau khi ký;
   - chốt cách lấy OCSP (trước hay sau TSA, xem Phần 1);
   - đo `T_token`, TSA trung bình, thời gian kiểm vé, bộ kiểm sau ký / file;
   - thử phá: sửa 1 byte, gọi plugin không vé, dùng lại vé, origin khác.
   Ghi số đo vào [../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md) và báo cáo đồ án.
8. **Đợt 2 KS-08…KS-16** như danh sách task, đổi:
   - KS-12 ký theo dự án mặc định mẫu kiểu TT05; chép PDF thì tính luôn `SourceSha256`.
   - KS-13 cột `Submission` (SignedObjectKey, SignedDate, SigningBatchId): xác nhận tên khi viết task (đổi schema).
   - KS-15 chẩn đoán thêm: OCSP gọi được, khoá vé đã nạp (`kid`), CRL https.
   - KS-16 tài liệu: `nghiep-vu/09`, `10`, chương báo cáo dùng bảng 5 điều kiện + số đo KS-07.
9. Build: `npm run build:admin` sạch; BE build sạch; cập nhật `ky-so-local.plan.md` (bước 1 xong) và bộ `.claude/be/ky-so`.

## Expected output

- Người dùng có token: cài plugin, chọn mẫu TT05, ký 200 file với 1 lần đồng ý + 1 lần PIN; mọi file B-LT, Adobe xanh.
- Màn Kiểm tra chữ ký số đưa file bất kỳ vào ra kết luận đúng như pyHanko.

## Điểm cần chú ý

- `maPhien` chỉ sống trong bộ nhớ tab. F5 giữa lô thì phiên plugin mất → người dùng mở phiên lại (KS-06 đã có "ký tiếp").
- Không gửi `maPhien` gốc lên máy chủ: máy chủ chỉ cần băm để gắn vào vé.
- Task FE chia cho ai: M3 người dùng tự làm (chốt 26/11), plan không giao người.
