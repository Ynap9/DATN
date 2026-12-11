using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Core.Dtos.AuditLog;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Implements
{
    public class AuditLogService : BaseService, IAuditLogService
    {
        public AuditLogService(KhoDbContext khoDbContext, IMapper mapper, ILogger<AuditLogService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Phân trang nhật ký, mới nhất trước; tìm theo hành động / nội dung / tên người làm
        public PagingResult<ViewAuditLogDto> FindPaging(FindPagingAuditLogDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from a in _khoDbContext.AuditLogs
                        join u in _khoDbContext.Users on a.UserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where (string.IsNullOrEmpty(dto.Keyword)
                                || a.Action.Contains(dto.Keyword)
                                || a.Content.Contains(dto.Keyword)
                                || (u != null && (u.UserName!.Contains(dto.Keyword) || u.FullName.Contains(dto.Keyword))))
                            && (string.IsNullOrEmpty(dto.UserId) || a.UserId == dto.UserId)
                            && (string.IsNullOrEmpty(dto.ActionType) || a.ActionType == dto.ActionType)
                            && (string.IsNullOrEmpty(dto.Source) || a.Source.Contains(dto.Source))
                            && (dto.FromDate == null || a.CreatedDate >= dto.FromDate)
                            && (dto.ToDate == null || a.CreatedDate <= dto.ToDate)
                        orderby a.CreatedDate descending, a.Id descending
                        select new ViewAuditLogDto
                        {
                            Id = a.Id,
                            UserId = a.UserId,
                            UserName = u != null ? u.UserName : null,
                            FullName = u != null ? u.FullName : null,
                            Action = a.Action,
                            ActionType = a.ActionType,
                            Source = a.Source,
                            ContentType = a.ContentType,
                            CreatedDate = a.CreatedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<ViewAuditLogDto> { Items = items, TotalItems = total };
        }

        // Chi tiết một dòng nhật ký kèm dữ liệu cũ / mới
        public FindAuditLogByIdDto FindById(long id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            return (from a in _khoDbContext.AuditLogs
                    join u in _khoDbContext.Users on a.UserId equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    where a.Id == id
                    select new FindAuditLogByIdDto
                    {
                        Id = a.Id,
                        UserId = a.UserId,
                        UserName = u != null ? u.UserName : null,
                        FullName = u != null ? u.FullName : null,
                        Action = a.Action,
                        ActionType = a.ActionType,
                        Content = a.Content,
                        OldData = a.OldData,
                        NewData = a.NewData,
                        Source = a.Source,
                        ContentType = a.ContentType,
                        CreatedDate = a.CreatedDate,
                    }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.CoreErrorAuditLogNotFound);
        }

        // Ghi một dòng nhật ký riêng (đăng nhập dùng)
        public void Create(CreateAuditLogDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} action={dto.Action}, actionType={dto.ActionType}, userId={dto.UserId}");
            AddAuditLog(dto.Action, dto.ActionType, dto.Content, dto.OldData, dto.NewData, dto.UserId);
            _khoDbContext.SaveChanges();
        }
    }
}
