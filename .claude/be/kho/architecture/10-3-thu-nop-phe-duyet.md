# Thu nộp: phê duyệt, văn bản phê duyệt, trả lại

> **Phần 10.3/4 của module Thu nộp** · trước: [10-2-thu-nop-tiep-nhan.md](10-2-thu-nop-tiep-nhan.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-21 (KHO-TN-F, TT05 Đ25).

## Phê duyệt (`SubmissionApprovalService`, `api/v1/submission/approval`)

Mọi API cần `Function.ThuNop.Approve` (Lãnh đạo), trừ các API xem / tải lên văn bản đã ký và ZIP trả lại mở thêm cho
`Registration.Submit`. Với các API này service tự kiểm đúng cơ quan của đăng ký (`AgencyUser`); sai cơ quan thì báo như không thấy. Danh sách và link tệp văn bản
mở thêm cho `ThuNop.Receive` để viên chức xem ở màn Tiếp nhận (chỉ đọc).

| API | Việc |
|---|---|
| `GET paging` | Đăng ký Đã trình / Hoàn thành (`APPROVAL_STATUSES`), lọc năm, số hồ sơ đạt / không đạt, ngày tiếp nhận, cờ quá hạn chỉ khi còn Đã trình |
| `POST {id}/approve` | Đã trình → Hoàn thành (1171), bắt số + ngày quyết định (1172 / 1173), lưu `DecisionNo` / `DecisionDate` / `ApprovedBy` / `ApprovedDate` |
| `POST {id}/send-back` | Đã trình → Đang xử lý, bắt lý do (1174), ghi lịch sử, báo viên chức tiếp nhận |

- **Duyệt** khoá dòng đăng ký (UPDLOCK) trong transaction. Còn hồ sơ chưa có kết quả thì báo 1124. Hồ sơ Đạt không Thay thế mà
  đã có hồ sơ Đang lưu cùng mã (vào kho sau lúc quyết trùng) thì báo 1175, tránh hai hồ sơ Đang lưu cùng mã.
- Thay thế làm trước qua `IArchiveDossierService.ReplaceOldDossier` (dùng chung với `Decide` của N02). Hồ sơ cũ ra khỏi Đang lưu rồi
  hồ sơ mới mới vào. Hồ sơ Đạt → Đang lưu, bật `AipOutdated`, sự kiện PREMIS `accession`. Hồ sơ Không đạt → Không tiếp nhận, **giữ tệp**
  để đóng ZIP trả lại.
- Sau commit: dựng AIP từng hồ sơ Đạt, báo hội đồng xét huỷ cho hồ sơ bị thay thế, báo cơ quan nộp + viên chức tiếp nhận kèm số
  Đạt / Không đạt, tạo tác vụ nén ZIP trả lại nếu có hồ sơ Không đạt (mỗi hồ sơ một thư mục: PDF + `EAD.xml` + `EAD_DOC_{docId}.xml`). Lỗi ở bước sau commit chỉ ghi log, không đổi quyết định đã lưu.

## Văn bản phê duyệt (`thunop.SubmissionMinutes`)

Duyệt tạo sẵn các dòng Nháp: 1 Quyết định, 2 Biên bản thu nộp, 3 Biên bản nhận gói (`BB_NHANGOI`, chỉ khi nộp Trực tiếp mà bước nộp chưa lập, tức `HandoverJson` trống), 4 Biên bản giao
nhận, 5 Biên bản trả lại (chỉ khi có hồ sơ Không đạt). Dòng Nháp loại 3 không áp dụng bị
`FindApplicableMinutesQuery` ẩn khỏi danh sách, sinh và hồ sơ quá trình; đã ký thì vẫn giữ. Trạng thái: 1 Nháp, 2 Lưu trữ đã ký, 3 Hai bên đã ký.

| API | Việc |
|---|---|
| `GET {id}/minutes` | Danh sách kèm ô nhập tay (`MINUTES_INPUT_FIELDS`) và giá trị hiện tại; người + ngày lưu trữ ký (lô ký áp gần nhất), người + ngày cơ quan nộp ký |
| `PUT minutes/{id}/input` | Lưu ô nhập tay vào `InputJson` (1177 thiếu ô bắt buộc, 1180 ô lạ / quá dài) |
| `POST {id}/minutes/generate?kind=` | Sinh PDF từ mẫu N08 (`MINUTES_TEMPLATE_CODES`), bỏ qua văn bản đã ký |
| `GET minutes/{id}/file?version=` | Link tạm: 1 bản sinh, 2 bản lưu trữ đã ký, 3 bản hai bên đã ký |

- Quyết định ghép một PDF: QĐ + báo cáo xử lý (`BuildApprovedProcessReportData`, ngày lập = ngày trình) + danh sách hồ sơ Đạt + danh sách
  Không đạt (`IFormTemplatePdfExternal.RenderList` / `Merge`).
- Ô bắt buộc là các ô mẫu in bằng `V`. Chưa lưu `InputJson` thì lấy giá trị tự điền. Văn bản đã ký không sửa / sinh lại được (1178).

## Ký số (K02)

- `POST minutes/signing-batch {minutesIds, templateId}` gọi `ISystemSigningService.CreateBatch`, `RefType = SubmissionMinutes`, thư mục
  bản ký `<mã đăng ký>_PheDuyet`. Văn bản phải đã sinh (1181), chưa Hai bên đã ký (1185). Ghi `SigningBatchId` vào văn bản.
- Target `SubmissionMinutesSigningService` chép bản đã ký sang `submission/registration/{id}/minutes/` (xoá lô không mất), sang Lưu trữ
  đã ký, **không** gọi `SaveChanges`, vì runner lưu chung một lần.
- Chỉ nhận bản ký của lô mới nhất (`SigningBatchId`); sinh lại văn bản thì xoá `SigningBatchId`. Bản ký của lô cũ bị từ chối (1186, ghi
  `ApplyError`), không đè bản sinh mới.
- Cơ quan nộp: `GET {id}/agency-minutes` (chỉ văn bản đã ký), `POST minutes/{id}/agency-signed` cho Biên bản giao nhận / trả lại
  (1183 loại khác, 1182 chưa lưu trữ ký). Tệp nhận khi phần đầu trùng từng byte bản lưu trữ đã ký (ký thêm theo kiểu incremental), số chữ ký nhiều hơn, không chữ
  ký nào Không hợp lệ (1184). Đăng ký Trực tuyến chỉ cơ quan nộp tải lên (1101); Trực tiếp thì người có `Approve` / `Receive` tải hộ được. Mức Chưa xác định vẫn nhận. Tải lại thì thay bản trước.

Lưu ý: chữ ký bằng chứng thư thử tự dựng bị chấm Không hợp lệ (Root không được tin), nên kiểm thử nhánh hợp lệ phải cho API tin
Root thử qua biến môi trường `DigitalSignature__Trust__Cas__<n>__*` và đặt tệp `.crt` vào `bin/.../Cert`. Đừng nới điều kiện chặn.

## Trả lại hồ sơ không đạt (TT05 Đ25.4b)

- Kind `SUBMISSION_RETURN_ZIP` (queue `export`, `RefType = Registration`, khoá độc quyền theo đăng ký): nén tệp văn bản của hồ sơ
  Không đạt, mỗi hồ sơ một thư mục mã hồ sơ, ra file tạm trên đĩa rồi lên MinIO, ghi `SubmissionRegistration.ReturnObjectKey`.
- Cơ quan nộp, người có `Approve` hoặc `Receive` tải được (nộp trực tiếp thì viên chức chép ra thiết bị trả cơ quan). `GET {id}/return-zip` trả trạng thái (0 Chưa tạo, 1 Chờ nén, 2 Đang nén, 3 Sẵn sàng tải + link + dung lượng, 4 Lỗi) và số hồ sơ đạt / không đạt. `POST` tạo khi chưa có
  hoặc lỗi; đã có / đang nén thì chỉ trả trạng thái. Không có hồ sơ Không đạt báo 1187.

## Mã lỗi TN-F

1171 chưa Đã trình, 1172 / 1173 thiếu số / ngày quyết định, 1174 thiếu lý do trả về, 1175 trùng mã hồ sơ Đang lưu, 1176 chưa duyệt,
1177 thiếu ô bắt buộc, 1178 văn bản đã ký, 1179 không thấy văn bản, 1180 ô không hợp lệ, 1181 chưa sinh, 1182–1186 ký số (mục trên),
1187 không có hồ sơ Không đạt.

> **Tiếp:** [10-4-thu-nop-ho-so-qua-trinh.md](10-4-thu-nop-ho-so-qua-trinh.md) — hồ sơ quá trình, báo cáo QLNN, nguồn nộp đến hạn và job nhắc.
