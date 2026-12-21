# Module sử dụng: phiếu yêu cầu đọc / sao

> **Phần 13** · trước: [12-module-doc-gia.md](12-module-doc-gia.md) · liên quan: [09-module-su-dung.md](09-module-su-dung.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-20 (KHO-KT-D).

Độc giả lập phiếu đọc (theo hồ sơ) hoặc phiếu sao (theo văn bản). Lưu trữ cho ý kiến và trả kết quả **từng dòng** (TT05 Đ35–39,
TT06 Đ21–25, mẫu TT06 PL VII). Bảng `sudung.UsageRequest` + `UsageRequestItem`, service `UsageRequestService`, route
`api/v1/usage/request`, hằng `UsageRequestConst`. Phiếu cung cấp thông tin (`Kind` 3) dùng chung bảng nhưng có luồng riêng ở [15](15-module-cung-cap-thong-tin.md); tạo / xét ở đây báo `3146`.

## Luồng

| Bước | Ai (key) | Việc |
|---|---|---|
| Lập phiếu `POST` (multipart, `items[i].dossierId` / `.documentId`…) | Độc giả `Request.Create` | Giỏ ở FE, gửi là tạo phiếu Chờ xét. Phải có đăng ký độc giả Đã duyệt (`3122`) |
| `POST {id}/review` | Viên chức `Request.Review` | Đồng ý / Từ chối (bắt lý do) từng dòng. Ý kiến đầu tiên chuyển phiếu sang Đang xét |
| `POST {id}/submit-state` | Viên chức | Trình QLNN các dòng chế độ 02 đã có ý kiến đồng ý |
| `POST {id}/state-review` | QLNN `Request.StateApprove` | Ý kiến từng dòng, hoặc `generalAgree` áp mọi dòng đang trình (TT05 Đ36.2b) |
| `POST {id}/submit-batch` | Viên chức | Trình Lãnh đạo một **đợt**: mọi dòng đã có ý kiến cuối, chưa duyệt |
| `POST {id}/approve-batch` / `return-batch` | Lãnh đạo `Request.Approve` | Duyệt (được đổi dòng Đồng ý → Từ chối kèm lý do) hoặc trả lại (bắt lý do) |
| `POST {id}/cancel` | Độc giả | Chỉ khi phiếu còn Chờ xét |
| `POST {id}/confirm-paid` | Viên chức | Tuỳ chọn, không chặn bước nào (L2-7, không tính phí) |

Đọc: `GET` (viên chức / Lãnh đạo; lọc trạng thái, loại, `isOverdue`, `waitingApproval`), `GET my` (độc giả), `GET state` (QLNN,
`pending`), `GET {id}`, `GET {id}/evidence-url`.

## Trạng thái

- **Phiếu:** 1 Chờ xét → 2 Đang xét → 3 Đã trả kết quả (có ít nhất một dòng được duyệt) hoặc 4 Từ chối. 5 Độc giả huỷ.
- **Dòng:** 1 Chờ xét, 2 Đồng ý, 3 Từ chối, 4 Trình QLNN, 5 QLNN đồng ý, 6 QLNN từ chối.
- Dòng có `ApprovedDate` là đã có kết quả cuối. Được cấp = trạng thái 2 hoặc 5 (`ITEM_GRANTED_STATUSES`). KT-E đọc đúng điều kiện này.
- Dòng có điều kiện (theo `ModeSnapshot` = 02, chụp lúc lập phiếu) mà viên chức bấm Đồng ý thì **vẫn ở 1**, chỉ ghi ý kiến; phải
  trình QLNN mới đi tiếp. Viên chức vẫn được Từ chối thẳng.
- Ý kiến không đồng ý của QLNN cũng là `RejectReason`, tức lý do trả cho độc giả.

## Luật đáng nhớ

- **Lập phiếu, theo thứ tự kiểm:**
  - hồ sơ Mật (`3128`, kiểm trước để báo đúng lý do);
  - hồ sơ ngoài phạm vi độc giả thấy được, gồm cả hồ sơ không tồn tại (`3127`). Bước này gọi `ArchiveSearchService.FindVisibleDossierIds`,
    dùng chung bộ lọc với trang tra cứu;
  - quá `REQUEST_MAX_DOSSIERS` hồ sơ (`3126`); phiếu sao đếm số hồ sơ chứa các văn bản.
- **Phiếu sao:** từ trang – đến trang phải đủ cặp hoặc bỏ trống cả hai. Nếu văn bản có khai `numberOfPage` thì đến trang không được vượt.
- **Hạn xét** = ngày nhận + số ngày làm việc lớn nhất của các dòng: `REVIEW_PUBLIC` (đọc), `REVIEW_COPY` (sao), `REVIEW_CONDITIONAL`
  (chế độ 02).
- **Mã phiếu** `YC-<năm>-<4 số>`, cấp trong transaction có `sp_getapplock` (`CREATE_LOCK_SQL`). Đã thử 6 phiếu gửi cùng lúc: không trùng mã.
- **Mọi thao tác ghi trên một phiếu** khoá theo phiếu (`REQUEST_LOCK_SQL`, resource `sudung.UsageRequest.<id>`). Nhờ vậy xét, trình,
  duyệt không chen nhau.
- **Mỗi lúc chỉ một đợt chờ Lãnh đạo** (`3142`). Trình đợt bị chặn khi còn dòng ở trạng thái 1 (`3140`), kể cả dòng có điều kiện chưa
  trình QLNN. Dòng đang ở QLNN thì đi đợt sau.
- **Trả lại đợt:** các dòng ra khỏi đợt (`BatchNo = null`) nhưng giữ ý kiến. Lý do ghi vào lịch sử. Trình lại thì vẫn là số đợt cũ,
  vì đợt đó chưa trả kết quả.
- **Duyệt đợt** ghi `ApprovedBy` / `ApprovedDate` cho cả đợt. Phiếu đọc có dòng được duyệt thì
  `ReadUntil` = ngày duyệt + `READING_COPY_DURATION`; đợt sau đặt lại hạn này.
- **Lịch sử:** mỗi lần đổi trạng thái phiếu, và mỗi lần trình QLNN / QLNN cho ý kiến / trình, duyệt, trả lại đợt / xác nhận thu, ghi một
  dòng `SubmissionStatusHistory` với `RefType "UsageRequest"`. Các sự kiện không đổi trạng thái ghi `FromStatus` = `ToStatus`, kèm ghi chú.
- **Ai xem được phiếu:**
  - viên chức / Lãnh đạo: mọi phiếu;
  - QLNN: chỉ phiếu có dòng đã trình;
  - độc giả: chỉ phiếu của mình.

  Không được xem thì báo `3121` như không tồn tại.
- **Độc giả chỉ thấy kết quả đã duyệt.** Dòng chưa duyệt hiện Chờ xét. Ý kiến nội bộ, người xét, số đợt, ghi chú lịch sử đều bị ẩn,
  lịch sử chỉ còn các lần đổi trạng thái phiếu (`MaskForReader`). Lỗi `3127` / `3128` lúc lập phiếu chỉ nhắc lại Id độc giả gửi lên,
  không trả `FileCode` của hồ sơ độc giả không được thấy.

| Thông báo | Tới |
|---|---|
| `USAGE_REQUEST_SUBMITTED` | Người có `Request.Review` + SuperAdmin |
| `USAGE_REQUEST_STATE_SUBMITTED` | Người có `Request.StateApprove` |
| `USAGE_REQUEST_STATE_REVIEWED`, `_BATCH_RETURNED` | Người có `Request.Review` |
| `USAGE_REQUEST_BATCH_SUBMITTED` | Người có `Request.Approve` |
| `USAGE_REQUEST_STATUS` (sang Đang xét), `_RESULT` (kết quả từng đợt) | Độc giả |

Bẫy: chèn tay dòng vào `sudung.Reader` bằng sqlcmd sẽ lỗi 1934, vì bảng có chỉ mục lọc mà phiên sqlcmd tắt `QUOTED_IDENTIFIER`.
Thêm `SET QUOTED_IDENTIFIER ON;` trước câu lệnh. Đừng xoá chỉ mục lọc.

Mã lỗi 3121–3149: 3121 không thấy / không được xem, 3122 chưa có đăng ký độc giả, 3123 giá trị sai, 3124 thiếu mục đích, 3125 không có dòng,
3126 quá số hồ sơ, 3127 hồ sơ ngoài tra cứu, 3128 hồ sơ Mật, 3129 không thấy văn bản, 3130 khoảng trang sai, 3131 thiếu địa chỉ nhận,
3132 tệp bằng chứng sai, 3133 không huỷ được, 3134 phiếu đã đóng, 3135 dòng không xét lại được, 3136 thiếu lý do từ chối, 3137 không có
dòng để trình QLNN, 3138 dòng không ở Trình QLNN, 3139 QLNN không đồng ý thiếu ý kiến, 3140 chưa đủ ý kiến để trình đợt, 3141 không có
đợt chờ, 3142 đang có đợt chờ, 3143 thiếu lý do trả lại, 3144 chưa có dòng được duyệt, 3145 đã xác nhận thu, 3146 loại phiếu của KT-G,
3147 chọn trùng, 3148 dòng không thuộc đợt, 3149 không có tệp bằng chứng, 3150 dòng DIP có khoảng trang. Bản cấp: [14-module-ban-cap.md](14-module-ban-cap.md).
