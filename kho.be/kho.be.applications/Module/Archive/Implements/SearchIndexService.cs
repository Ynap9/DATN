using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class SearchIndexService : BaseService, ISearchIndexService
    {
        public SearchIndexService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchIndexService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Không SaveChanges, người gọi lưu cùng thay đổi của hồ sơ: việc lỗi thì không có dòng thừa, việc xong thì không sót dòng
        public void Enqueue(int dossierId)
        {
            var now = GetVietnamTime();
            _khoDbContext.SearchOutboxes.Add(new SearchOutbox
            {
                DossierId = dossierId,
                CreatedDate = now,
                NextAttemptDate = now,
            });
        }

        // Xoá cứng ngay chữ của văn bản bị huỷ, không chờ lần lưu của người gọi: như tệp, chữ phải mất trước khi dòng được ghi là đã huỷ
        public void DeletePageTexts(List<int> documentIds)
        {
            _logger.LogInformation($"{nameof(DeletePageTexts)} documentIds={JsonSerializer.Serialize(documentIds)}");
            _khoDbContext.DocumentPageTexts.Where(t => documentIds.Contains(t.DocumentId)).ExecuteDelete();
        }
    }
}
