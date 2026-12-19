using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Usage.Dtos.AccessLog;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    public class AccessLogService : BaseService, IAccessLogService
    {
        private readonly IExcelExternal _excelExternal;

        public AccessLogService(KhoDbContext khoDbContext, IMapper mapper, ILogger<AccessLogService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IExcelExternal excelExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _excelExternal = excelExternal;
        }

        // Ghi một lần mở tệp (gọi sau khi đã kiểm quyền, trước khi trả URL); chỗ gọi chỉ đọc nên tự lưu ngay
        public void Add(int action, int dossierId, int? documentId = null)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Add)} action={action}, dossierId={dossierId}, documentId={documentId}, userId={currentUserId}");
            // Chụp mã lúc ghi: hồ sơ đổi mã (thêm phụ tố) về sau thì dòng cũ vẫn đọc đúng mã đã mở
            var fileCode = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => d.FileCode).First();
            var docId = documentId == null ? null : _khoDbContext.ArchiveDocuments.Where(d => d.Id == documentId).Select(d => d.DocId).First();
            var user = _khoDbContext.Users.Where(u => u.Id == currentUserId).Select(u => new { u.FullName, u.UserName }).FirstOrDefault();
            _khoDbContext.AccessLogs.Add(new AccessLog
            {
                UserId = currentUserId,
                UserName = user == null ? null : String.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName,
                Action = action,
                DossierId = dossierId,
                DocumentId = documentId,
                FileCode = fileCode,
                DocId = docId,
                IpAddress = _requestContext.IpAddress,
                CreatedDate = GetVietnamTime(),
            });
            _khoDbContext.SaveChanges();
        }

        // Danh sách nhật ký theo bộ lọc, mới nhất trước
        public PagingResult<ViewAccessLogDto> FindPaging(FindPagingAccessLogDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = BuildQuery(dto);
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            items.ForEach(FillDisplay);
            return new PagingResult<ViewAccessLogDto> { Items = items, TotalItems = total };
        }

        // Người đã có dòng nhật ký: còn tài khoản thì lấy họ tên hiện tại, không còn thì lấy tên chụp ở lần ghi gần nhất
        public List<AccessLogUserDto> FindUsers()
        {
            _logger.LogInformation($"{nameof(FindUsers)}");
            return (from g in (from x in _khoDbContext.AccessLogs
                               where x.UserId != null
                               group x by x.UserId into g
                               select new { UserId = g.Key!, SnapshotName = g.OrderByDescending(x => x.Id).Select(x => x.UserName).FirstOrDefault() })
                    join u in _khoDbContext.Users on g.UserId equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    select new AccessLogUserDto
                    {
                        UserId = g.UserId,
                        UserName = u != null && u.FullName != null && u.FullName != String.Empty ? u.FullName
                            : u != null ? u.UserName! : g.SnapshotName ?? g.UserId,
                    })
                   .OrderBy(u => u.UserName)
                   .ToList();
        }

        // Xuất Excel theo bộ lọc; quá trần thì báo thu hẹp khoảng thay vì dựng tệp quá lớn
        public ExportFileDto Export(FindPagingAccessLogDto dto)
        {
            _logger.LogInformation($"{nameof(Export)} dto={JsonSerializer.Serialize(dto)}");
            var query = BuildQuery(dto);
            var total = query.Count();
            if (total > AccessLogConst.EXPORT_MAX_ROWS)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorAccessLogExportTooMany,
                    String.Format(AccessLogConst.EXPORT_TOO_MANY_FORMAT, FormatCount(total), FormatCount(AccessLogConst.EXPORT_MAX_ROWS)));
            }
            var rows = query.AsEnumerable().Select(x =>
            {
                FillDisplay(x);
                return (IReadOnlyList<string>)[
                    x.CreatedDate.ToString(AccessLogConst.EXPORT_TIME_FORMAT, CultureInfo.InvariantCulture),
                    x.UserName ?? String.Empty,
                    x.Account ?? String.Empty,
                    x.ActionName,
                    x.FileCode,
                    x.DocId ?? String.Empty,
                    x.IpAddress ?? String.Empty,
                ];
            });
            var today = GetVietnamTime();
            var fileName = String.Format(AccessLogConst.EXPORT_FILE_NAME_FORMAT,
                (dto.FromDate ?? today).ToString(AccessLogConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture),
                (dto.ToDate ?? today).ToString(AccessLogConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture));
            return _excelExternal.CreateTable(fileName, AccessLogConst.EXPORT_SHEET_NAME, AccessLogConst.EXPORT_HEADERS, rows);
        }

        // Truy vấn theo bộ lọc (khoảng ngày tính trọn ngày, mã hồ sơ chứa chuỗi), mới nhất trước
        private IQueryable<ViewAccessLogDto> BuildQuery(FindPagingAccessLogDto dto)
        {
            if (dto.FromDate != null && dto.ToDate != null && dto.FromDate.Value.Date > dto.ToDate.Value.Date)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorAccessLogDateRangeInvalid);
            }
            var fromDate = dto.FromDate?.Date;
            var toDateExclusive = dto.ToDate?.Date.AddDays(1);
            var fileCode = dto.FileCode?.Trim();
            return from x in _khoDbContext.AccessLogs
                   join u in _khoDbContext.Users on x.UserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   where (fromDate == null || x.CreatedDate >= fromDate)
                       && (toDateExclusive == null || x.CreatedDate < toDateExclusive)
                       && (String.IsNullOrEmpty(dto.UserId) || x.UserId == dto.UserId)
                       && (dto.Action == null || x.Action == dto.Action)
                       && (String.IsNullOrEmpty(fileCode) || x.FileCode.Contains(fileCode))
                   orderby x.CreatedDate descending, x.Id descending
                   select new ViewAccessLogDto
                   {
                       Id = x.Id,
                       CreatedDate = x.CreatedDate,
                       UserId = x.UserId,
                       UserName = x.UserName,
                       Account = u != null ? u.UserName : null,
                       Action = x.Action,
                       DossierId = x.DossierId,
                       DocumentId = x.DocumentId,
                       FileCode = x.FileCode,
                       DocId = x.DocId,
                       IpAddress = x.IpAddress,
                   };
        }

        // "100.000": nhóm nghìn bằng dấu chấm như cách viết số tiếng Việt
        private static string FormatCount(int count)
        {
            return count.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
        }

        // Tên hành động và phần mã văn bản sau mã hồ sơ, tính sau khi đọc
        private static void FillDisplay(ViewAccessLogDto item)
        {
            item.ActionName = AccessLogConst.ACTION_NAMES.GetValueOrDefault(item.Action, item.Action.ToString(CultureInfo.InvariantCulture));
            item.DocIdSuffix = item.DocId != null && item.DocId.StartsWith(item.FileCode + ".", StringComparison.Ordinal)
                ? item.DocId[item.FileCode.Length..]
                : item.DocId;
        }
    }
}
