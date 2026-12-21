# Quy ước và cách thêm chức năng

> **Phần 6/10** · trước: [05-ha-tang.md](05-ha-tang.md) · tiếp: [07-module-nghiep-vu.md](07-module-nghiep-vu.md) · mục lục: [README.md](README.md)

Quy ước chung hai bên (comment, hằng, transaction, async): [../../../chung/quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md).
Phần dưới chỉ ghi điều riêng của kho.be.

## Quy ước

- Hằng đặt ở `kho.be.shared/Constants/<Module>`, không khai `private const` trong service.
- Mỗi method public trong service có một dòng `//` tóm tắt. Comment chỉ nói luật nghiệp vụ hoặc lý do kỹ thuật, không ghi số task.
- Không xé hàm chỉ để đặt tên; tách khi có từ hai chỗ gọi.
- Mã lỗi: căn bản 1–99 và 400–500, Auth 101–199, Core 201–299 (204, 216 cho đọc Excel); nghiệp vụ kho từ 1001 (thu nộp 1001–1999,
  bảo quản 2001–2999, sử dụng 3001–3999, huỷ / danh mục 4001–4999); ký số 5001–5999, đóng gói 6001–6999, giữ số đuôi của sh
  (`619` → `5619`, `704` → `6704`). Câu mặc định khai ở `ErrorMessages`. FE so mã nào thì hằng FE phải theo số của kho.
- DTO đặt tên theo việc: `CreateXDto`, `UpdateXDto`, `FindPagingXDto : BaseRequestPagingDto`, `ViewXDto`, `FindXByIdDto`.
- Mỗi DTO một file, tên file trùng tên class (như SMS `thongbao.be.application/*/Dtos/<DoiTuong>/` và e.huce `controller.md`). Chỉ class con dùng làm kiểu thuộc tính của DTO gốc mới nằm chung file; không gom nhiều DTO rời vào một tệp `XDtos.cs`. Kiểu chỉ dùng trong truy vấn của service cũng là DTO riêng file, không viết class lồng trong service.
- Ngày giờ lưu theo giờ Việt Nam (`GetVietnamTime()`), như sh.be.

## Thêm một chức năng mới

1. **Entity**: `kho.be.domain/Module/<Module>/Entities/X.cs` theo khuôn ở [02-domain-data.md](02-domain-data.md), schema lấy từ
   `DbSchemas`.
2. **DbContext**: thêm `DbSet<X> Xs` vào `KhoDbContext`. Có xoá mềm thì thêm `HasQueryFilter`, mặc định `Deleted`, `CreatedDate`.
3. **Migration**: `dotnet ef migrations add Add_X ...`, đọc file sinh ra (chỉ bảng của mình), rồi `database update` và
   `has-pending-model-changes`.
4. **DTO**: `kho.be.applications/Module/<Module>/Dtos/X/`.
5. **Service**: interface `Module/<Module>/Interfaces/IXService.cs`, cài đặt `Implements/XService.cs` kế thừa `BaseService`. Đăng ký
   `AddScoped<IXService, XService>()` trong `Program.cs`.
6. **Controller**: `kho.be.api/Controllers/Module/<Module>/XController.cs`; module mới thì thêm vào `SwaggerConstants.MODULES`.
7. **Quyền**: key ở `PermissionConstants` (`Menu.<Module>.X`, `Function.<Module>.X.View`...), dòng mới trong
   `SeedPermission.DefaultPermissions`, gắn `[Permission(...)]` lên action.
8. **Seed / vai trò**: vai trò nghiệp vụ mới thì thêm vào `SeedRole.DefaultRoles`, và cấp quyền mặc định cho nó nếu cần.
9. **Mã lỗi**: thêm vào `ErrorCodes` theo dải của module, kèm câu ở `ErrorMessages`.
10. **Kiểm**: `dotnet build kho.be/kho.be.api/kho.be.api.sln`, chạy API, gọi qua Swagger bằng token admin.

Việc nặng hoặc lâu (giải nén gói, kiểm XSD, sao lưu) chạy thành tác vụ nền theo [03-applications.md](03-applications.md#tác-vụ-nền).
