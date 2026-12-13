# Thành viên dự án (Operation)

> **Phần 21/22** · trước: [20-ai-nha-cung-cap.md](20-ai-nha-cung-cap.md) · mục lục: [README.md](README.md)

Xác định **ai** làm việc trong một cặp (dự án, loại văn bản) và ai là Leader của cặp (`ProjectMember`). Đầu vào của giao phiếu nhập liệu
(Task 13), giao phiếu QA ([18C](18-qa-cham-mau.md#18c--phiếu-qa)) và phạm vi Leader ở mọi màn Operation. Task 11, 2026-10-27.
Giá (`CompanyPrice`, `ActualPrice`) nằm trên `ProjectMember`, đặt / sửa bằng `PUT member/price` ([24](24-don-gia-tien-cong.md)); thêm Data / QA được gửi kèm giá (mục Thêm Data / QA).

## Ai quản lý ai

- Admin / SuperAdmin (`PermissionDomainService.IsAdmin`) quản lý **mọi** thành viên của mọi cặp.
- Leader = `ProjectMember` Role `Leader`, `IsActive`, chưa gỡ, của đúng cặp. Leader quản lý **cả cặp**: mọi Data / QA chưa gỡ của cặp,
  kể cả người đang tắt; không đụng Leader khác (Leader do Admin thêm / quản lý). Phạm vi xét **từng cặp**: Leader ở cặp A, Data ở cặp B thì
  ở cặp B chỉ là nhân viên.
- Cột `ManagedByUserId` (Leader quản lý từng nhân viên, luật cũ) còn trong bảng và chỉ mục nhưng không luật nào đọc; dòng mới luôn `null`.
- Một cặp có nhiều Leader. Một người 1 vai trò / cặp (unique lọc `[Deleted] = 0`), khác cặp thì khác vai trò được.
- Vai trò dự án = đúng tên role hệ thống (`RoleConstants`: `Leader` / `Data` / `QA`), một user không vừa `Data` vừa `QA` (`109`).

| Thao tác | Admin / SuperAdmin | Leader của cặp |
|---|---|---|
| Xem danh sách | Mọi thành viên | Chính mình + mọi Data / QA của cặp (không thấy Leader khác) |
| Thêm Leader | Có | `805` |
| Thêm Data / QA từng người | Có | Có |
| Thêm theo nhóm | Mọi nhóm | Chỉ nhóm mình là chủ (khác → `801`) |
| Bật / tắt, gỡ | Mọi người | Mọi Data / QA của cặp; dòng Leader → `821` |

`managedByUserId` / `clearManager` trong body thêm / sửa vẫn nhận (FE cũ còn gửi) nhưng bị bỏ qua, không lỗi. `823` không còn ném.

Người gọi không phải Admin, cũng không là Leader đang hoạt động của cặp (kể cả Leader đã tắt / đã gỡ) → `805`.

## Phạm vi

`ProjectMemberDomainService.EnsureCanManageAsync` (Task 13–15 dùng lại), theo thứ tự: dự án không có `303` → loại văn bản không có
`301` → chưa gắn vào dự án `312` (mã Construction) → dự án `DONE` / `EXPIRED` khi thêm / sửa / gỡ → `818`, **cả SuperAdmin** (xem vẫn
được; `DOING` / `ACCEPTING` được) → Admin hay Leader (`805`). Trả `OperationAccess(Project, DocumentType, IsAdmin,
LeaderUserId)` để service khỏi đọc lại tên dự án / loại văn bản cho audit. `memberId` không có, đã gỡ, khác `projectId` trên route → `806`.

## Thêm hàng loạt (API 11, 12)

- Bung: `users[]` (role người gọi chọn, chỉ `Data` / `QA`) + mọi thành viên **hiện tại** của `staffGroupIds`. Người từ nhóm nhận role hệ
  thống hiện tại của chính họ (`Data` hoặc `QA`) — nhóm lệch vẫn áp được, mỗi người theo role mình.
- Trùng: dòng `users[]` thắng dòng nhóm (`SourceStaffGroupId = null`); trùng trong `users[]` lấy dòng đầu; trùng giữa 2 nhóm lấy nhóm trước.
- **Bỏ qua** (trả `skipped[{userId, fullName, reason}]`, không lỗi), xét theo thứ tự: không tồn tại `SKIP_REASON_USER_NOT_FOUND` → đã là
  thành viên cặp (vai trò nào cũng vậy) `ALREADY_MEMBER` → không có role hệ thống đúng vai trò (gồm người từ nhóm nay không còn Data / QA)
  `INVALID_ROLE` → người QA vào dự án không QA (`IsQaEnabled = false`) `QA_DISABLED` "Dự án không có QA" (Task 14).
- Dự án không QA: gửi thẳng user Role `QA` trong `users[]` → `345` cả request (`ProjectMemberDomainService.EnsureRoleEnabled`).
- **Hỏng cả request**: quyền `805` / `801`, phạm vi, `users` + `staffGroupIds` cùng rỗng / > 500 người **sau khi bung** / role
  khác `Data` / `QA` → `400`. Hai request thêm trùng người cùng lúc: unique chặn, `ProjectMemberRepository.AddRangeAsync` bắt SQL
  `2601` / `2627` → `400` "Có người vừa được thêm bởi thao tác khác, hãy tải lại", rollback.
- Tất cả bị bỏ qua → `addedCount = 0`, **không** audit. Nhóm đổi / xoá sau đó không kéo theo dự án.
- Đơn giá gửi kèm (Task 133): `companyPrice?` / `actualPrice?` áp chung mọi người được thêm, kể cả người từ nhóm; bỏ trống = chưa đặt. Leader gửi
  `companyPrice` → `809`; giá sai luật K6 / bảng sửa giá của [24](24-don-gia-tien-cong.md) → `808`, kiểm trước khi thêm ai. Giá gửi kèm đè giá chép từ
  dòng đã gỡ, phần bỏ trống giữ giá chép; giá chép + giá gửi kèm lệch nhau (thực nhận gửi kèm > giá công ty chép) → `808` cả request.
- Sau commit `SaveAddedAsync` (chung cho thêm Leader, thêm Data / QA, thêm theo nhóm) phát `MEMBER_ADDED` ([37](37-thong-bao.md)) cho từng
  người vừa thêm, câu theo vai trò, trừ người bấm; người bị bỏ qua không nhận. Sửa giá / bật tắt (API 13) không phát.

## Sửa (API 13)

- Chỉ `isActive` có tác dụng (`managedByUserId` / `clearManager` bị bỏ qua). Bật / tắt: Admin, hoặc Leader của cặp với Data / QA. Không
  đổi gì (bật người đang bật, body rỗng hoặc chỉ có trường manager) → trả bản hiện tại, không audit.
- **Không** đổi vai trò (gỡ rồi thêm lại).
- Tắt nhân viên: không nhận phiếu **mới**, phiếu đang giữ vẫn làm. Tắt Leader: mất quyền quản lý cặp ngay; bật lại là như cũ. Tắt **không**
  thu hồi văn bản.
- Bật lại **QA** (tắt → bật): cùng transaction, khoá cặp trước (`LockPairBeforeSubmissionAsync`), lưu bật, rồi
  `AssignWaitingToReactivatedQaAsync` gắn văn bản `CHECKED`, `QA_NOT_REVIEWED`, chưa ai giữ QA, thuộc nút người đó đang phụ trách vào
  đợt QA theo đúng luật kiểm xong ([23](23-chia-phieu.md) mục C: bỏ văn bản QA đó từng kiểm / đang giữ Data, bỏ khi `SAMPLE`). Mỗi lô
  ≤ 5000 (một đợt), lưu giữa các lô. Phiếu phụ trách cộng số gắn; audit thêm ", gắn {n} văn bản đang chờ QA". Không phát tin mới.
  Vì sao: lúc QA tắt, văn bản Data kiểm xong dừng ở bước C (QA phụ trách không còn hoạt động) và không ai giữ QA.
  Bật lại Data / Leader: không gắn gì. Lỗi khi gắn → rollback cả lượt sửa.

## Gỡ / thu hồi

Gỡ (API 14) = xoá mềm + **tự thu hồi** văn bản chưa làm của người đó **trong cặp**, một transaction. Không còn chặn `807`. Sau commit
phát `MEMBER_REMOVED` cho người bị gỡ (một câu chung, không nêu số văn bản thu hồi).

| Vai trò | Phiếu bị xét | Thu hồi (về "chưa giao") | Giữ tên người cũ |
|---|---|---|---|
| `Data` | `AssignmentTicket` `ACTIVE` | `StatusCheck` `NOT_CHECKED` / `RETURNED` | `CHECKED` (đã nhập xong) |
| `QA` | `QaTicket` `ACTIVE` / `REJECTED` | `StatusQa ≠ QA_PASSED` | Đã QA Đạt |
| `Leader` | — | — | — (Data / QA của cặp không đổi gì) |

- Data: xoá dòng `SubmissionUser` Role `Data`; dữ liệu đã nhập và `StatusCheck = RETURNED` giữ nguyên. Mỗi phiếu
  `DecreaseDocuments(số dòng xoá thật)` → về 0 thì `CANCELLED`, còn văn bản `CHECKED` thì phiếu vẫn `ACTIVE`. Từ Task 15 người đã gỡ
  mở / kiểm văn bản còn giữ → `820`; QA chấm Không đạt văn bản đó → về pool ngay ([23](23-chia-phieu.md#nối-vào-luồng-kiểm-tra--qa)).
- QA: gọi thẳng `QaAssignmentDomainService.CancelTicketAsync` của 18C — `Cancel` → `UPDATE` có điều kiện (0 dòng → `335`) → xoá dòng QA
  của văn bản chưa Đạt; `SubmissionQaLog`, `StatusQa` giữ nguyên. QA đã gỡ chấm phiếu cũ → `334`. Từ Task 13 còn huỷ phiếu
  phụ trách nút (`AssignmentTicket` Role `QA`) → trả thêm `cancelledQaOwnershipTicketIds` ([23](23-chia-phieu.md)).
- Chống đua: lệnh xoá có điều kiện trạng thái văn bản **ngay trong câu SQL** (`ExecuteDelete` + `Any` trên `Submissions`), không đọc trước
  rồi xoá sau — văn bản người đó vừa bấm Kiểm tra / vừa chấm Đạt ở lại người đó.
  Lưu ý: DB bật `READ_COMMITTED_SNAPSHOT`, `Any` đọc thường thấy bản đã commit cũ của dòng Kiểm tra đang ghi dở. Từ Task 31 câu xoá khi gỡ
  (`ReleaseEntryNotCheckedAsync`) đọc `Submission` `WITH (UPDLOCK, ROWLOCK)` như thu hồi / chuyển ([26](26-thu-hoi-chuyen-phieu.md#chống-đua-với-kiểm-tra--qa)):
  Kiểm tra ghi trước → văn bản ở lại người đó; gỡ trước → Kiểm tra `820`, rollback (cả dự án không QA).
- Trả `revokedDocumentCount`, `keptDocumentCount` (dòng còn lại của **các phiếu vừa xét**), `cancelledAssignmentTicketIds`,
  `cancelledQaTicketIds`, `cancelledQaOwnershipTicketIds`, `unmanagedMemberCount` (giữ cho FE cũ, luôn `0`). FE hỏi xác nhận trước dựa vào `heldTicketCount` của API 9.
- Gỡ rồi thêm lại cùng người được; văn bản đã thu hồi **không** tự quay lại. Thêm lại cùng vai trò thì chép đơn giá từ dòng đã gỡ
  mới nhất (Task 12B, [24](24-don-gia-tien-cong.md)); khác vai trò thì giá trống.

## Tự gỡ khi xoá người dùng / đổi vai trò

Phần gỡ một dòng dùng chung `ProjectMemberDomainService.RemoveMemberAsync` (thu hồi như bảng trên → `Remove`, trả
`RevokeOnRemoveResult`) cho API 14 và `UserService` ([01](01-nguoi-dung.md)); mỗi dòng một audit `_REMOVE` cùng nội dung. Dòng lấy bằng
`GetMembersOfUserAsync(userId, trạng thái dự án)`, theo (dự án, loại văn bản) tăng dần, chung transaction với việc xoá / đổi vai trò:
lỗi ở dự án nào thì không đổi gì.

| Đường | Dòng bị gỡ | Thông báo |
|---|---|---|
| Xoá người dùng | Mọi dòng chưa gỡ, mọi trạng thái dự án (cả Đã xong / Hết hạn); rời mọi nhóm nhân viên | Không |
| Đổi vai trò | `SelectMembersLosingRole`: `Role` không còn trong vai trò mới, chỉ dự án `MEMBER_OPEN_STATUSES` (`DOING`, `ACCEPTING`) | `MEMBER_REMOVED` từng cặp sau commit |

API 14 vẫn chặn dự án `DONE` / `EXPIRED` (`818`), nay viết qua cùng hằng `MEMBER_OPEN_STATUSES`. Tiền công không đổi luật: văn bản đã kiểm ở lại
người cũ, dòng "Đã gỡ" còn tên và tiền ([24](24-don-gia-tien-cong.md)).

Phụ thuộc giữa module chỉ một chiều Operation → Construction (2026-11-10): luật huỷ phiếu QA chỉ có một bản ở
[18C](18-qa-cham-mau.md#18c--phiếu-qa). Lưu ý: Construction không được `using` gì của Operation — cần dữ liệu `ProjectMember` thì
repository Construction chiếu ra record riêng, đừng trả entity Operation.

## API — `api/v1/operation/project/{projectId:int}`, quyền `Function.Operation.ProjectMember.Manage`

| # | Method | Route | Việc | Trả về |
|---|---|---|---|---|
| 9 | GET | `member/paging` | `documentTypeId` bắt buộc, `role`, `keyword` (userName / fullName), `isActive`, `pageSize` 1–200 (`managedByUserId` bị bỏ qua) | `ViewProjectMemberDto` (`managedByUserId` / `managedByFullName` = giá trị cũ còn lưu, không còn nghĩa), `sourceStaffGroupName` (cả nhóm đã xoá), `heldTicketCount`; sắp Leader → Data → QA, rồi `fullName` |
| 10 | GET | `member/candidates` | `documentTypeId`, `role` bắt buộc, `keyword`, `staffGroupId` (`801` nếu không thấy nhóm); Leader hỏi `role=Leader` → `805` | User có role đó, chưa là thành viên cặp |
| 11 | POST | `leader` | `{ documentTypeId, userIds[1..500] }`, chỉ Admin | `AddProjectMemberResultDto` (`addedCount`, `added[]`, `skipped[]`) |
| 12 | POST | `member` | `{ documentTypeId, users[{userId, role}], staffGroupIds[], companyPrice?, actualPrice? }` (`managedByUserId` bị bỏ qua) | Như API 11 |
| 13 | PUT | `member/{memberId:int}` | `{ isActive? }` (`managedByUserId`, `clearManager` bị bỏ qua) | `ViewProjectMemberDto` |
| 14 | DELETE | `member/{memberId:int}` | Gỡ + thu hồi | `RemoveProjectMemberResultDto` |

`heldTicketCount`: Data = phiếu nhập liệu `ACTIVE`, QA = phiếu QA `ACTIVE` / `REJECTED`, Leader = 0. Audit `ACTION_PROJECT_MEMBER_ADD`
(một dòng cho cả lượt, danh sách `{UserId, Role, SourceStaffGroupId, CompanyPrice, ActualPrice}`), `_UPDATE` (cũ / mới `{Id, UserId, IsActive}`),
`_REMOVE` (một dòng cho cả lần gỡ, mới = số thu hồi + Id phiếu).

## Code

| Tầng | File |
|---|---|
| Domain | `ProjectMembers/Repositories/IProjectMemberRepository`, `Services/ProjectMemberDomainService` (`EnsureCanManageAsync`, `EnsureCanTouchMember`, `ResolveSkipReason`, `ResolveGroupMemberRole`, `SelectMembersLosingRole`, `RemoveMemberAsync` (gọi `RevokeHeldDocumentsAsync` private), `EnsureValidPrice`; record `OperationAccess`, `RevokeOnRemoveResult` cùng file) |
| Applications | `Dtos/ProjectMember/*`, `IProjectMemberQuery`, `IProjectMemberService` / `ProjectMemberService` |
| Data | `Module/Operation/Repositories/ProjectMemberRepository` (đọc thẳng bảng Construction cùng `ShDbContext`), `Queries/ProjectMemberQuery` |
| Api | `Controllers/Module/Operation/ProjectMemberController` |

Lệch nhỏ so với file task: `OperationAccess` mang thêm `Project`, `DocumentType` (cần tên cho audit); `ExistsDocumentTypeAsync` thành
`FindDocumentTypeAsync`; `RevokeOnRemoveResult` có thêm `KeptDocumentCount` và `CountKeptDocumentsAsync(role, ticketIds)` đếm theo phiếu
vừa xét (chữ ký cũ theo người không phân biệt được phiếu `DONE`).

## Đã kiểm thực tế (2026-10-27)

Gọi thật trên DB dev: dự án X (`DOING`) có loại A, B, dự án `DONE`, dự án `DEPLOYING` (trước Task 38), Admin, SuperAdmin, 2 Leader, 4 Data, 2 QA (chép
password hash của `admin`), phiếu nhập liệu + dòng `SubmissionUser` chèn bằng SQL (Task 13 chưa có), phiếu QA giao bằng API 18C. Tạm cấp
`AssignQa` cho Leader, `Qa` cho QA. Xoá sạch sau khi test. **48 ca: 45 đạt ngay, 3 ca báo sai do script** (2 lần so chuỗi sai thứ tự,
1 sai đường dẫn `swagger/v1-operation/swagger.json`), số liệu in ra và kiểm lại tay đều đúng — đủ mục 11.11
và 11.9: bỏ qua 3 lý do; `805` / `801` / `821` / `823` / `818` (cả SuperAdmin) / `312` / `303` / `301` / `806`; nhóm lệch; 504 người sau
khi bung → `400`; gỡ D1 thu hồi 11 giữ 2, phiếu `DONE` và cặp (X, B) không đụng; gỡ Q1 huỷ phiếu `ACTIVE` + `REJECTED`, giữ 2 Đạt và
`SubmissionQaLog`; rollback khi ném lỗi sau bước thu hồi (chèn `throw` tạm rồi gỡ); hai Admin cùng gỡ một QA → 1 thành công, 1 `400`;
gỡ Leader chỉ bỏ quản lý trong cặp; `338` / `339`; phiếu giao trước luật vẫn chấm; `403` / `401`; Swagger 6 route.

Đua "gỡ D1 ↔ D1 bấm Kiểm tra" (Task 31, 2026-11-14, `ZZTEST31` đã dọn): 2 request song song, quét độ trễ cả hai chiều. Bản sửa: dự án có
QA 101 vòng, không QA 75 vòng, **0 vòng** văn bản `CHECKED` mất người giữ; chỉ ra (a) kiểm xong + còn người giữ hoặc (b) `820` + văn bản
sạch (log: `820` bắt ở `AssignCheckedToQaAsync` trong transaction). Đối chứng bỏ `UPDLOCK`: 18/50 vòng `CHECKED` không người giữ. Gỡ không
đua (2 chưa kiểm, 1 bị trả, 1 đã kiểm) → thu hồi 3, giữ 1 như trước.

Tự gỡ (Task 110, 2026-12-05, API thật DB dev chung, `ZZTEST110` đã dọn) **16/16**: dự án có QA đang triển khai, dự án không QA Đã xong, dự án thứ ba.

| # | Kiểm | Kết quả |
|---|---|---|
| K1 | Xoá Data giữ 2 đã kiểm + 2 chưa kiểm | 2 chưa kiểm về pool, 2 đã kiểm ở lại; tiền công dòng "Đã gỡ" có tên, 4 ô · 1.000; rời nhóm nhân viên, người khác còn |
| K2 | Xoá QA có đợt mở (2 văn bản) và phụ trách 2 hộp | Đợt `CANCELLED`, phụ trách huỷ, không còn giữ văn bản; Data kiểm xong văn bản hộp đó sau → không vào đợt |
| K3 | Xoá Leader | Thành viên còn, `ManagedByUserId` trống |
| K4 | Xoá Data thuộc dự án Đã xong | Dòng gỡ được; tiền công trước / sau đều 4 ô · 1.000, còn tên |
| K5 | Data → QA; Data thêm / bớt Leader | Gỡ dòng Data ở dự án mở, 1 tin `MEMBER_REMOVED`, dự án Đã xong giữ; thêm / bớt Leader không gỡ |
| K6 | Sau xoá | Đăng nhập, refresh qua cookie → "Tài khoản không tồn tại"; tạo lại cùng tên / email → đúng câu "thuộc tài khoản đã xoá" |
| K7 | Tên người đã xoá | Lịch sử văn bản, nhật ký, xuất Excel tiền công vẫn ra |
| K8 | CHECK tạm chặn dòng ở dự án thứ hai | `500`, không dòng nào bị gỡ, tài khoản chưa xoá, vai trò còn, vẫn đăng nhập được |

Lưu ý: ép lỗi bằng trigger không dùng được: EF Core ghi `UPDATE … OUTPUT` không `INTO`, SQL Server từ chối trên bảng có trigger nên hỏng từ dòng đầu.
Dùng CHECK constraint tạm `WITH NOCHECK` để hỏng đúng dòng muốn.

Leader thật (2026-12-11, DB chung, `ZZTEST145` đã xoá): thêm Data chỉ có ô Giá thực nhận, sửa giá thực nhận được, giá công ty `809`, gỡ dòng Leader `821`, gỡ Data qua ⋯; Tiền công khớp giá màn Thành viên.
Đã kiểm 2026-12-13 (Task 148, DB demo): Leader gỡ Data giữ văn bản `RETURNED` có `SubmissionData` → văn bản về pool, `SubmissionData` trước / sau giống hệt, chỉ `SubmissionUser` bị xoá.

> **Tiếp:** [22-nghiem-thu-du-an.md](22-nghiem-thu-du-an.md) — nghiệm thu dự án: tự chuyển khi đủ, Admin cho phép khi chưa đủ, khoá import.

Đã kiểm 2026-12-13 trên DB demo: sửa thành viên đã bị gỡ trả 806, Leader đã bị gỡ trả 805, thêm vào dự án xong trả 818, thêm lại thành viên đã gỡ ghi đè giá mới.
