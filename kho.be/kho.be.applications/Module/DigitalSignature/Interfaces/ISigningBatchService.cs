using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    public interface ISigningBatchService
    {
        PagingResult<GetListSigningBatchDto> FindPaging(FindPagingSigningBatchDto dto);
        FindSigningBatchByIdDto Find(int id);
        FindSigningBatchByIdDto? FindRunning();
        List<GetListSigningBatchFileDto> GetFiles(int id);
        FindSigningBatchByIdDto Create(CreateSigningBatchDto dto);
        Task<FindSigningBatchByIdDto> AddFiles(int id, AddFilesSigningBatchDto dto);
        Task<FindSigningBatchByIdDto> RemoveFile(int id, int fileId);
        Task<FindSigningBatchByIdDto> OpenSession(int id, OpenSessionSigningBatchDto dto);
        void CloseSession(int id);
        FindSigningBatchByIdDto Start(int id);
        FindSigningBatchByIdDto Pause(int id);
        Task<FindSigningBatchByIdDto> Cancel(int id);
        SigningBatchProgressDto GetProgress(int id);
        Task<List<SignatureRequestDto>> TakeRequests(int id, CancellationToken cancellationToken);
        Task<List<SignatureRequestDto>> SubmitSignatures(int id, List<SignatureResultDto> results, CancellationToken cancellationToken);
        string GetSignedFileUrl(int id, int fileId);
        Task<ExportFileDto> GetSourceFile(int id, int fileId, CancellationToken cancellationToken);
        Task Delete(int id);
        ViewSigningBatchZipJobDto CreateZipJob(int id);
        ViewSigningBatchZipJobDto FindZipJob(string jobId);
    }
}
