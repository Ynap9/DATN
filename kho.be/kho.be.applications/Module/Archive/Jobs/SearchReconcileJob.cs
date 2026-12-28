using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class SearchReconcileJob : BaseService
    {
        private readonly ISearchIndexService _searchIndexService;

        public SearchReconcileJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchReconcileJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchIndexService = searchIndexService;
        }

        // Mỗi đêm: so chỉ mục tìm kiếm với DB
        public void Execute()
        {
            _searchIndexService.Reconcile();
        }
    }
}
