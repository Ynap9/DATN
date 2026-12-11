# Giải phóng kho và trạng thái Lưu trữ

> Xoá PDF gốc trên MinIO của văn bản đã ký ở dự án Đã xong, giữ bản ký làm bản duy nhất, dự án chuyển Lưu trữ (`ARCHIVED = 6`). Cập nhật 2026-12-11.

## Vì sao

Dự án Đã xong đã ký số đủ thì PDF gốc và bản ký nằm song song trên kho, gấp đôi dung lượng. Bản ký là bản có giá trị pháp lý nên
giữ nó và xoá bản gốc. Đây là thao tác **không hoàn tác** (file đã xoá không lấy lại) nên chỉ Admin chạy, FE bắt gõ tên dự án để xác nhận.

## Quyết định đã chốt

| Điểm | Chốt |
|---|---|
| File dùng chung | File của dự án là duy nhất, không dùng chung với dự án khác: chỉ xét văn bản **trong dự án** |
| Mở lại | Lưu trữ **không mở lại**. `PUT` dự án đổi `status` khỏi `6` → `342` "Dự án đã lưu trữ, không đổi trạng thái được". Gửi lại `status = 6` để sửa tên / ngày thì được |
| Vào Lưu trữ | Chỉ qua tác vụ giải phóng kho (`Project.Archive`, chỉ từ `DONE`). `PUT` chọn tay `status = 6` → `373` |
| Ai thấy dự án Lưu trữ | **Chỉ Admin** (gồm SuperAdmin). Dự án đã thanh toán xong cho nhân viên nên người khác **không thấy ở đâu cả**: danh sách / dropdown / chi tiết, văn bản, vận hành, tiền công, trang chủ, phiếu, tác vụ nền, thông báo cũ. Gọi thẳng API theo id → `303` như dự án không tồn tại |
| Quyền ở dự án Lưu trữ | Người có vai Admin (gồm SuperAdmin) được coi như SuperAdmin ở mọi kiểm trạng thái; `371` chỉ còn là chốt chặn phía sau (người khác đã nhận `303` từ trước) |
| Chấm mẫu | Bốc / chấm mẫu bị chặn với **mọi người**, kể cả Admin (`EnsureSampleReviewable` → `371`) |
| Dung lượng | Không tính ở bước xem trước; tác vụ đọc dung lượng từng object trước khi xoá, cộng vào kết quả |

## Trạng thái Lưu trữ đi qua đâu

| Chỗ | Hành vi |
|---|---|
| `ProjectConst.STATUSES` | Có `ARCHIVED`; **không** có trong `DEADLINE_STATUSES`, `NEW_FIELD_STATUSES`, `SIGNABLE_STATUSES`, `MEMBER_OPEN_STATUSES` (job hạn bỏ qua, không ký thêm) |
| `Project.EnsureEditable(isSuperAdmin, isAdmin)`, `EnsureImportable(isAdmin)`, `EnsureAiOcrRunnable(isAdmin)`, `EnsureDocumentTypesChangeable(.., isAdmin)` | `ARCHIVED` mà không phải Admin → `371`; nhánh `DONE` / `ACCEPTING` / `EXPIRED` giữ nguyên |
| Kiểm / QA / Xoá văn bản, import, OCR, huỷ phiếu QA | Truyền `isAdmin` của người thao tác (tác vụ nền: người tạo tác vụ). Xoá văn bản đã kiểm (vốn chỉ SuperAdmin): dự án Lưu trữ thì Admin cũng được |
| Thành viên / chia phiếu (`ProjectMemberDomainService.EnsureCanManageAsync`) | Lưu trữ: Admin qua, người khác → `303`. `DONE` / `EXPIRED` vẫn chặn cả Admin |
| Biên bản nghiệm thu | Xuất được (chỉ Admin), dòng "Trạng thái: Lưu trữ" |
| Trang chủ / Chi phí / Tiền công | Admin: đếm như `DONE` (`COST_PROJECT_STATUSES` có `ARCHIVED`). Người khác: bỏ hẳn dự án Lưu trữ |

## Chỗ ẩn dự án Lưu trữ với người không phải Admin

| Chỗ | Cách ẩn |
|---|---|
| `ProjectDomainService.EnsureViewableAsync`, `EnsurePairViewableAsync`, `EnsureCanAcceptAsync` | `303` trước khi xét thành viên |
| `AssignmentDomainService.ResolveRestrictedUserIdAsync` (mọi API văn bản, file, phiếu của văn bản) | `303` |
| `ProjectMemberDomainService.EnsureCanManageAsync` (thành viên, chia phiếu, phân QA) | `303` |
| `WageService` tiền công theo dự án | `303` |
| `ProjectQuery.GetList`, `GetProjectDropDown`, `FindPaging` (cặp) | Lọc `Status != ARCHIVED` |
| `DocumentTypeQuery` (dropdown / paging / số dự án), `DocumentTypeRepository.IsAssignedToUserAsync` | Chỉ tính cặp của dự án không Lưu trữ |
| `DashboardQuery.FindLeaderPairs`, `FindMemberProjectIds`, `FindPairDataMembers`, `FindStaffPairs` (phạm vi cặp trang chủ Nhập liệu / QA), `FindHeldReturned`, `FindQaWaiting`, `FindOldestOpenQaBatchDate` | Bỏ dự án Lưu trữ |
| `AssignmentQuery.FindMyAssignments` (Phiếu của tôi), `QaAssignmentQuery.FindTicketPaging`, `QaAssignmentDomainService.EnsureVisibleTicketAsync` | Bỏ / `303` phiếu của dự án Lưu trữ |
| `BackgroundTaskQuery` (Leader) | Bỏ tác vụ của dự án Lưu trữ |
| Thông báo: `NotificationScopeExtension.VisibleToReceiver` ở danh sách, số chưa đọc, đọc theo id | Ẩn tin gắn dự án Lưu trữ khi người nhận không có vai Admin / SuperAdmin |
| Ký số (`SigningSourceQuery`) | Sẵn không có Lưu trữ (`SIGNABLE_STATUSES`) |

Lưu ý: thêm API mới nhận `projectId` mà không đi qua một trong các hàm gác trên thì phải tự chặn Lưu trữ cho người không phải
Admin, nếu không Leader / Data / QA cũ vẫn gọi thẳng được theo id.

## API

| Chức năng | Route (`api/construction/project`) | Quyền |
|---|---|---|
| Xem trước | `GET {id:int}/storage-release/preview` | `Function.Construction.Project.Update` |
| Bắt đầu (`{ requestId }` → `{ backgroundTaskId }`) | `POST {id:int}/storage-release` | `Function.Construction.Project.Update` |

Cả hai kiểm `ProjectDomainService.EnsureCanReleaseStorage(isAdmin)` (không phải Admin → `400` "Chỉ Admin được giải phóng kho") rồi
`Project.EnsureStorageReleasable()` (không phải `DONE` → `370`). Bắt đầu: tạo tác vụ `PROJECT_STORAGE_RELEASE`, queue `default`, khoá
`PROJECT_STORAGE_RELEASE:{projectId}` (đang chạy → `212`), audit "Bắt đầu giải phóng kho dự án".

Xem trước đếm theo **link** (`FileUrlS3Object`, nhiều văn bản cùng link = 1 file), văn bản chưa xoá mềm:

| Trường | Nghĩa |
|---|---|
| `signedDocuments` / `unsignedDocuments` | Văn bản đã có bản ký / chưa ký (giữ nguyên) |
| `releasableFiles` | Link sẽ xoá file gốc: mọi văn bản cùng link đã ký, link trỏ về kho hệ thống |
| `alreadyReleasedFiles` | Link đã đánh dấu giải phóng |
| `externalLinkDocuments` | Văn bản đã ký có link ngoài kho, bỏ qua |
| `sharedFiles` | Link còn văn bản chưa ký trong dự án, bỏ qua |
| `runningBackgroundTaskId` | Tác vụ giải phóng đang giữ khoá, hoặc `null` |

## Tác vụ nền

`ProjectStorageReleaseService.RunFromJob` (handler `ProjectStorageReleaseBackgroundTaskHandler`):

1. Kiểm lại Admin (người tạo tác vụ) + `DONE`.
2. Phân loại từng link bằng `ProjectDomainService.ClassifyStorageLink` (chưa ký / đã giải phóng / ngoài kho / dùng chung / xoá được).
3. Mỗi link xoá được: đọc lại trạng thái link ngay trước khi xoá (lô ký có thể vừa bị xoá), `TryGetSizeAsync`, `DeleteAsync`,
   rồi `MarkSourceReleasedByFileUrlAsync` đặt `Submission.SourceReleasedDate`. Báo tiến độ mỗi 100 link "Đã giải phóng x/n file · bỏ qua y".
4. Xong mọi link: khoá dòng `Project`, `Archive`, audit "Giải phóng kho dự án {tên}: x file, y byte".

`ResultJson` = `{ releasedFiles, releasedBytes, skippedExternal, skippedShared, skippedUnsigned }` (đếm theo link).
Chạy lại an toàn: link đã đánh dấu bị bỏ, object đã mất thì xoá không lỗi. Lỗi giữa chừng → tác vụ Lỗi, dự án giữ `DONE`, chạy lại làm tiếp.

Thông báo `PROJECT_STORAGE_RELEASE_DONE` "Giải phóng kho xong" / `_FAILED` "Giải phóng kho không thành công" ([37](37-thong-bao.md)). Tên tác vụ "Giải phóng kho dự án".

Lưu ý: câu thông báo xong **không có số file** vì khung tác vụ nền không đưa kết quả vào câu thông báo; số liệu xem ở chi tiết tác vụ.
Đừng thêm bằng cách đọc lại ResultJson trong `BuildFinishedNotifyRequest`: hàm đó dùng chung cho watchdog.

Lưu ý: `S3FileStorageExternal.DeleteAsync` nuốt lỗi kho (chỉ ghi log), nên một link có thể bị đánh dấu dù object chưa xoá được.
Không mất dữ liệu (bản gốc còn), chỉ chưa thu hồi dung lượng.

Lưu ý: tác vụ có thể chết giữa chừng với mã `210` vì `TryGetSizeAsync` gặp 403 lúc có lúc không từ Cloudflare đứng trước MinIO
(HEAD có ký khoá nên không phải do policy bucket; `ExistsAsync` có hỏi lại, hàm này chưa). Trước mắt bấm chạy lại, tác vụ làm tiếp phần còn.
Gốc: xem Security → Events của Cloudflare để bỏ luật chặn HEAD có `AWS4-HMAC-SHA256`. Không mở bucket công khai, không đổi `S3:Url` (tiền tố nhận link kho).

## Đọc file sau khi mất bản gốc

| Đường | Hành vi |
|---|---|
| `proxy-file` (`SubmissionFileService.OpenPdf`) | Văn bản qua luật xem có `SourceReleasedDate` → trả bản ký (`SignedObjectKey`) |
| Đọc thử OCR (`AiOcrService.ExtractSubmission`) | Đọc bản ký. OCR cả dự án vốn bỏ văn bản đã ký |
| Ký lại (`SigningSourceService.ReadPdf`) | `400` "File gốc đã giải phóng, giữ bản ký cũ", lô bỏ qua văn bản đó |
| Xoá lô ký (`SigningBatchService.Delete`) | `ISigningSourceService.EnsureBatchDeletable`: lô có văn bản đã giải phóng, hoặc dự án của lô đang giải phóng → `372` |
| Chi tiết văn bản | `ViewSubmissionDetailDto.SourceReleasedDate` (cả `GET {id}/qa` qua `FindQaById`) để FE ghi chú "đang xem bản ký" |
| Xuất Excel / Sheet | Cột "Đường dẫn" giữ link gốc |

## Mã lỗi

| Mã | Hằng | Khi |
|---|---|---|
| `370` | `ConstructionErrorProjectNotReleasable` | Giải phóng kho dự án không phải Đã xong |
| `371` | `ConstructionErrorProjectArchivedNotEditable` | Dự án Lưu trữ, người không phải Admin thao tác; bốc / chấm mẫu (mọi người) |
| `372` | `ConstructionErrorSigningBatchSourceReleased` | Xoá lô ký có văn bản đã giải phóng / dự án đang giải phóng |
| `373` | `ConstructionErrorProjectArchivedManual` | `PUT` dự án chọn tay Lưu trữ |

## Dữ liệu

Cột `construction.Submission.SourceReleasedDate datetime2 NULL` (null = file gốc còn), migration `Add_Submission_SourceReleasedDate`, không index.
Hằng ở `ProjectStorageReleaseConst`; Kind / tên tác vụ ở `BackgroundTaskConst`.
