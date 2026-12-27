using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class SearchIndexJob : BaseService
    {
        private readonly ISearchIndexService _searchIndexService;

        public SearchIndexJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchIndexJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchIndexService = searchIndexService;
        }

        // Mỗi phút: đưa hồ sơ vừa đổi lên máy chủ tìm kiếm
        public async Task ExecuteAsync()
        {
            await _searchIndexService.IndexQueuedDossiers();
        }
    }
}
