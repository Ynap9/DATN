using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;

namespace sh.be.applications.Module.DigitalSignature.Interfaces.Queries
{
    // Cổng đọc dữ liệu văn bản của dự án cho lô ký, Construction triển khai trên cùng ShDbContext
    public interface ISigningSourceQuery
    {
        // Dự án đang nghiệm thu / đã xong; leaderUserId null = mọi dự án (Admin), có giá trị = chỉ dự án người đó là Leader đang hoạt động
        Task<List<GetListSignableProjectDto>> FindSignableProjects(string? leaderUserId);
        // Văn bản chưa xoá, có link PDF, chưa có bản ký, theo Id tăng dần
        Task<List<GetListProjectSigningDocumentDto>> FindUnsignedDocuments(int projectId);
        // Link PDF hiện tại của văn bản; null khi văn bản không còn
        Task<string?> FindFileUrl(int submissionId);
    }
}
