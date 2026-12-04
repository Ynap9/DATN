# Plan thi công ký số, phần 4: FE, chạy thử token thật, ký theo dự án

> **Phần 4/4** · trước: [ky-so-thi-cong-3-kiem-tra.plan.md](ky-so-thi-cong-3-kiem-tra.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **sửa lại 02/12, đã duyệt 02/12; bước 1–5 (KS-01…KS-06, NV-03…NV-05) và cột Bằng chứng của bước 6 đã dựng 02/12 (đợt D, chưa chạy với token thật), NV-01 xem trước trang đầu file đầu tiên đã dựng 03/12 (route `GET {id}/files/{fileId}/source`), ước thời gian cho lô dự án đã thêm 04/12 (0,5 giây một file); NV-02 (BE + FE), KS-08, KS-09, KS-10, KS-11, KS-15 đã dựng 02/12 (nhóm A của đợt G, chưa gọi thử); KS-12 + KS-13 (BE ký theo dự án, migration `Add_Submission_SignedFile`) đã dựng 02/12, chưa gọi thử API tạo lô và runner với token thật; KS-14 (FE tab "Từ dự án", cột "Đã ký", hành động "Ký số", chip "Ký số" ở danh sách văn bản) đã dựng 02/12, chưa chạy trên trình duyệt với token thật; bước 7: 04/12 đã ký token thật (lô 100 file, số đo ở nghiep-vu/10), còn Adobe, veraPDF, rút token giữa lô, chứng thư thứ hai; KS-16 đã cập nhật tài liệu 04/12** (bản 28/11 đã duyệt, chưa code). Chi tiết từng KS ở `Downloads\Cường\M3_KySo_KhoLuuTru_DanhSachTask.txt`; mục dưới chỉ ghi
> **phần đổi** do mô hình mới và nghiệp vụ nghiệm thu ([../nghiep-vu/22-nghiem-thu-du-an.md](../nghiep-vu/22-nghiem-thu-du-an.md)). Giao diện bám màn ký số của soHoaSaoMai.

## Input

- FE: `DIGITAL_SIGNATURE_ROUTES = []`, chưa có `pluginUrl`, chưa có pdf.js. Quy ước FE: [../../fe/architecture/README.md](../../fe/architecture/README.md).
- Phần 0–3 xong: plugin 3.1.0 (`maPhien`, `soFile`, mã lỗi), `SV-01` (640), lỗi `636` / `637` / `641`, `638` (kiểu mẫu không hợp lệ), `643` (mẫu đặt khối ở trang không có trong file), bộ kiểm và cột bằng chứng, `verify`. **Không có vé ký**: API `requests` / `signatures` giữ dạng mảng.
- Tham khảo vòng ký của soHoaSaoMai (`phien-ky.service.ts`): service gốc `providedIn: 'root'` để vòng ký sống qua điều hướng; `pagehide` đưa lô về tạm dừng.

## Steps

1. **KS-01 nền** (4 giờ): như danh sách task; `pluginUrl` = `http://127.0.0.1:17739`.
2. **KS-02 PluginService** (5 giờ + 1 giờ NV-03). `openSession(thumbprint, fileCount)` trả `maPhien`, giữ trong service (không localStorage), mọi lời gọi `ky` / `dong-phien` gửi header
   `X-Phien-Ky`. Dò trạng thái timeout ≥ 3 giây. **NV-03** phân biệt: gọi được; không kết nối (`TypeError` sau ≥ 3 giây) → "Chưa cài / chưa chạy plugin"; Chrome chặn quyền mạng cục bộ
   (`navigator.permissions.query({ name: 'loopback-network' })` = `denied`) → hướng dẫn mở lại quyền. Plugin báo phiên bản lỗi thời → nút tải bộ cài. Thử trên Chrome và Edge hiện hành.
3. **KS-03 + KS-04 mẫu chữ ký** (16 giờ + 1 giờ). Chọn kiểu khi tạo, không đổi sau: **Tài liệu lưu trữ (TT05)** → khối chữ ký số khoá góc trên phải trang 1, ẩn màu / font / cỡ (ảnh dấu và chữ ký tay vẫn cho thêm, chốt 02/12),
   hiện dòng "Theo TT05/2025 Điều 8: hiển thị tên cơ quan nếu chứng thư có, không thì tên người"; **Văn bản thường** giữ đủ như danh sách task.
4. **KS-05 tạo lô** (5 giờ): như danh sách task. Kết quả `AddFiles` hiện số file bị bỏ **kèm lý do** (trùng tên, không PDF, quá cỡ), không bỏ lặng.
5. **KS-06 vòng ký** (10 giờ + 3 giờ NV-01 + 1 giờ NV-04 + 1 giờ NV-05).
   - **NV-01** trước khi mở phiên: xem trước file đầu (pdf.js) có khối chữ ký theo mẫu; tóm tắt "N file · chứng thư <CN, cơ quan> (hạn <ngày>) · mẫu <tên> · kiểu <TT05 / thường>";
     lô dự án hiện thêm **ước thời gian** = số file còn × `T_token` đo ở KS-07; nhắc cắm token và giữ tab mở.
   - **NV-04**: mẫu TT05 mà chứng thư không có `O` / `OU` (sẽ in tên người) → hộp vàng cảnh báo, vẫn cho ký.
   - **NV-05**: chứng thư công vụ chỉ cấp cho cán bộ / cơ quan nhà nước, công ty thi công không tự có (NĐ 68 Điều 2, 10): trước khi mở phiên có ô tick bắt buộc "Tôi là chủ chứng thư hoặc được cơ quan uỷ quyền ký"; giá trị tick, người dùng và `Subject` chứng thư ghi vào nhật ký lô (đổi nội dung `AuditLog`, không đổi schema).
   - Vòng: `openSession` plugin (hộp đồng ý + PIN) → `POST session` → start → lặp `requests` → plugin `ky` → `signatures`. `Ma` plugin `PHIEN_DONG` / `TOKEN_RUT` → gửi `isSessionLost = true` và dừng
     vòng, lô tự `PAUSED`; các mã khác → `error` cho đúng yêu cầu. Lỗi `636` / `637` / `641` / `640` hiện câu riêng, không cho thử lại ngay. Đóng tab: thử `dong-phien` (có thể bị bỏ), lưới an toàn là máy chủ.
6. **Chi tiết lô**: cột "Bằng chứng" mở hộp băm trước / sau, giờ TSA, OCSP, mức PAdES; file `B-T` có nhãn "Chưa đủ dữ liệu kiểm lâu dài". **NV-02 FE** (3 giờ, menu chỉ Admin): kéo thả 1 PDF, bảng 5 điều kiện
   mỗi chữ ký, kết luận Hợp lệ / Chưa xác định / Không hợp lệ, tải báo cáo JSON.
7. **KS-07 chạy token thật + đo** (8 giờ). Kịch bản [../ky-so/02-kiem-chung.md](../ky-so/02-kiem-chung.md) + 5 bài thử ở [../ky-so/05-plugin.md](../ky-so/05-plugin.md), thêm:
   - Adobe "LTV enabled"; pyHanko LTV không mạng (ghi cấu hình `retroactive_revinfo` đã dùng); veraPDF PDF/A-2b; chốt cách lấy OCSP (Phần 1 bước 5);
   - **TT05**: ký 2–3 chứng thư thật, chụp dòng hiển thị, chốt luật chọn `OU` / `O` (Q5); trang xoay; trong **container** có font Times New Roman;
   - đo `T_token`, TSA, bộ kiểm / file; **lô ≥ 1.000 file** chạy hết, RAM phẳng, OCSP lấy lại khi quá 3 giờ nếu chạy đủ lâu;
   - thử phá: sửa 1 byte, gọi plugin không `maPhien`, vượt `soFile`, mở phiên lô thứ hai (`640`), rút token giữa lô.
   Ghi số đo vào [../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md) và báo cáo đồ án.
8. **Đợt 2 KS-08…KS-16**, đổi so với danh sách task:
   - **KS-12 ký theo dự án**: chỉ dự án `ACCEPTING` / `DONE`; người tạo là Admin / SuperAdmin hoặc Leader của dự án (cùng luật nghiệm thu, `337`). Mẫu mặc định kiểu TT05. Danh sách chép là **ảnh chụp lúc tạo lô**
     (mọi văn bản chưa xoá có PDF); lô thứ hai cùng dự án chỉ chép văn bản **chưa có `SignedObjectKey`** để không ký đôi. Dự án do Admin cho qua (`isForced`) còn văn bản chưa đạt điều kiện → hộp cảnh báo
     "còn n văn bản chưa kiểm / QA Đạt", không chặn. Chép PDF tính luôn `SourceSha256`.
   - **KS-13 đánh dấu đã ký** (`SignedObjectKey`, `SignedDate`, `SigningBatchId`; xác nhận tên cột khi viết task vì đổi schema): thêm luật **xoá dấu "đã ký" khi file PDF của văn bản bị thay**
     (import sửa văn bản, đổi link) để chip "Đã ký" không nói dối; chip "Cần ký lại" ở danh sách.
   - **KS-14**: "Đã ký n / N" ở danh sách dự án, chip "Đã ký" + xem bản ký ở màn nhập liệu; đóng gói SIP theo dự án (dùng bản ký) để sau, chốt 03/12.
   - **KS-15 chẩn đoán**: thêm font Times New Roman có / không, OCSP gọi được, TSA gọi được, CA ghim đã nạp (theo cấu hình), phiên bản plugin hỗ trợ.
   - **KS-16 tài liệu**: `nghiep-vu/09`, `10`, `09-chu-ky-so`; chương báo cáo dùng bảng 5 điều kiện + số đo KS-07.
9. Build: `npm run build:admin` sạch; BE build sạch; cập nhật `ky-so-local.plan.md` (bước 1 xong) và bộ `.claude/be/ky-so`.

## Expected output

- Người dùng có token: cài plugin 3.1.0, chọn mẫu TT05, ký lô 200 file với 1 lần đồng ý + 1 lần PIN; mọi file B-LT, Adobe xanh, dòng hiển thị đúng TT05.
- Ký theo dự án: dự án nghiệm thu xong thành lô ký, mỗi văn bản có dấu "Đã ký"; đổi file thì dấu mất.
- Màn Kiểm tra chữ ký số đưa file bất kỳ vào ra kết luận giống pyHanko.

## Điểm cần chú ý

- `maPhien` chỉ sống trong bộ nhớ tab. F5 giữa lô thì mất mã: người dùng mở phiên lại (KS-06 đã có "ký tiếp"); plugin cũ tự đóng sau 15 phút rảnh.
- Lô dự án lớn (hàng nghìn file) cần token cắm liên tục và tab mở hàng giờ: nếu không chấp nhận được thì chia lô theo loại văn bản (tuỳ chọn thêm sau khi có số đo KS-07).
- Task FE chia cho ai: M3 người dùng tự làm (chốt 26/11), plan không giao người.
- Việc kho (KHO-*) không nằm trong plan này; KY-06 (B-LTA) làm ở KHO-18 / KHO-23.

> **Tiếp:** [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md) — quay về mục lục và thứ tự đợt.
