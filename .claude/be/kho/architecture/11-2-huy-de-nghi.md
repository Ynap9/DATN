# Hủy tài liệu (tiếp): đề nghị, thẩm định, quyết định, thực hiện huỷ

> **Phần 11-2** · trước: [11-module-huy.md](11-module-huy.md) · tiếp: [12-module-doc-gia.md](12-module-doc-gia.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-22 (KHO-GT-B).

TT05 Đ50, NĐ 113 Đ20.3: viên chức lập đề nghị từ danh mục, cơ quan quản lý nhà nước (QLNN) thẩm định từng dòng, lãnh đạo nhập quyết định
ban hành ngoài hệ thống, viên chức gõ lại mã đề nghị để huỷ. Dòng dữ liệu giữ vĩnh viễn để lưu vết, chỉ tệp bị xoá.

## Bảng (`huy`)

| Bảng | Ghi chú |
|---|---|
| `DisposalProposal` | `Code` HUY-<năm>-<số>, `ListYear`, `Status`, người / ngày từng bước, ý kiến chung, quyết định (`DecisionNo`, `DecisionDate`, `DecisionSigner`, `DecisionObjectKey`), `BackgroundTaskId` |
| `DisposalProposalItem` | `ListItemId`, `DossierId`, `DocumentId` (null là cả hồ sơ), `WarningAcknowledged`, `AppraisalResult` 1 Đồng ý / 2 Không đồng ý, `AppraisalNote`, `ExecuteStatus` 1 Đã huỷ / 2 Lỗi, `ExecuteError` |

Trạng thái: 1 Nháp → 2 Chờ thẩm định → 3 Đã thẩm định → 4 Đã quyết định → 5 Đang huỷ → 6 Đã huỷ xong; 7 Trả lại sửa rồi gửi lại được.

## `DisposalProposalService`

- `Create` / `Update` / `Submit`: dòng phải cùng năm danh mục, còn Xem xét hủy, không ở đề nghị khác chưa xong, có cảnh báo thì đã tích xem. Lúc
  gửi kiểm lại. Khoá `ITEM_LOCK_SQL` (applock) để hai người không lấy cùng dòng, không trùng mã; các bước đổi trạng thái khoá dòng đề nghị.
- `Submit` báo người vai trò QLNN (`DISPOSAL_PROPOSAL_SUBMITTED`); các bước khác không có thông báo riêng.
- `Appraise`: đủ ý kiến mọi dòng và ý kiến chung; dòng Không đồng ý phải có lý do và Giữ lại ngay. Tài liệu Không đồng ý mà hồ sơ chứa nó
  Đồng ý thì `4441`. Kết xuất DOCX mẫu `KQ_THAMDINH`, dựng mỗi lần tải.
- `Decide`: số, ngày (không sau hôm nay), người ký, tệp PDF; mọi dòng Không đồng ý thì không nhập được quyết định.
- `FindById` trả kèm `IsTaskRunning`, `TaskProgress`, `TaskProgressText` của tác vụ huỷ gần nhất, để người có quyền xem đề nghị theo dõi được tiến độ.
- Lịch sử đọc AuditLog theo hành động và tiền tố "<mã>: ". Bẫy: câu nhật ký mới của đề nghị phải mở đầu bằng "{0}: ", thiếu thì mất khỏi lịch sử.

## `DisposalExecutionService`

`Execute` kiểm mã gõ lại, từ chối khi đang sao lưu (`2452`) hoặc còn lượt sao lưu giữ tệp mà chưa cấu hình bộ thứ hai (`2453`), rồi tạo tác vụ
`DISPOSAL_EXECUTE`. Khoá độc quyền dùng chung `BACKUP_RESTORE` với phục hồi: hai việc chạy cùng lúc có thể chép lại tệp vừa huỷ hoặc ghi đè
manifest của nhau. Mỗi dòng Đồng ý, hồ sơ trước tài liệu lẻ:

1. Xoá ở kho chính: tệp hiện hành và mọi `ArchiveDocumentVersion`, mọi bản AIP `archive/aip/{id}/`, ZIP gói nộp khi mọi hồ sơ của gói đã huỷ /
   không tiếp nhận (`AccessionPackage.ObjectKey` thành rỗng). Tệp văn bản khác còn dùng thì giữ. Hỏi lại kho, còn tệp thì dòng lỗi.
   Gồm cả bản ký lại / bản đã ký trong lô (`SigningBatchFile.SignedObjectKey` qua `SystemSigningItem` của văn bản) và tệp của bản sao đã cấp
   (`UsageCopy` còn tệp: `ObjectKey`, `SignedObjectKey`, `PackageObjectKey`); bản sao thành Đã xoá tệp, giữ ghi chú bản giấy.
2. Giữ tệp ở lượt sao lưu mới nhất có tệp đó để phục hồi khi cần, xoá ở các lượt cũ hơn và gỡ tên khỏi manifest
   (`BackupService.RemoveObjectsExceptLatestAsync`). Số tệp giữ ghi vào PREMIS `deletion`.
   Chữ từng trang (`DocumentPageText`) xoá cứng cùng lúc với tệp (`SearchIndexService.RemoveDestroyedDocuments`).
3. Một `SaveChanges`: hồ sơ → Đã hủy, hoặc văn bản xoá mềm và trừ `TotalDoc`, `NumberOfPage`; dòng danh mục → Đã huỷ; gỡ liên kết hồ sơ gốc;
   PREMIS `deletion`; kết quả dòng.

Tệp xoá trước, dữ liệu lưu sau: đứt giữa chừng thì dòng chưa tính là huỷ, chạy lại xoá nốt được. Đừng đảo thứ tự. Lỗi một dòng không chặn
dòng khác; còn dòng lỗi thì đề nghị ở Đang huỷ, bấm lại chỉ chạy dòng chưa huỷ. Hồ sơ Đang lưu có tài liệu bị huỷ được dựng lại AIP; dựng lỗi
thì còn cờ `AipOutdated` để cập nhật sau. `ExecutionNotes` của chi tiết đề nghị nêu phần còn bản sao: `.bak`, ZIP gói còn giữ, AIP chưa dựng lại.

Hồ sơ Đã hủy còn đặc tả, danh sách văn bản, lịch sử. Mọi đường mở tệp gọi `ArchiveQueryHelper.EnsureNotDestroyed` (`4452`): PDF, AIP, phiên bản
cũ, màn sửa văn bản, dựng AIP, phục hồi theo hồ sơ, nhận bản ký của lô ký xong muộn. Thêm đường mở tệp mới thì phải gọi hàm này.

Kiểm toàn vẹn và kiểm chữ ký lấy danh sách từ đầu lượt nên bỏ qua hồ sơ / tài liệu bị huỷ giữa lượt, không báo thiếu tệp. Lượt mới quét danh
sách trước rồi đọc tệp sau cũng phải kiểm lại trạng thái như vậy.

## Phần chưa xoá được

Lưu ý: bản sao lưu CSDL `.bak` không sửa được, còn đặc tả và chữ từng trang của tài liệu đã huỷ. Hết theo chu kỳ giữ, riêng bản đầy đủ
3 năm không tự xoá. Chấp nhận và nêu ở `ExecutionNotes`.
Lưu ý: trang của văn bản đã huỷ được gỡ khỏi OpenSearch ngay trong hàm trên. Máy chủ tìm kiếm hỏng thì việc huỷ vẫn xong, tác vụ hàng đợi gỡ sau.
Lưu ý: bản đã ký trong lô ký số (`SigningBatchFile.SignedObjectKey`) chưa bị xoá, còn ở kho chính và bộ sao lưu.
Lưu ý: bản cấp cho độc giả (`usage/copy/`) không thuộc bước huỷ, xoá theo hạn riêng, xem [14-module-ban-cap.md](14-module-ban-cap.md).

## API `api/v1/disposal/proposal`

| Route | Quyền `Function.Huy.Disposal.` |
|---|---|
| `GET` (phân trang), `GET {id}`, `GET {id}/appraisal-file`, `GET {id}/decision-file` | `View` |
| `POST`, `PUT {id}`, `POST {id}/submit` | `Propose` |
| `POST {id}/return`, `POST {id}/appraise` | `Appraise` |
| `POST {id}/decide` (multipart) | `Decide` |
| `POST {id}/execute` (`confirmCode`, `requestId`), trả id tác vụ nền | `Execute` |

Mã lỗi: 4433–4437 đề nghị / dòng chọn, 4438–4441 thẩm định, 4442–4446 quyết định, 4447 chưa có kết quả thẩm định, 4448 chưa quyết định hoặc đã
huỷ xong, 4449 mã gõ lại sai, 4450 đang dựng AIP, 4451 chưa xoá được tệp, 4452 hồ sơ đã huỷ.

> **Tiếp:** [12-module-doc-gia.md](12-module-doc-gia.md) — đăng ký độc giả.
