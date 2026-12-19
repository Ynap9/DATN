using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Disposal.Jobs
{
    public class DisposalScanJob : BaseService
    {
        private readonly IDisposalListService _disposalListService;

        public DisposalScanJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<DisposalScanJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IDisposalListService disposalListService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _disposalListService = disposalListService;
        }

        // Chạy 01/01 hằng năm (TT05 Đ48.3): đưa hồ sơ, tài liệu hết hạn tới hết năm trước vào danh mục năm nay
        public async Task ExecuteAsync()
        {
            var result = await _disposalListService.ScanExpired();
            _logger.LogInformation($"{nameof(ExecuteAsync)} listYear={result.ListYear}, dossiers={result.ExpiredDossierCount}, documents={result.ExpiredDocumentCount}, duplicates={result.DuplicateDossierCount}");
        }
    }
}
