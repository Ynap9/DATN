# Module Hủy tài liệu (`Module/Disposal`): danh mục hết giá trị

> **Phần 11/11** · trước: [10-module-thu-nop.md](10-module-thu-nop.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-21 (KHO-GT-B giữ lại, cảnh báo, đề nghị huỷ).

Danh mục tài liệu lưu trữ số hết giá trị (TT05 Đ48): gom hồ sơ trùng lặp (từ quyết trùng) và hồ sơ / tài liệu hết thời hạn lưu trữ
(từ quét hằng năm). Đề nghị, thẩm định, quyết định và thực hiện huỷ (TT05 Đ50): [11-2-huy-de-nghi.md](11-2-huy-de-nghi.md).

## Bảng `huy.DisposalListItem`

| Cột | Ghi chú |
|---|---|
| `ListYear` | Năm danh mục = năm đưa vào |
| `DossierId`, `DocumentId` | `DocumentId` null là cả hồ sơ; Id thuần, không FK |
| `Reason` | 1 Trùng lặp · 2 Hết thời hạn lưu trữ |
| `ReasonText` | Câu lý do huỷ in ra danh mục, dựng lúc đưa vào |
| `Note` | Ghi chú (TT05 Đ48.5); dòng cả hồ sơ có `PaperFileCode` thì điền sẵn "Có tài liệu giấy: <mã>" |
| `Status` | 1 Xem xét hủy · 2 Đã gia hạn · 3 Đã huỷ · 4 Giữ lại |
| `HandledBy`, `HandledDate`, `HandleNote` | Người, ngày, lý do gia hạn / giữ lại hoặc số quyết định huỷ |

Unique có lọc `IX_DisposalListItem_Open` trên (`DossierId`, `DocumentId`) với `[Status] = 1 AND [Deleted] = 0`: một hồ sơ / tài liệu chỉ
một dòng Xem xét hủy đang mở. SQL Server coi các NULL là bằng nhau trong unique index nên (hồ sơ, NULL) cũng chỉ một dòng.

## `DisposalListService`

| Hàm | Việc |
|---|---|
| `AddForDuplicate` | Gọi từ `ArchiveDossierService.Decide` nhánh Thay thế, ngay sau khi hồ sơ cũ sang Xem xét hủy; không `SaveChanges`, lưu cùng lần quyết. "Trùng lặp với hồ sơ <mã> tiếp nhận ngày <ngày tạo lần nộp của hồ sơ mới>" |
| `ScanExpired` | Job năm `DisposalScanJob` (`BackgroundJob:Jobs:DisposalScan`, mặc định `0 1 1 1 *`) và nút Quét ngay cùng một hàm, xem dưới |
| `FindListPaging` | Bảng phẳng một năm, lọc lý do / trạng thái / từ khoá (mã hồ sơ, tiêu đề, mã tài liệu); dòng tài liệu xếp sau hồ sơ chứa nó; `CustomData.LastScanDate` = lần quét gần nhất (đọc nhật ký `ACTION_DISPOSAL_LIST_SCAN`); dòng Xem xét hủy kèm `ProposalId`, `ProposalCode` của đề nghị chưa xong đang giữ nó |
| `UpdateNote` | Chỉ dòng Xem xét hủy, tối đa 1000 ký tự |
| `FindExtendForm`, `ExtendItem` | Gia hạn, xem dưới |
| `Retain`, `RetainByAppraisal` | Giữ lại, xem dưới |
| `FindWarnings`, `FindItemViews` | Cảnh báo và dòng hiển thị, dùng chung với đề nghị huỷ |
| `ExportList` | DOCX mẫu DM_HETGT, xem dưới |

Quét (`ScanExpired`), mỗi hồ sơ một `SaveChanges`, chạy lại không đưa trùng:

1. Hồ sơ Đang lưu có `ExpiryYear` ≤ năm nay − 1 → Xem xét hủy, dòng cả hồ sơ lý do 2 "Hết thời hạn lưu trữ <tên thời hạn> (hết năm …)", PREMIS
   `appraisal`. Không gỡ liên kết hồ sơ gốc như nhánh trùng (hồ sơ còn có thể được gia hạn về Đang lưu).
2. Hồ sơ Xem xét hủy chưa có dòng mở (trùng lặp có từ trước khi có danh mục) → bù dòng lý do 1; hồ sơ thay thế tìm theo `DuplicateOfId` +
   Thay thế, không có thì hồ sơ Đang lưu cùng mã.
3. Văn bản của hồ sơ Đang lưu có thời hạn riêng 02–06 mà năm ban hành (`DateValue` của `issuedDate`) + số năm ≤ năm nay − 1 → dòng tài liệu,
   không đổi trạng thái văn bản / hồ sơ.
4. Ghi một dòng nhật ký `ACTION_DISPOSAL_LIST_SCAN`; có hồ sơ / tài liệu hết hạn mới thì báo người có `Function.Huy.DisposalList.Update`
   (`TYPE_DISPOSAL_LIST_SCANNED`, `RefId` = năm danh mục, không gửi người bấm).

Giữ lại chỉ hiệu lực cho danh mục năm đó: quét lại cùng năm bỏ qua dòng đã Giữ lại; năm sau đưa lại, câu lý do kèm "Đã giữ lại năm …".

Lưu ý: gia hạn hồ sơ không đổi thời hạn riêng của văn bản bên trong, nên văn bản có thời hạn ngắn đã hết hạn sẽ vào danh mục ở lần quét sau
(bước 3). Đây là đúng chữ luật quét, không phải lỗi.

Gia hạn = đánh giá lại (NĐ 113 Đ18), chỉ dòng lý do 2 còn Xem xét hủy, lý do bắt buộc:

- Thời hạn mới phải dài hơn hiện tại theo `MAINTENANCE_ORDER` (`4408`), năm hết hạn mới (năm kết thúc hồ sơ / năm ban hành văn bản + số
  năm) phải > năm nay (`4405`); 01 Vĩnh viễn luôn qua. Dòng tài liệu chỉ cho chọn thời hạn không dài hơn hồ sơ.
- Hồ sơ: có hồ sơ khác Đang lưu cùng mã thì `4406`. Đặt `Status` Đang lưu trên entity đang theo dõi rồi gọi `ArchiveEditService.UpdateDossier`
  (lý do "Gia hạn (đánh giá lại): …"): một `SaveChanges` gồm dòng danh mục, hồ sơ, lịch sử sửa, PREMIS, `AipOutdated`. Lỗi kiểm của
  `UpdateDossier` (thiếu trường bắt buộc) thì không lưu gì. Hộp gia hạn nhận giá trị cho trường bắt buộc đang trống (không sửa trường khác).
- Tài liệu: gọi `ArchiveEditService.UpdateDocument` đổi `maintenance`; văn bản thiếu trường TT05 bắt buộc thì bị từ chối theo luật sửa văn bản
  (hộp gia hạn tài liệu không có ô điền: liệt kê trường thiếu và khoá nút, sửa văn bản trước). Gia hạn hồ sơ không kéo theo văn bản.

Giữ lại (NĐ 113 Đ20.3), không đổi thời hạn, lý do bắt buộc: dòng → Giữ lại, hồ sơ của dòng cả hồ sơ về Đang lưu, một dòng `ArchiveEditLog`
loại Giữ lại (không khôi phục được), PREMIS `appraisal`, nhật ký. Hai đường vào:

- `Retain`: viên chức bấm ở danh mục, chỉ dòng hết hạn (`4432` với dòng trùng lặp), còn hồ sơ Đang lưu cùng mã thì `4406`.
- `RetainByAppraisal`: dòng cơ quan quản lý nhà nước không đồng ý huỷ. Hồ sơ trùng lặp, hoặc mã đang có hồ sơ khác Đang lưu, thì vẫn
  Xem xét hủy và năm sau quét đưa lại. Ghi thẳng trạng thái, đừng đổi sang `UpdateDossier`: hàm đó từ chối lần lưu không đổi trường nào.

Dòng đang ở đề nghị huỷ chưa xong thì không gia hạn / giữ lại riêng (`4431`). Cảnh báo tính lúc đọc, không lưu: tài liệu thuộc hồ sơ Đang
lưu chưa hết hạn; tệp là bản gốc mà hồ sơ Đang lưu khác cùng dùng.

Kết xuất (TT05 Đ48.4a): chỉ dòng Xem xét hủy của năm chọn; bảng hồ sơ 8 cột, bảng tài liệu 7 cột ("Tên loại và trích yếu" = tên loại theo
bảng mã + trích yếu). Tài liệu của hồ sơ đã có dòng cả hồ sơ không in riêng. Số ký hiệu và địa danh nhập ở hộp kết xuất (bắt buộc, tối đa
100 ký tự), không lưu; ngày lập là ngày kết xuất.

## API `api/v1/disposal/list` (swagger "disposal")

| Route | Quyền |
|---|---|
| `GET` (phân trang), `GET years`, `GET file` (DOCX) | `Function.Huy.DisposalList.View` |
| `POST scan`, `PUT {id}/note`, `GET {id}/extend`, `POST {id}/extend`, `POST {id}/retain` | `Function.Huy.DisposalList.Update` |

Quyền mặc định: Viên chức lưu trữ View + Update; Lãnh đạo lưu trữ View (xem, kết xuất). Cha là `Menu.Huy.DisposalList` dưới `Menu.Huy`.

Mã lỗi: 4401 không thấy dòng, 4402 đã có dòng mở, 4403 dòng không còn Xem xét hủy, 4404 dòng trùng lặp không gia hạn, 4405 thời hạn mới
không còn hiệu lực sau năm nay, 4406 có hồ sơ Đang lưu cùng mã, 4407 thiếu lý do, 4408 thời hạn mới không dài hơn, 4409 thiếu số ký hiệu /
địa danh khi kết xuất, 4431 dòng đang ở đề nghị huỷ chưa xong, 4432 dòng trùng lặp không giữ lại.

> **Tiếp:** [11-2-huy-de-nghi.md](11-2-huy-de-nghi.md) — đề nghị huỷ, thẩm định, quyết định, thực hiện huỷ.
