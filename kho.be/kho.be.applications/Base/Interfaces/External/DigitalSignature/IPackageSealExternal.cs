using kho.be.applications.Base.Dtos.DigitalSignature;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface IPackageSealExternal
    {
        Task<PackageSealDto> CreateAsync(List<string> sha256s, CancellationToken cancellationToken);
        // Mã băm SHA-256 (chữ hoa) của các tệp mà niêm phong chứng minh được; niêm phong hỏng hoặc không tin cậy thì rỗng
        HashSet<string> FindSealedHashes(string evidence);
    }
}
