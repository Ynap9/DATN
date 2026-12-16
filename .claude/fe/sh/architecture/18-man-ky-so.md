# Màn Ký số: mẫu chữ ký, ký số theo lô (kèm popup cài plugin)

> **Phần 18/18** · trước: [17-man-kiem-tra-dong-goi.md](17-man-kiem-tra-dong-goi.md) · mục lục: [README.md](README.md)

Không có màn riêng cho plugin: `PluginSetupDialogComponent` là **popup** mở từ màn Ký số (bấm chip "Chưa kết nối plugin ký số", nút Cài plugin ở bước Chứng thư, hoặc tự bật một lần mỗi phiên khi plugin chưa sẵn sàng, cờ `PluginStateService.hasPrompted`). Popup nói rõ lý do (chưa cài, bị Chrome chặn mạng cục bộ, phiên bản cũ), có Tải bộ cài và Kiểm tra lại; đóng với `true` khi plugin đã sẵn sàng thì màn đọc lại chứng thư.

Module FE `features/digital-signature/` ứng với module BE `digital-signature` (route BE `api/v1/digital-signature/...`). Nghiệp vụ và hợp đồng
plugin: [../../be/nghiep-vu/09-mau-chu-ky.md](../../../be/sh/nghiep-vu/09-mau-chu-ky.md), [10-lo-ky.md](../../../be/sh/nghiep-vu/10-lo-ky.md); plan
[../../be/plans/ky-so-thi-cong-4-fe-va-thu.plan.md](../../../be/sh/plans/ky-so-thi-cong-4-fe-va-thu.plan.md).

## Màn và route

| Route FE (`/sohoa/digital-signature/...`) | Component | Quyền (một trong các key) |
|---|---|---|
| `template` | `TemplateListComponent` (bấm tên mẫu mở cấu hình, menu ⋯ chỉ có Đổi tên / Xóa) + `TemplateFormComponent` (dialog tạo / đổi tên) | `Menu...Template`, `Function...Template.View` |
| `template/:id` | `TemplateConfigComponent` + `TemplatePageCanvasComponent` (pdf.js) | như trên |
| `signing-batch` | `SigningBatchComponent` (4 bước), `SigningEvidenceComponent` (ngăn kéo bằng chứng bên phải) | `Menu...SigningBatch`, `Function...SigningBatch.View` |

## Tầng gọi

| File | Vai trò |
|---|---|
| `services/template.service.ts`, `signing-batch.service.ts`, `plugin.service.ts` | Gọi BE, mỗi controller một file. `updateConfig` dựng `FormData` (`Positions[i].Field`), PUT **ghi đè toàn bộ** nên luôn gửi đủ trường |
| `services/plugin-agent.service.ts` | Gọi **plugin ở máy người dùng** (`environment.pluginUrl`, mặc định `http://127.0.0.1:17739`), không qua BE. Giữ mã phiên trong bộ nhớ (không localStorage), gắn header `X-Phien-Ky` cho `ky` và `dong-phien`; mọi lời gọi đặt `SKIP_AUTH` (không lộ Bearer cho plugin) và `SKIP_ERROR_TOAST` |
| `features/digital-signature/plugin/plugin-state.service.ts` | Dò trạng thái plugin: `ready`, `not-installed` (không kết nối sau 3 giây), `blocked` (quyền `loopback-network` của Chrome bị từ chối), `outdated` (BE báo phiên bản không hỗ trợ) |
| `features/digital-signature/signing-batch/signing-run.service.ts` | **Vòng ký**, service gốc nên sống qua điều hướng giữa các màn |

## Vòng ký (`SigningRunService.run`)

1. `PluginAgentService.openSession(thumbprint, soFile)`: plugin hiện hộp đồng ý và hộp PIN, trả `maPhien` và chứng thư công khai. `soFile` = `totalFiles − signedFiles` của lô (gồm file chờ, lỗi và file đang ký dở sẽ trả về chờ); không đếm từ danh sách file vì có thể cũ, thiếu lượt thì plugin trả `HET_LUOT` và file bị đánh lỗi.
2. `POST session` (kèm `isOwnerConfirmed`, ghi vào nhật ký lô) rồi `POST start`.
3. Lặp: `GET requests` (long-poll 25 giây; mảng rỗng thì gọi lại khi lô còn `SIGNING`) → plugin `ky` → `POST signatures` (trả luôn đợt kế).
4. Mã `ma` của plugin `PHIEN_DONG` / `TOKEN_RUT` (hoặc plugin không trả lời) gửi `isSessionLost = true` và dừng vòng, lô tự `PAUSED`; mã khác gửi `error` cho đúng yêu cầu đó.
5. Tiến độ làm mới mỗi 2 giây bằng `GET progress`. Xong hoặc dừng thì đóng phiên plugin.
6. Vòng ký gãy (lỗi HTTP, máy chủ trả lỗi, lỗi không lường): gọi `POST pause` nếu chính lần chạy này đã `start`, và `DELETE session` nếu chính nó đã mở phiên máy chủ; lỗi của hai lời gọi này bị bỏ. Không dừng lô do tab khác đang ký.

Cả plugin lẫn BE báo lỗi nghiệp vụ bằng **HTTP 200 kèm `status = 0`**: luôn kiểm `status` trước khi đọc `data` (`unwrap` trong service). Lỗi mở phiên `636` / `637` / `640` / `641` có câu riêng, không cho thử lại ngay.

Lưu ý: `pagehide` gửi `POST pause` và `dong-phien` bằng `fetch` `keepalive`; trình duyệt có thể bỏ, lưới an toàn là máy chủ: yêu cầu chờ chữ ký quá 120 s (`634`) thì lô tự `PAUSED` và đóng phiên (chậm tối đa 2 phút).

Lưu ý: `maPhien` chỉ sống trong bộ nhớ tab. F5 giữa lô thì mất mã: màn tự lấy lại lô dở bằng `GET running`, người dùng chọn chứng thư và bấm **Ký tiếp** để mở phiên mới.

## Mẫu chữ ký

- Danh sách `DataTable` phân trang + từ khoá; cột tên là ô `CUSTOM_COMP` (`template-cells.ts`) bấm vào mở luôn màn cấu hình. Tạo mẫu (tên, mô tả, **kiểu** chọn bằng hai thẻ có hình minh hoạ) xong mở luôn màn cấu hình. Kiểu chọn một lần, không đổi sau.
- Màn cấu hình theo khuôn `config-template` của soHoaSaoMai: lưới 4fr / 8fr, thẻ gọn (viền, bo 12px, tiêu đề 13px đậm). Cột trái là ba thẻ Thông tin ký, **Mẫu chữ ký** (khay kéo thả chữ ký số / dấu đỏ / chữ ký tay, nút Ảnh dấu và Ảnh chữ ký tay) và Tuỳ chọn (checkbox, màu, font, cỡ chữ, thanh độ đậm). Cột phải là thẻ "Vị trí trên trang" dính khi cuộn: dải file (File mẫu, tên file kèm số trang, Chọn file) và khung cuộn chứa **mọi trang PDF xếp dọc**. Khối thả từ khay vào đúng trang; viền, nút xoá và bốn ô đổi cỡ chỉ hiện khi rê chuột. Đầu trang có "Có thay đổi chưa lưu", Quay lại và Lưu cấu hình (Lưu chỉ bật khi `isDirty`).
- Bảng danh sách căn giữa tiêu đề và dữ liệu (`CENTER` ở `headerContainerStyle` và `cellStyle`), riêng cột **Tên mẫu** căn trái sát lề. Cột Người tạo lấy `createdByName` do BE ghép từ `Users` (`FullName`, rỗng thì `UserName`).
- Kiểu `1` (TT05): ẩn màu, font, cỡ, hai ô "hiển thị chữ ký số" và "nhồi vào ảnh"; khối chữ ký số hiện đường nét để xem ở góc trên phải trang 1 (hằng `TEMPLATE_ARCHIVE_POSITION`, khớp `TemplateConst.ARCHIVE_SIGNATURE_*` của BE) và **không gửi** lên: máy chủ tự đặt. Ảnh dấu và chữ ký tay vẫn thêm được.
- `TemplatePageCanvasComponent` vẽ lần lượt mọi trang bằng pdf.js (rộng 640px), khối là tỉ lệ `0–1` gốc trên-trái của chính trang đó, cỡ chữ chữ ký số co theo bề rộng trang như máy chủ. PDF lấy từ `sample-file` của BE hoặc chọn từ máy.

`app-template-page-canvas` có ba input tuỳ chọn, không truyền thì như màn cấu hình mẫu: `readonly` (không kéo / thả / xoá khối), `renderWidth` (mặc định 640 px), `maxPages` (0 = mọi trang).
Lưu ý: pdf.js chạy worker `projects/shared/assets/pdf.worker.min.js` (chép từ `node_modules` bởi `scripts/copy-pdf-worker.mjs` trong hook `pre*` của `package.json`, file bị gitignore). Đừng trỏ thẳng `.mjs`: nhiều máy chủ tĩnh trả sai MIME. API pdf.js bản 6: `PDFDocumentProxy` không có `destroy`, huỷ qua `PDFDocumentLoadingTask`; `page.render` nhận `canvas`.

## Ký số (màn Lô ký)

Nhãn menu / tiêu đề / breadcrumb là "Ký số" (icon `pi-signature`; route `signing-batch`, tên file / class và quyền giữ nguyên); thuật ngữ miền "lô" giữ ("Lô #12", "Lô mới", "Huỷ lô", "Xóa lô", hộp xác nhận / toast chỉ nói "lô", không "lô ký").

Bước đầu theo màn Lô ký của soHoaSaoMai, hai thẻ cân nhau. Thẻ **Nguồn file cần ký**: nút chọn *Tải từ máy* / *Từ dự án*. *Từ máy* là vùng kéo thả PDF kèm hai nút Chọn file / Chọn thư mục (chỉ giữ `.pdf`, bỏ trùng tên, báo số file bị bỏ); file chọn ở đây giữ trong trình duyệt và **được tải lên ngay sau khi tạo lô** (cùng hàm `upload` của bước 2, tuần tự từng lượt 200 file). *Từ dự án* là dropdown tìm được các dự án đang nghiệm thu / đã xong mà người dùng được ký (`GET signing-batch/project`), dòng "n file cần ký · m văn bản có PDF, đã ký k" và hộp vàng "Còn n văn bản chưa kiểm hoặc chưa QA đạt". Thẻ **Cấu hình chữ ký**: dropdown **Template chữ ký** (nguồn *Từ dự án* thì chọn sẵn mẫu TT05, đổi được) kèm nhãn TT05 / Văn bản thường, rồi ô **Tên đợt ký** (bắt buộc với nguồn *Từ máy*, mặc định "Đợt ký {ngày}", bấm "Lô mới" cũng về giá trị này; *Từ dự án* hiện tên dự án và khoá ô, máy chủ lấy tên dự án; trước đây FE gửi `null` khi để trống và máy chủ trả `605`). Chứng thư chọn ở bước 3. Tạo lô theo dự án gọi `POST signing-batch/project`; bước *File cần ký* của lô dự án chỉ hiện thẻ "Lô của dự án …" và bảng file, không có vùng tải lên. Vào bằng `?projectId=` (menu dòng "Ký số" ở danh sách dự án) thì chọn sẵn nguồn và dự án.

Một thanh bốn bước: **Mẫu chữ ký** (chọn bằng thẻ) → **File cần ký** (kéo thả; tự chia lượt 200 file, gửi **tuần tự** vì hai lượt song song trùng `Order`; file bị bỏ hiện kèm lý do) → **Chứng thư** (thẻ chứng thư từ plugin, chứng thư không ký được hiện mờ kèm `reason`; cột phải "Sẽ ký như thế này" vẽ **trang đầu của file đầu tiên chưa ký** (`GET {id}/files/{fileId}/source` qua `DownloadService`) kèm khối chữ ký theo mẫu của lô bằng `app-template-page-canvas` ở chế độ chỉ xem (`readonly`, `renderWidth` 300, `maxPages` tới trang cuối có khối; lô không còn file chờ ký thì báo chữ, tải lỗi thì lần vào lại tải lại; mẫu TT05 vẽ khối cố định như màn cấu hình), cùng 3 bước plugin sẽ hỏi; tick "Tôi là chủ chứng thư hoặc được cơ quan uỷ quyền ký") → **Ký**.
Lô dự án ở bước chứng thư hiện thêm ước thời gian = số file còn × 0,5 giây (làm tròn lên phút), số đo ở [../../be/nghiep-vu/10-lo-ky.md](../../../be/sh/nghiep-vu/10-lo-ky.md); lúc đang chạy dùng tốc độ đo thật.

Chứng thư chỉ chọn được khi `canUseCertificate`: `allowsSigning` và plugin không trả `reason`. Mở phiên hỏng lúc lô còn mới thì màn về bước Chứng thư và hiện `run.error` tại đó.

Màn mẫu chữ ký ẩn nút theo quyền: Thêm mẫu (`Template.Create`), Đổi tên (`Template.Update`), Xóa (`Template.Delete`), Lưu cấu hình và hai nút ảnh (`Template.Update`, thiếu thì ghi "Bạn chỉ có quyền xem mẫu"). Menu "Mẫu chữ ký" hiện khi có `Menu.DigitalSignature.Template` hoặc `Template.View`.

Lưu ý: phần đầu màn Ký số đọc `current = run.batch ?? batch`; cập nhật lô ngoài vòng ký (huỷ, đọc lại tiến độ) phải cập nhật cả `run.batch`, không thì còn hiện trạng thái cũ.

Chữ ký xem trước in tên chủ chứng thư (`commonName`) ở cả hai kiểu mẫu. Bước Ký có các trạng thái chờ đồng ý ở plugin, đang ký (tốc độ và thời gian còn lại **đo từ lần chạy hiện tại**, chỉ hiện sau 3 file đã ký; `SigningRunService.filesPerMinute` chốt theo nhịp đọc tiến độ, đừng tính theo đồng hồ trong getter của component vì Angular ném `NG0100`), tạm dừng (nút Ký tiếp quay lại bước Chứng thư), hoàn tất (4 ô số liệu B-LT / B-T / lỗi). Bảng file lọc theo Tất cả / Đã ký / Chờ ký / Lỗi, phân trang 20 dòng ở FE, có cột mức PAdES (file `B-T` có nhãn "Chưa đủ dữ liệu kiểm lâu dài"); cột ⋯ (chỉ file đã ký) có Bằng chứng (ngăn kéo) và Tải bản ký.

## Lịch sử ký số

Route `signing-batch-list` (menu "Lịch sử ký số", cùng quyền `Menu.DigitalSignature.SigningBatch`). `DataTable` phân trang phía máy chủ, lọc từ khoá (tên thư mục ký), trạng thái, từ / đến ngày, cùng một hàng dùng placeholder thay nhãn như màn Tiến độ xử lý, không có dòng đếm "n lô" (bộ lọc theo `valueChanges` của form control, vì `app-calendar` không có sự kiện chọn). Admin thấy lô của mọi người, người khác chỉ lô mình tạo (BE quyết). Admin (`isSuperAdmin` hoặc role Admin, như màn Nhóm nhân viên) có thêm ô **Người tạo** (`app-select` có tìm, nạp `auth/user/paging` với `pageSize: -1`) gửi `createdBy`; người khác không có ô vì BE bỏ qua tham số này. Hành động "Xóa" chỉ hiện với lô `NEW` / `DONE` / `CANCELLED` / `FAILED`; người không phải chủ lô bấm xoá sẽ nhận lỗi `...NotOwned` từ BE.
"Xem chi tiết" mở `SigningBatchDetailComponent` (DynamicDialog 62rem): tóm tắt lô, bảng file phân trang 20 dòng ở FE, ngăn kéo Bằng chứng dùng chung với màn Ký số, tải từng bản ký và nút **Tải ZIP file đã ký** (`POST zip` rồi hỏi `GET zip/{jobId}` mỗi 2 giây tới khi xong, mở `downloadUrl`).

## Kiểm tra chữ ký

Route `signature-check`, chỉ quyền `Function.DigitalSignature.Verify` (menu "Kiểm tra chữ ký", Admin). Trang là **Kiểm tra file** (kéo thả hoặc chọn một PDF, bảng 5 điều kiện mỗi chữ ký, kết luận, cảnh báo, nút tải báo cáo JSON dựng ở FE từ kết quả); nút "Chẩn đoán dịch vụ ký" mở **một popup** (`p-dialog` 560px) chứa danh sách kết quả, "Chạy lại" và "Đóng", trang không còn khối chẩn đoán. Popup tự chạy ở lần mở đầu, mở lại giữ kết quả cũ; chưa có kết quả hiện "Đang kiểm…" / "Không chẩn đoán được"; lỗi HTTP do interceptor toast.

## Đã kiểm và chưa kiểm

Đã bấm trên Chrome và Edge ngày 04/12/2026, USB token và plugin thật, vai Leader: ký lô dự án và lô tải file lên đạt `B-LT`, xem trước,
ngăn kéo Bằng chứng, chip "Ký số" ở danh sách văn bản, lịch sử lô, chi tiết lô, tải ZIP, huỷ và xoá lô; tab Kiểm tra file bằng tài khoản Admin.
Các luật về chứng thư không dùng được, lỗi mở phiên, huỷ lô, nút theo quyền ở màn mẫu và "Xem bản ký" đã kiểm lại cùng ngày (ca plugin từ chối là giả lập).

Cùng ngày kiểm thêm: tạm dừng, tải lại trang, ký tiếp, rút token giữa lô; mẫu có ảnh dấu / chữ ký tay; kéo thả file; tab Chẩn đoán dịch vụ ký; hộp cài plugin và tải bộ cài; thêm, cấu hình, đổi tên, xoá mẫu.

Chưa kiểm trên trình duyệt: lô hàng nghìn file, tên miền thật (hộp quyền truy cập mạng cục bộ của trình duyệt chưa xuất hiện khi chạy ở `localhost`).

Lô đã huỷ hiện nút "Lô mới" thay chỗ nút "Huỷ lô".

Lưu ý: rút token thì vòng ký phía trình duyệt dừng trước khi máy chủ chốt `PAUSED`; nhịp làm mới danh sách file phải đọc lại cả trạng thái lô (`afterRun`), không thì màn kẹt ở "Đang ký" và thiếu nút "Ký tiếp".

> **Tiếp:** hết bộ tài liệu FE.
