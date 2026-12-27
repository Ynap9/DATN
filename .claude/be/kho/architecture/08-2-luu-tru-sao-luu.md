# Lưu trữ: sao lưu và phục hồi

> **Phần 8.2 của module lưu trữ** · trước: [08-module-luu-tru.md](08-module-luu-tru.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-28 (KHO-BQ-B, TT05 Đ30–31, NĐ 113 Đ21–22).

## Cấu hình (`Backup`, `BackupSettings`)

| Khoá | Ý nghĩa |
|---|---|
| `Backup:Secondary:{Endpoint, AccessKey, SecretKey, Bucket, UseSsl, Region}` | Bộ thứ hai = bucket MinIO riêng; `Endpoint`, `Bucket` ở appsettings, `AccessKey` / `SecretKey` đặt trong user-secrets |
| `Backup:StorageMediumId` | Dòng sổ phương tiện (BQ-D) của bucket 2, in "Mã phương tiện" ở nhật ký / biên bản |
| `Backup:DatabaseBackupPath` | Thư mục trên máy SQL Server để ghi `.bak` tạm trước khi đưa lên bộ thứ hai |
| `Backup:ReadDatabaseBackupViaSql` | `true` khi SQL Server ở máy khác API: đọc `.bak` qua kết nối SQL. `false`: API đọc thẳng thư mục trên |
| `Backup:SourcePrefix` | Chỉ chép object dưới prefix này (dev thử trên một hồ sơ); trống = cả bucket chính |

Lưu ý: đọc qua SQL dùng `OPENROWSET(BULK … SINGLE_BLOB)`: tài khoản cần `ADMINISTER BULK OPERATIONS`, tệp dưới 2 GB. API không xoá được
tệp trên máy SQL nên mọi lượt ghi đè cùng một tệp `{CSDL}_kho_backup.bak`; CSDL lớn hơn thì mount chung thư mục và đặt `false`.
Bộ thứ hai trên dev: bucket `kho-backup` cùng MinIO, khoá trong user-secrets; khi triển khai nên đặt ở máy khác.

Job (`BackgroundJob:Jobs`): `BackupIncremental` `0 1 * * *`, `BackupFull` `0 3 1 * *`, `BackupPurge` `0 5 * * *` (`BackupJob`).

## Một lượt (`BackupService`, `baoquan.BackupRun`)

1. Tạo lượt Đang chạy (unique index có lọc `[Status] = 1` nên chỉ một lượt). Khoá ghi bắt đầu từ đây.
2. Chờ mọi tác vụ nền khác chưa xong (Chờ / Đang chạy / Đang thử lại), tối đa 30 phút, quá thì Lỗi.
3. `BACKUP DATABASE … WITH CHECKSUM, INIT` (loại 1 thêm `DIFFERENTIAL`) → `RESTORE VERIFYONLY` → tải `.bak` lên `{prefix}database/`.
4. Chép object bucket chính sang `backup/{yyyyMMdd-HHmmss}-{kind}/{key gốc}` (qua tệp tạm, tính SHA-256), ghi `manifest.json`.
5. Kiểm (Đ30.3d): mọi object của manifest có trên bucket 2 cùng dung lượng, `.bak` đúng dung lượng, VERIFYONLY đạt → Đạt, không thì
   Không đạt + chuông `BACKUP_NOT_PASSED` tới người có `Backup.Update` (kèm Admin). Lỗi giữa chừng → Lỗi + chuông `BACKUP_FAILED`.

- "Sao lưu ngay" (loại 1 / 2) chạy bằng tác vụ nền `BACKUP_RUN` (khoá độc quyền `BACKUP_RUN`). Job chạy thẳng trong Hangfire (không có
  người tạo nên không qua `Enqueue`), có lượt khác đang chạy thì chờ 30 phút; máy chưa cấu hình bộ thứ hai thì job bỏ qua, chỉ ghi log.
- Nâng loại: Gia tăng mà lượt Đầy đủ (2 / 3) gần nhất chưa có / không Đạt / đã dọn → thành Đầy đủ tháng (bản DIFFERENTIAL cần bản FULL
  làm nền). Job tháng thành loại 3 khi lượt loại 3 Đạt gần nhất quá 3 năm hoặc chưa có.
- Gia tăng: lượt nền = lượt Đạt còn tệp gần nhất (`BaseRunId`); chép object có `LastModified` sau lúc lượt nền **bắt đầu** trừ 10 phút.
- Tệp lỗi của lượt Không đạt không lưu CSDL: `FindRunFileErrors` so lại manifest với bộ thứ hai lúc mở màn (thiếu / lệch dung lượng), nên
  có thể khác lúc kiểm nếu bộ thứ hai đổi sau đó. Lượt đã dọn trả rỗng, chỉ còn `CheckNote`.
- Nhịp sống: `HeartbeatDate` ghi ≤ 30 giây / lần, kể cả trong lệnh SQL / tải tệp dài (`BackupRunProgressDto.KeepAliveAsync`). Lượt Đang chạy mất
  nhịp sống > 15 phút hoặc tác vụ nền đã chốt → `RecoverInterrupted` chốt Lỗi "gián đoạn" (gọi ở Start, job, dọn, danh sách).

## Khoá ghi (`kho.be.api/Filters/BackupLockFilter`)

Filter toàn cục: còn lượt Đang chạy có nhịp sống thì POST / PUT / DELETE trả 2451. Cho qua: GET / HEAD / OPTIONS, `BackupController`,
`AuthorizationController` (đăng nhập, đăng xuất, token), `NotificationController.MarkRead` / `MarkAllRead`. Trạng thái nhớ tạm 5 giây
(`Start` xoá nhớ ngay). Filter quyền chạy trước nên người thiếu quyền vẫn nhận 403. Job nền không bị chặn, vì thế lượt chờ tác vụ ở bước 2.

## Giữ theo chu kỳ (`Purge`, `BACKUP_RETENTION_MONTHS`)

Xoá tệp trên bucket 2 + ghi `PurgedDate` (dòng lượt giữ cho nhật ký): Đầy đủ tháng quá N tháng; Gia tăng khi đã có lượt Đầy đủ Đạt sau
nó; mọi lượt Lỗi (chỉ còn tệp dở). Lượt loại 3 Đạt / Không đạt không tự xoá. AuditLog người `system`.

## Nhật ký, biên bản, báo cáo

`ExportLog` PL7_02 (mỗi lượt trong khoảng ngày một dòng) · `UpdateRunReport` + `ExportRunReport` PL7_03 (lượt đã xong) ·
`ExportQuarterReport` Excel lượt + sự cố của quý (gửi ngoài hệ thống) · `CreateProcessZip` ZIP nhật ký + biên bản lượt + biên bản sự cố.

## Sự cố và phục hồi (`BackupIncidentService`, `baoquan.BackupIncident`)

- Trạng thái: 1 Mới ghi · 2 Đang phục hồi · 3 Đã phục hồi · 4 Lỗi. `SuggestRestoreRun` = lượt Đạt còn tệp bắt đầu **trước** sự cố.
- `RestoreFiles` (tác vụ `BACKUP_RESTORE`): cả lượt hoặc theo hồ sơ (văn bản + AIP). Tìm tệp trong lượt chọn rồi lần ngược `BaseRunId`
  tới lượt Đầy đủ (bản mới nhất thắng). Kiểm SHA-256 với `ArchiveDocument.Sha256` (tệp khác: SHA của manifest) **trước** khi ghi; lệch
  thì giữ tệp đang có. Kết quả từng tệp ở `RestoreDetailJson` (chọn hồ sơ thì ghi dần 2 giây / lần để màn có tiến độ từng hồ sơ, tệp chưa
  tới là `0`; cả lượt chỉ ghi khi xong), `incident/{id}` trả thêm `RestoreDossiers` gộp theo hồ sơ; PREMIS `replication` mỗi hồ sơ (thiếu / lệch → Không thành công).
- Huỷ tài liệu (`RemoveObjectsExceptLatestAsync`) giữ tệp ở lượt mới nhất có tệp đó để phục hồi tay khi cần, gỡ tệp và tên tệp khỏi các lượt
  cũ hơn. Lượt giữ hết theo chu kỳ giữ như mọi lượt. Phục hồi theo sự cố vẫn chặn hồ sơ Đã hủy (`4452`). Số tệp / dung lượng ghi ở lượt giữ như lúc sao lưu.
- Phục hồi CSDL làm ngoài hệ thống: `database-url` (link tạm `.bak`, cần `Backup.Update`) + `RecordDatabaseRestore` (sự cố Mới ghi thành
  Đã phục hồi, Lỗi giữ nguyên). Biên bản PL7_04. Xong thì bấm Dựng lại toàn bộ ở màn Chỉ mục tìm kiếm ([19-2](19-2-chi-muc-tim-kiem.md)): chỉ mục
  không nằm trong bản sao lưu nên đang mới hơn DB vừa phục hồi.

## API `api/v1/archive/backup` (View xem / xuất, Update chạy / nhập / phục hồi / link `.bak`)

`run/paging` (`purged` tách Đạt / Đã dọn) · `run/{id}` · `run/{id}/errors` · `POST run` · `PUT run/{id}/report` · `run/{id}/database-url` · `run/{id}/report-export` · `log-export` ·
`quarter-export` · `process-zip` · `incident/paging` (`unrestored`) · `incident/{id}` · `POST incident` · `PUT incident/{id}` · `incident/{id}/suggest-run` ·
`POST incident/{id}/restore` · `PUT incident/{id}/database-restore` · `incident/{id}/report-export` · `POST dev-job?kind=` (chỉ Development).
Lịch sử hồ sơ: `GET api/v1/archive/dossier/{id}/history-export` (`Archive.View`) → PDF PREMIS + sửa đặc tả + 5.000 lượt truy cập gần nhất.

Mã lỗi 2451–2466: khoá ghi, đang có lượt, chưa cấu hình bộ thứ hai, thư mục `.bak`, chờ quá hạn, không thấy lượt, loại sai, lượt không
Đạt, lượt đã dọn, không thấy sự cố, sự cố đang phục hồi, lượt chưa xong, khoảng ngày, dữ liệu nhập, lượt sau sự cố, không có bản CSDL.

## Bẫy

Bẫy: DBA chạy `BACKUP DATABASE` FULL ngoài hệ thống sẽ đổi nền của bản DIFFERENTIAL kế tiếp; bản sao lưu ngoài phải `WITH COPY_ONLY`.
Bẫy: đồng hồ MinIO lệch máy chạy API (đo được chậm khoảng 5 giây) và `LastModified` cắt tới giây. Đừng bỏ khoảng lùi 10 phút của Gia tăng.
Bẫy: MinIO đòi Content-MD5 cho `DeleteObjects` mà SDK mới không gửi, nên xoá từng object. Cloudflare chặn yêu cầu > 100 MB, nên tệp > 64 MB tải từng phần.
Bẫy: Cloudflare trả 520 chập chờn mà SDK S3 không tự thử lại mã này, nên mỗi lần gửi object / phần thử tối đa 3 lần với lỗi 5xx (`StorageConst.PUT_ATTEMPTS`).
Bẫy: kết quả phục hồi ghi dần bằng `ExecuteUpdate`, nên phục hồi lại cùng lượt mà kết quả giống lần trước thì EF không lưu bản cuối. Vì vậy
`RestoreFiles` xoá `RestoreDetailJson` trước khi tạo tác vụ; đừng bỏ dòng đó.
Bẫy: ô biểu mẫu trống in `{{TenTruong}}` (cho màn sửa mẫu), nên biên bản thật truyền "—" (`BackupService.OrEmptyText`).

## Đã kiểm

LocalDB `KHO_DB_N01` + bucket tạm (đã xoá), `SourcePrefix` một hồ sơ: 37 + 50 + 15 ca (lượt, khoá ghi, Không đạt, Lỗi, nâng loại, nhịp
sống, dọn, xuất, sự cố, phục hồi chuỗi Gia tăng, SHA lệch, lịch sử hồ sơ, bấm đồng thời) + tải từng phần 70 MB + máy chưa cấu hình.
Kho thật 28/12: Đầy đủ (72 tệp, 1 phút 46 giây) và Gia tăng đạt, phục hồi tệp hỏng khớp SHA-256, 4 bản xuất. Phục hồi cả CSDL vào DB tạm: 87 bảng, dữ liệu nghiệp vụ khớp.

> **Tiếp:** [08-3-luu-tru-kiem-chu-ky.md](08-3-luu-tru-kiem-chu-ky.md) — kiểm chữ ký số định kỳ, gia hạn dấu thời gian lưu trữ, lịch sử phiên bản văn bản.
