using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class SignatureCheckJob : BaseService
    {
        private readonly ISignatureCheckService _signatureCheckService;

        public SignatureCheckJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SignatureCheckJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISignatureCheckService signatureCheckService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _signatureCheckService = signatureCheckService;
        }

        // Hằng tháng (NĐ 113 Đ16.6): tạo lượt kiểm chữ ký số của mọi văn bản đang lưu
        public Task ExecuteAsync()
        {
            _signatureCheckService.StartScheduled();
            return Task.CompletedTask;
        }
    }
}
