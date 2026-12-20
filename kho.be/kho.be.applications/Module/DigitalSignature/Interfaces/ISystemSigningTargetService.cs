using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    // Đối tượng nhận bản đã ký, đăng ký keyed theo RefType (SystemSigningConst.REF_TYPE_*); lưu bằng KhoDbContext của phiên
    // trong một lần SaveChanges để dòng nối (đã đánh dấu Đã giao) lưu cùng thay đổi của đối tượng
    public interface ISystemSigningTargetService
    {
        Task ApplyAsync(int refId, SignedFileDto signedFile);
    }
}
