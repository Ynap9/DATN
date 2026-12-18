# Module sử dụng

> **Phần 9/9** · trước: [08-module-luu-tru.md](08-module-luu-tru.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-KT-B).

Service của `Module/Usage` (schema `sudung`): công bố hồ sơ cho độc giả theo Luật Lưu trữ 2024 Đ43, trưng bày chuyên đề.

## Mức công bố và khoanh vùng

| Cột (`ArchiveDossier`) | Ý nghĩa |
|---|---|
| `PublishLevel` | 1 Ẩn (mặc định, kể cả hồ sơ cũ khi áp migration), 2 Công bố mục lục, 3 Công bố toàn văn (`PublishConst.LEVEL_*`) |
| `PublishNationalityScope` | null = cả hai, 1 Trong nước, 2 Nước ngoài (`ReaderConst`) |
| `PublishOrganizationScope` | null = cả hai, 1 Nội bộ, 2 Bên ngoài |

Lưu ý: chốt cũ "hồ sơ mode 01/02 luôn tìm được ở mục lục" bỏ. Độc giả chỉ thấy hồ sơ Đang lưu có `PublishLevel ≥ 2` và khớp khoanh vùng.
Mức Ẩn thì hai cột khoanh vùng luôn null.

Ràng buộc theo chế độ sử dụng (`Mode`): 03 Mật chặn mọi mức công bố (`3009`), 02 Có điều kiện chặn toàn văn (`3003`).

## Đề xuất và duyệt (`PublishRequestService`)

| Bảng (`sudung`) | Nội dung |
|---|---|
| `PublishRequest` | `Code` CB-yyyy-nnn (unique), lý do, trạng thái Chờ duyệt / Đã duyệt / Từ chối, người đề xuất, người quyết, ghi chú quyết |
| `PublishRequestDossier` | Mỗi hồ sơ một dòng: mức và hai khoanh vùng cũ / mới, `Applied`, `SkipReason`. Unique (`RequestId`, `DossierId`) |

- `CreateRequest`: tối đa 1000 hồ sơ, hồ sơ phải Đang lưu (`3008`), không nằm trong đề xuất Chờ duyệt khác (`3002`), phải có thay đổi
  (`3004`). Kiểm và cấp số chạy trong transaction có `sp_getapplock` nên hai người gửi cùng lúc không trùng số, không trùng hồ sơ chờ.
- Hạ mức: người có `Publish.Approve` gửi đề xuất mà mọi hồ sơ có mức mới ≤ cũ và khoanh vùng không rộng hơn thì duyệt ngay. Trộn nâng
  và hạ thì vẫn chờ duyệt.
- `ApproveRequest` / `RejectRequest`: khoá dòng đề xuất (`UPDLOCK, ROWLOCK`), đã quyết thì `3006`; không tự duyệt đề xuất của mình
  (`3005`); từ chối bắt buộc ghi chú (`3007`).
- Lúc duyệt kiểm lại từng hồ sơ: hết Đang lưu hoặc đổi chế độ sau khi đề xuất thì bỏ qua, ghi `SkipReason`, các hồ sơ khác vẫn áp.
- Mỗi hồ sơ áp một dòng nhật ký `PUBLISH_UPDATE`; thông báo gửi sau khi commit (đề xuất mới cho người duyệt, kết quả cho người đề xuất).

Bẫy: áp mức công bố KHÔNG đổi `ModifiedDate` và `AipOutdated` của hồ sơ. `ArchiveAipService` coi `ModifiedDate` là mốc phiên bản AIP;
mức công bố không nằm trong gói nên đừng "tiện tay" cập nhật hai cột này.

## Trưng bày chuyên đề

`Topic` thêm `IsPublic` và hai khoanh vùng. `PUT archive/topic/{id}/public` cần `Publish.Approve`, tắt công khai thì xoá khoanh vùng.
`PublishedDossierCount` đếm hồ sơ Đang lưu của chuyên đề có mức ≥ 2.

## Quyền, route, mã lỗi

| Key | Cấp mặc định |
|---|---|
| `Function.SuDung.Publish.View` | Lưu trữ viên, Phục vụ độc giả, Lãnh đạo |
| `Function.SuDung.Publish.Propose` | Lưu trữ viên |
| `Function.SuDung.Publish.Approve` | Lãnh đạo lưu trữ |

Route `api/v1/usage/publish`: GET danh sách, GET `{id}`, POST tạo (Propose hoặc Approve), POST `{id}/approve`, `{id}/reject`.
Mã lỗi 3001–3010 (`UsageErrorPublish*`); `3010` là mức / khoanh vùng / danh sách không hợp lệ.

Lưu ý: migration `Add_PublishRequest` thêm cột vào `baoquan.ArchiveDossier` và `Topic`; áp sau các migration bảo quản đã có, chưa áp KHO_DB.
