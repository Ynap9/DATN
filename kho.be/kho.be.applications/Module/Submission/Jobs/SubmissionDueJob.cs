using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Submission.Jobs
{
    public class SubmissionDueJob : BaseService
    {
        private readonly ISubmissionDueService _dueService;

        public SubmissionDueJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionDueJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISubmissionDueService dueService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _dueService = dueService;
        }

        // Chạy đầu tháng (TT05 Đ20.2, NĐ 113 Đ17.7): nhắc cơ quan sắp / quá hạn nộp vào lưu trữ lịch sử mà chưa có đăng ký
        public async Task ExecuteAsync()
        {
            var result = await _dueService.RemindDue();
            _logger.LogInformation($"{nameof(ExecuteAsync)} agencies={result.AgencyCount}, users={result.NotifiedUserCount}, mails={result.MailSentCount}");
        }
    }
}
