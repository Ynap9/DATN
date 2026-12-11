---
name: task-workflow
description: Cách chạy một việc nhiều bước trong repo ĐATN (sh.be + sh.fe, kho.be + app kho) — nạp tài liệu kiến trúc trong .claude trước, gom TẤT CẢ câu hỏi vào MỘT lượt, giữ một task list hiện rõ và tick từng việc khi xong, chốt bằng build sạch rồi cập nhật tài liệu. Áp dụng cho phiên chính và cho mọi agent được sinh ra. Dùng ở đầu mọi việc không tầm thường.
---

# Skill: Khuôn chạy việc (ĐATN)

Áp dụng cho phiên chính và **mọi** agent được sinh ra. Bốn pha: nạp tri thức → hỏi một lượt → theo dõi hiện rõ
→ chốt.

## Pha 0 — Nạp tri thức trước khi động vào code

Tri thức dự án nằm trong `.claude/` (tiếng Việt), **không** suy ra lại từ code mỗi lần. `be/` và `fe/` chia hai nhánh: `sh/` cho
web thi công (`sh.be`, app `admin` của `sh.fe`), `kho/` cho web kho lưu trữ (`kho.be`, app `kho` của `sh.fe`). Hai bên **khác khuôn**:
kho không có Repository / Query / DomainService, nghiệp vụ và truy vấn `KhoDbContext` nằm trong service — đừng áp luật domain của sh sang kho.

1. Phần backend `sh.be` ⇒ [`.claude/be/sh/architecture/`](../../be/sh/architecture/README.md): đọc `README.md` trước,
   rồi đúng file của tầng định sửa. Sửa code bất kỳ ⇒ đọc thêm
   [`07-conventions.md`](../../be/sh/architecture/07-conventions.md). Viết comment, khai hằng, tách hàm hoặc đụng base code (BE / FE) ⇒ đọc
   [`quy-uoc-code-chung.md`](../../chung/quy-uoc-code-chung.md).
2. Thêm chức năng hoặc module ⇒ [`08-them-chuc-nang.md`](../../be/sh/architecture/08-them-chuc-nang.md).
3. Phần frontend `sh.fe` ⇒ [`.claude/fe/sh/architecture/`](../../fe/sh/architecture/README.md), quy ước ở
   [`05-conventions.md`](../../fe/sh/architecture/05-conventions.md).
4. Việc **đóng gói TT05** (module Packaging: kiểm tra, dựng SIP / AIP / DIP, METS, EAD, PREMIS) ⇒ làm đủ 5 bước ở
   [`.claude/be/sh/dong-goi/README.md`](../../be/sh/dong-goi/README.md) mục "Luật bắt buộc": đọc 11 file → đọc trang gốc
   của thông tư (`tai-lieu/TT05-2025-TT-BNV.txt`) → đọc gói mẫu `goi-mau/` → plan có nguồn từng luật → review rồi
   mới code. Luật không có nguồn ⇒ hỏi người dùng, **cấm tự quyết**.
5. Phần kho `kho.be` / app `kho` ⇒ [`.claude/be/kho/`](../../be/kho/plans/dung-base-kho/README.md) và
   [`.claude/fe/kho/`](../../fe/kho/plans/dung-base-kho-fe.plan.md) (khi có `architecture/` của kho thì đọc nó trước plan).

## Pha 1 — Hỏi đúng một lượt

- Trước khi bắt tay, gom **TẤT CẢ** câu hỏi còn treo rồi hỏi **cùng một lượt** (một lời gọi `AskUserQuestion`,
  tối đa 4 câu).
- **Không** nhỏ giọt mỗi lượt một câu.
- Chỉ hỏi thứ thực sự làm đổi việc mình sẽ làm. Cái nào có mặc định hợp lý thì **tự chọn, nói ra, rồi đi tiếp**.
- Không có gì chặn thì bỏ qua pha này, vào Pha 2 luôn.

Bốn thứ **phải hỏi**, không được tự quyết:

| Thay đổi | Vì sao phải hỏi |
|---|---|
| Schema database (entity, `ShDbContext` / `KhoDbContext`, migration mới) | Đổi DB đang chạy, khó lùi |
| Route, envelope `ApiResponse`, tên trường DTO mà FE đang dùng | Gãy `sh.fe` |
| Key quyền trong `PermissionConstants`, tên role trong `RoleConstants` | Seeder đồng bộ lại quyền, role đang gán bị ảnh hưởng |
| Đổi chiều tham chiếu giữa các project `.csproj` | Phá dependency rule của Clean Architecture |

## Pha 2 — Theo dõi việc hiện rõ

- Chẻ việc thành các bước cụ thể và tạo **task list hiện rõ** để người dùng thấy kế hoạch.
- Đúng **một** việc `in_progress` mỗi lúc; đặt `in_progress` khi bắt đầu, đặt `completed` ngay khi xong.
- Giữ danh sách đúng thực tế — thêm bước phát hiện giữa đường, xoá bước đã vô nghĩa.
- Tick **khi làm xong từng việc**, không dồn tick một lượt ở cuối.
- **Chỉ sửa chỗ cần thiết**: không tự ý đổi tên, dọn code, hay "tiện tay" refactor ngoài yêu cầu. Không sửa base code cho riêng
  một màn, không đổi giao diện / form sẵn có; comment chỉ nói luật nghiệp vụ hoặc lý do kỹ thuật của đúng khối code.

## Pha 3 — Chốt công việc

| Sửa gì | Chốt bằng |
|---|---|
| `sh.be` | `dotnet build sh.be/sh.be.api/sh.be.api.sln` — 0 lỗi, không thêm warning mới |
| Entity, `ShDbContext`, cấu hình EF | Thêm `dotnet ef migrations has-pending-model-changes --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api` — phải là "No changes" trừ khi đã được duyệt đổi schema |
| `sh.fe` | `npm run build` trong `sh.fe/` (app admin: `npm run build:admin`) |
| `kho.be` | `dotnet build kho.be/kho.be.api/kho.be.api.sln`; đổi entity / `KhoDbContext` thì thêm `has-pending-model-changes` với `--project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api` |
| App `kho` | `npm run build:kho`; sửa `lib-components` hoặc `projects/shared/assets` thì build **cả** `build:admin` và `build:kho` |

Rồi trong **cùng task đó**:

1. Sửa tài liệu nào vừa lệch khỏi code — xem [../write-markdown/SKILL.md](../write-markdown/SKILL.md).
2. Nói thẳng phần nào **chưa** làm hoặc **chưa** kiểm được (ví dụ API ghi chưa gọi thử) và vì sao.
3. **Không commit** khi người dùng chưa yêu cầu.

## Gặp bẫy thì ghi lại

Bẫy phát hiện trong lúc làm hoặc lúc review được ghi thành một dòng `Lưu ý:` **ngay trong tài liệu sở hữu chỗ đó**
(không có thư mục bug log riêng): hiện tượng → nguyên nhân gốc → cách tránh. Khuôn ở
[../write-markdown/SKILL.md](../write-markdown/SKILL.md).

## Khi giao việc cho agent

Nhét vào prompt của agent yêu cầu chạy theo **đúng khuôn này**:

1. đọc `.claude/be/sh/architecture/README.md` (phần kho: `.claude/be/kho/`) + file của tầng liên quan trước khi sửa gì,
2. gom mọi câu hỏi trả về **một lượt**, không nhỏ giọt,
3. giữ và báo lại **checklist** việc con, tick từng cái,
4. **ghi bẫy** vào đúng tài liệu sở hữu chỗ đó,
5. chốt bằng build sạch của đúng phần mình sửa, không commit.

## Checklist nhanh

1. Đã đọc tài liệu kiến trúc của phần định sửa?
2. Đã gom và hỏi hết câu hỏi trong một lượt (hoặc xác nhận không cần hỏi)?
3. Có task list hiện rõ, đúng một việc `in_progress`, tick khi xong từng việc?
4. Build sạch, EF không có thay đổi ngoài ý muốn, tài liệu đã cập nhật cùng task?
5. Gặp bẫy nào đã ghi `Lưu ý:` vào đúng tài liệu chưa?
6. Comment mới không chứa số task / case, ngày chốt, lịch sử sửa, `TODO`? Sửa base thì đã build cả app và ghi tài liệu?
