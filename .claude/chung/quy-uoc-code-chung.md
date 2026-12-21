# Quy ước code chung: comment, hằng, hàm, base code

> Luật chung cho `sh.be` và `sh.fe`, áp cho người và mọi agent. Vi phạm coi như chưa xong việc. Cập nhật 2026-12-12.

## Comment: khi nào được viết

- Mặc định **không comment**: ý nghĩa đọc được từ tên class, method, biến.
- **Được comment** ở task độ khó trung bình trở lên, đúng chỗ code không tự nói hết: luật nghiệp vụ nhiều nhánh, thuật toán,
  thứ tự bước có lý do, đánh đổi transaction / hiệu năng, bẫy của thư viện. Ngắn (1–2 dòng), đặt ngay trên khối code nó nói.
- **Bắt buộc** (2026-11-12, chỉ `sh.be`): method trong `Implements/` và `Repositories/` có **một dòng `//`** ngay trên, tóm tắt hàm làm
  gì; áp cho method mới / đang sửa. `kho.be` không bắt buộc, comment ít theo [be/kho/architecture/03-applications.md](../be/kho/architecture/03-applications.md).
- Áp như nhau cho C#, TypeScript, template HTML (`<!-- -->`) và SCSS.

## Comment: chỉ nói đúng nghiệp vụ và đúng code

Một comment chỉ được chứa **một trong hai** thứ, và đọc comment rồi đọc code phải khớp từng ý:

1. **Luật nghiệp vụ** mà khối code bên dưới thực thi, nói bằng thuật ngữ nghiệp vụ đang dùng trong dự án (văn bản, phiếu,
   về pool, đợt QA, cặp dự án · metadata…). Ví dụ: `// QA trả lần thứ 3 thì văn bản rời người nhập, về pool`.
2. **Lý do kỹ thuật** của chính khối code đó: vì sao thứ tự này, vì sao khoá cặp trước khi tính, vì sao phải `!` trên lớp Tailwind.

Viết tiếng Việt có dấu, câu khẳng định, không kể lể.

## Comment linh tinh: cấm

| Cấm | Ví dụ sai | Thay bằng |
|---|---|---|
| Số task / case / mã hạng mục / mã câu hỏi | `// Task 74.7`, `(42.9)`, `K3:`, `53.10`, `M1-G38` | Ghi thẳng luật mà số đó trỏ tới |
| Ngày chốt, tên người, "theo yêu cầu", ai duyệt | `// chốt 23/11`, `// anh Cường bảo` | Bỏ; quyết định nằm ở tài liệu `.claude` |
| Lịch sử sửa | `// trước đây dùng X`, `// đã đổi sang Y` | Bỏ; lịch sử ở git |
| Trỏ tài liệu / thiết kế / quy ước | `// Cỡ theo 05-conventions`, `// xem thiết kế` | Nói lý do thật, hoặc bỏ |
| Thuật lại câu lệnh, lặp tên hàm | `// lấy danh sách user` trên `GetUsers()` | Bỏ |
| `TODO`, `FIXME`, code bị comment lại | `// TODO tối ưu sau`, `// var x = ...` | Làm luôn, hoặc ghi vào plan / task |
| Lời hướng dẫn chung không gắn khối code | `// nhớ build trước khi commit` | Đưa vào tài liệu `.claude` |
| Comment sai với code | comment nói "trả 400" mà code trả 818 | Sửa comment cùng lúc với code |

- Comment **đã có sẵn** trong code cũ: không đi dọn hàng loạt. Đang sửa method nào thì sửa luôn comment linh tinh **trong method
  đó** cho đúng luật (cùng ngoại lệ với luật gộp hàm ở [be/architecture/07-conventions.md](../be/sh/architecture/07-conventions.md)).
- Lưu ý: comment `//` trong khối code **của tài liệu `.md`** là lời giảng cho người đọc, không thuộc luật này.

## Hằng (BE)

- **Hằng đặt ở `sh.be.shared/Constants/`**, không khai `private const` / `private static readonly` giá trị cố định trong service,
  query, repository, external, controller, job — kể cả chữ hiển thị (tên trạng thái, tiêu đề cột Excel, khuôn ngày) và SQL viết tay.
- Đặt vào Const của module (`SubmissionConst`, `PackageBuildConst`…) hoặc Const chung (`SqlServerConst`, `HttpConst`,
  `SpreadsheetConst`, `StorageConst`); bảng thư mục ở [be/architecture/06-shared.md](../be/sh/architecture/06-shared.md). Trùng giá trị
  ở 2 nơi thì dùng chung một hằng, không khai lại.
- Mã / câu lỗi **của bên thứ 3** (SQL Server, Google, HTTP) vào `ExternalErrorCodes` / `ExternalErrorMessages`, không vào
  `ErrorCodes` hay `Constants/`. Mã lỗi nghiệp vụ vẫn ở `ErrorCodes` + `ErrorMessages`, đúng dải module.
- Được giữ `private static readonly` chỉ cho **đối tượng dựng sẵn để dùng lại**, không phải giá trị: `Regex` compiled,
  `JsonSerializerOptions`, `Lazy<>` đọc file nhúng, kiểu của thư viện ngoài mà `shared` không tham chiếu (`XPen`, `Asn1Tag`,
  trạng thái Hangfire, scope Google). Dữ liệu seed giữ trong `Seeder/`.
- FE: hằng đặt ở `app/shared/constants/`; hằng khớp BE (mã lỗi, trạng thái, version API) giữ đúng giá trị BE.

## Hàm và thứ tự trong class

- **Xét trước khi viết hàm mới**: đã có hàm làm việc này chưa, và theo bảng Đặt đúng tầng của
  [be/architecture/07-conventions.md](../be/sh/architecture/07-conventions.md) nó thuộc đâu.
- **Không xé nhỏ hàm**: một use case viết liền mạch trong một method để dev đọc một mạch; không tách bước thành hàm private chỉ
  cho "gọn". Chỉ tách khi được gọi từ **≥ 2 nơi**, hoặc đó là luật nghiệp vụ thì đưa về entity / `<Aggregate>DomainService`.
  Không đặt tên chung chung (`Handle`, `Process`, `Helper`, `Step1`). Áp cho **toàn bộ code BE và FE**: sửa method nào thì gộp
  luôn hàm private chỉ một chỗ gọi mà method đó dùng — ngoại lệ của luật "chỉ sửa chỗ cần thiết".
- **Kiểu tập hợp dùng thẳng kiểu cụ thể** nơi gọi đang truyền (`List<string>`, `Dictionary<,>`, `string[]`), không bọc
  `IEnumerable` / `IReadOnlyCollection` / `IReadOnlyList`. Chỉ dùng kiểu trừu tượng khi các nơi gọi truyền kiểu **không nhất quán**
  hoặc nguồn vốn đã là kiểu đó (`SheetTable.Rows`). Đã áp cho mọi `*DomainService`; code cũ sửa dần.
- **Thứ tự trong class** (BE): field → constructor → kiểu lồng `private` (`private class` / `private record` chỉ class đó dùng, vd.
  `QaReview`, `DaySubmission` trong `SubmissionQuery`) → method. Kiểu lồng đặt ngay dưới constructor, trước mọi method, để dễ tìm;
  giữ lồng trong class, không tách file riêng khi chỉ một class dùng. `kho.be` cấm kiểu lồng và lớp helper, viết theo khuôn SmsMarketing
  ở [be/kho/architecture/03-applications.md](../be/kho/architecture/03-applications.md).

## Transaction (BE, cả sh.be và kho.be)

- **Mặc định chỉ `SaveChanges`**: một lần lưu (sửa một bản ghi, thêm một dòng kèm con của nó) đã tự chạy trong transaction ngầm của EF,
  không mở transaction tay.
- **Update DB nhỏ chỉ `SaveChanges()`, không transaction**: tạo / sửa / xoá mềm một bản ghi, đổi một trạng thái, thêm hoặc bỏ một dòng
  gán (thành viên, vai trò), đổi cờ, ghi một dòng audit kèm theo.
- **Chỉ mở transaction** (`BeginTransaction()` đồng bộ + `Commit()` / `Rollback()`; `...Async` chỉ khi method đã async vì lý do khác) khi:
  1. có **nhiều lần** `SaveChanges` hoặc `ExecuteUpdate` / `ExecuteDelete` / SQL tay phải cùng thành công hoặc cùng huỷ;
  2. cần **khoá dòng** (`UPDLOCK`, khoá cặp, khoá dự án) để chống đua: khoá chỉ giữ tới hết transaction, bỏ transaction là mất khoá.
- Task / code review phải nêu **lý do** cho mỗi transaction mở mới (thuộc ý 1 hay ý 2); không nêu được thì bỏ.
- Transaction tay giữ khoá tới lúc commit nên làm request khác chờ: giữ ngắn, **không** gọi mạng (mail, MinIO, HTTP) bên trong.
- Lưu ý: đừng "dọn" transaction ở luồng đang khoá dòng (vd. `SubmissionService.Check` / `ReviewQa` khoá cặp rồi mới ghi) chỉ vì nó trông
  như sửa một văn bản: bỏ đi là hai người lưu cùng lúc ghi đè nhau hoặc cùng đẩy dự án sang nghiệm thu.

## Audit (BE)

- **Gán trường audit theo cặp**: đã tự gán `CreatedBy` / `ModifiedBy` / `DeletedBy` thì gán luôn ngày tương ứng, không gán lẻ một nửa. `kho.be`
  tự điền từng cột độc lập khi `SaveChanges` (`CreatedBy ??= ...`, `CreatedDate ??= ...`), nên service không gán tay; `sh.be` gán qua `Create` của entity.
- **Nhật ký cùng lần lưu**: `AddAuditLog` đặt **trước** `SaveChanges` để dữ liệu và dòng nhật ký cùng một lần lưu, không mở transaction chỉ vì
  nhật ký. Nội dung nhật ký lấy tên / mã từ **entity đã nạp hoặc vừa tạo**, không lấy từ DTO đầu vào chưa kiểm.

## Async / await (BE)

- **Hạn chế async**: làm được đồng bộ thì viết đồng bộ — LINQ `ToList()` / `FirstOrDefault()` / `Count()`, `SaveChanges()`,
  tính toán, map DTO. Method không có việc chờ I/O thật thì trả `void` / kiểu thường, không bọc `Task`.
- Chỉ `async` khi thư viện **chỉ có** bản async hoặc phải chờ I/O dài: `UserManager`, OpenIddict manager, MinIO / S3, `HttpClient`, mail,
  SignalR, đọc / ghi stream file lớn. Khi đó method gọi nó cũng `async` theo.
- Cấm: `async` mà không `await`, bọc code đồng bộ bằng `Task.FromResult` / `Task.Run` cho "đúng kiểu", và ép đồng bộ bằng `.Result` /
  `.Wait()` / `GetAwaiter().GetResult()` (dễ treo luồng).
- **Không để async lan**: API đồng bộ được thì service, controller action (`ApiResponse`) và hàm private bên dưới đều đồng bộ. Một lời gọi
  async cần thiết (gửi mail, MinIO, `UserManager`) chỉ làm **method chứa nó** thành async, không kéo cả chuỗi hàm không liên quan sang async.
  Hậu tố `Async` và `CancellationToken` chỉ đặt cho method thật sự async.
- Code `sh.be` cũ đang async (188 file, 57 chỗ transaction, đo 12/12) thì giữ nguyên, không đổi hàng loạt; áp cho code mới (đặc biệt `kho.be`).
  Ví dụ async + transaction ở [be/architecture/02-applications.md](../be/sh/architecture/02-applications.md) là mẫu cho lệnh **nhiều bước**, không phải
  khuôn cho mọi use case.

## Base code là gì

| Phía | Base code |
|---|---|
| BE | `BaseService`, `BaseQuery`, controller nền + `OkException`, `ApiResponse`, `ErrorCodes`, exception, `sh.be.shared/Constants`, utils, `ShDbContext` + global query filter, pipeline `Program.cs`, các `I<Ten>External` dùng chung |
| FE | `app/core/` của từng app (layout sidebar / topbar, http, interceptor, toast), `app/shared/` (hằng, utils), `lib-components` (`@app/ui`: component `app-*`, `BaseComponent`, `DataTable`, `PageHeader`, `StatusBadge`, `TblAction`, pipe), SCSS + token `--app-*` ở `projects/shared/assets/layout/` |

## Sửa base code

- **Không sửa base để phục vụ riêng một màn / một use case.** Cần hành vi mới thì thêm input / tham số **tuỳ chọn**, mặc định
  giữ y như cũ ("không truyền thì như cũ"), như cách `DataTable` đã thêm `selectable`, `rowDisabledReason`, `columnSettings`.
- **Không chép base ra bản riêng** (copy `DataTable`, copy layout, viết lại `BaseService` trong module). Mở rộng base, dùng lại.
  Ngoại lệ đã duyệt (2026-12-11): layout FE chép riêng mỗi app (`sohoa`, `kho`); phần dùng chung khác ở lib.
- **Không đổi giao diện, bố cục, form sẵn có** (sidebar, topbar, page header, bảng, các màn đã duyệt) khi task không yêu cầu.
  Phần mới đặt cạnh phần cũ, dùng token `--app-*` và component sẵn có.
- **Hỏi trước khi đổi**: hành vi mặc định, chữ ký public (input / output của component nền, method của `BaseService`, envelope
  `ApiResponse`, interceptor), thứ tự pipeline — cùng nhóm với đổi schema / route / DTO / quyền.
- Sửa base trong cùng task phải: rà mọi chỗ đang dùng, build **cả** app (`dotnet build` solution / `npm run build:sohoa` và `build:kho`), và ghi
  một dòng vào tài liệu architecture sở hữu base đó (input mới làm gì, không truyền thì ra sao).
- Dọn base: chỉ bỏ thứ vô dụng **cả về sau**; không đổi tên lan khắp nơi, không format lại file ngoài phần sửa.
  Ngoại lệ đã duyệt (2026-12-11): đợt đổi `admin` → `sohoa`, `sh-*` → `app-*` của [plan dựng base FE kho](../fe/kho/plans/dung-base-kho-fe/README.md).
