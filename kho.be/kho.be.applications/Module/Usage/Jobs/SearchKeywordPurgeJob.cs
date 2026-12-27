using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Usage.Jobs
{
    public class SearchKeywordPurgeJob : BaseService
    {
        private readonly ISearchKeywordService _searchKeywordService;

        public SearchKeywordPurgeJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchKeywordPurgeJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchKeywordService searchKeywordService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchKeywordService = searchKeywordService;
        }

        // Hằng ngày: xoá cứng từ khoá quá hạn lưu
        public void Execute()
        {
            _searchKeywordService.PurgeExpired();
        }
    }
}
