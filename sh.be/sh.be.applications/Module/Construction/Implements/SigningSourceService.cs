using Microsoft.Extensions.Logging;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.shared.Constants.Construction;

namespace sh.be.applications.Module.Construction.Implements
{
    // Luật phía văn bản khi lô ký theo dự án ký xong một file
    public class SigningSourceService : ISigningSourceService
    {
        private readonly ISubmissionRepository _submissionRepository;
        private readonly ILogger<SigningSourceService> _logger;

        public SigningSourceService(ISubmissionRepository submissionRepository, ILogger<SigningSourceService> logger)
        {
            _submissionRepository = submissionRepository;
            _logger = logger;
        }

        // Đánh dấu đã ký mọi văn bản cùng dự án và cùng link PDF với văn bản đại diện, chỉ khi dự án còn đang nghiệm thu / đã xong
        public Task<int> MarkSigned(int representativeSubmissionId, int signingBatchId, string signedObjectKey, DateTime signedDate)
        {
            _logger.LogInformation($"{nameof(MarkSigned)}, submissionId={representativeSubmissionId}, signingBatchId={signingBatchId}");
            return _submissionRepository.MarkSignedByFileUrlAsync(representativeSubmissionId, signingBatchId, signedObjectKey, signedDate, ProjectConst.SIGNABLE_STATUSES);
        }

        // Lô bị xoá thì bản ký bị xoá theo, văn bản không còn được coi là đã ký
        public Task<int> ClearSigned(int signingBatchId)
        {
            _logger.LogInformation($"{nameof(ClearSigned)}, signingBatchId={signingBatchId}");
            return _submissionRepository.ClearSignedBySigningBatchAsync(signingBatchId);
        }
    }
}
