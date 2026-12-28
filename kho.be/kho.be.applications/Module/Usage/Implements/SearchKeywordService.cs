using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Usage.Dtos.SearchKeyword;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Search;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace kho.be.applications.Module.Usage.Implements
{
    // Từ khoá người dùng đã tìm: lưu để đối soát và gợi ý từ hay tìm. Không ghi từ khoá vào log ứng dụng
    public class SearchKeywordService : BaseService, ISearchKeywordService
    {
        private readonly IPermissionService _permissionService;
        private readonly IExcelExternal _excelExternal;

        public SearchKeywordService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchKeywordService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IExcelExternal excelExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _excelExternal = excelExternal;
        }

        // Gọi sau khi đã có kết quả tìm; ghi lỗi thì người dùng vẫn phải nhận được kết quả
        public void Add(string? keyword, int searchTab, int pageNumber, int resultCount)
        {
            _logger.LogInformation($"{nameof(Add)} searchTab={searchTab}, page={pageNumber}, resultCount={resultCount}");
            if (String.IsNullOrWhiteSpace(keyword) || pageNumber > 1)
            {
                return;
            }
            try
            {
                var userId = getCurrentUserId();
                var now = GetVietnamTime();
                var text = StringUtils.Truncate(VietnameseTextUtils.CollapseSpaces(keyword), SearchKeywordConst.KEYWORD_MAX_LENGTH);
                var normalized = VietnameseTextUtils.NormalizeKeyword(text);
                var duplicateFrom = now.AddMinutes(-SearchKeywordConst.DUPLICATE_MINUTES);
                if (_khoDbContext.SearchKeywordLogs.Any(x => x.UserId == userId && x.CreatedDate >= duplicateFrom && x.SearchTab == searchTab && x.KeywordNormalized == normalized))
                {
                    return;
                }
                var user = _khoDbContext.Users.Where(u => u.Id == userId).Select(u => new { u.FullName, u.UserName }).FirstOrDefault();
                _khoDbContext.SearchKeywordLogs.Add(new SearchKeywordLog
                {
                    Keyword = text,
                    KeywordNormalized = normalized,
                    Audience = FindCurrentAudience(),
                    UserId = userId,
                    UserName = user == null ? null : String.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName,
                    SearchTab = searchTab,
                    ResultCount = resultCount,
                    CreatedDate = now,
                });
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Add)} searchTab={searchTab}");
            }
        }

        // Từ hay tìm bắt đầu bằng chữ đang gõ, chỉ lấy của nhóm người đang tìm; hiện cách viết được dùng nhiều nhất
        public List<string> FindPopular(string keyword)
        {
            _logger.LogInformation($"{nameof(FindPopular)}");
            var audience = FindCurrentAudience();
            var normalized = VietnameseTextUtils.NormalizeKeyword(keyword);
            var popular = _khoDbContext.SearchKeywordLogs
                .Where(x => x.Audience == audience && x.ResultCount > 0 && x.KeywordNormalized.StartsWith(normalized))
                .GroupBy(x => x.KeywordNormalized)
                .Select(g => new { Normalized = g.Key, UserCount = g.Select(x => x.UserId).Distinct().Count() })
                .Where(g => g.UserCount >= SearchKeywordConst.POPULAR_MIN_USERS)
                .OrderByDescending(g => g.UserCount).ThenBy(g => g.Normalized)
                .Take(SearchKeywordConst.SUGGEST_MAX_POPULAR)
                .Select(g => g.Normalized)
                .ToList();
            var spellings = _khoDbContext.SearchKeywordLogs
                .Where(x => x.Audience == audience && popular.Contains(x.KeywordNormalized))
                .GroupBy(x => new { x.KeywordNormalized, x.Keyword })
                .Select(g => new { g.Key.KeywordNormalized, g.Key.Keyword, Count = g.Count() })
                .AsEnumerable().ToLookup(x => x.KeywordNormalized);
            return popular.Select(text => spellings[text].MaxBy(x => x.Count)!.Keyword).ToList();
        }

        public PagingResult<ViewSearchKeywordDto> FindPaging(FindPagingSearchKeywordDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} fromDate={dto.FromDate:yyyyMMdd}, toDate={dto.ToDate:yyyyMMdd}, userId={dto.UserId}, audience={dto.Audience}, page={dto.PageNumber}");
            var query = BuildQuery(dto);
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            items.ForEach(FillDisplay);
            return new PagingResult<ViewSearchKeywordDto> { Items = items, TotalItems = total };
        }

        // Còn tài khoản thì lấy họ tên hiện tại, không còn thì lấy tên chụp ở lần tìm gần nhất
        public List<SearchKeywordUserDto> FindUsers()
        {
            _logger.LogInformation($"{nameof(FindUsers)}");
            return (from g in (from x in _khoDbContext.SearchKeywordLogs
                               where x.UserId != null
                               group x by x.UserId into g
                               select new { UserId = g.Key!, SnapshotName = g.OrderByDescending(x => x.Id).Select(x => x.UserName).FirstOrDefault() })
                    join u in _khoDbContext.Users on g.UserId equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    select new SearchKeywordUserDto
                    {
                        UserId = g.UserId,
                        UserName = u != null && u.FullName != null && u.FullName != String.Empty ? u.FullName
                            : u != null ? u.UserName! : g.SnapshotName ?? g.UserId,
                    })
                   .OrderBy(u => u.UserName)
                   .ToList();
        }

        public ExportFileDto Export(FindPagingSearchKeywordDto dto)
        {
            _logger.LogInformation($"{nameof(Export)} fromDate={dto.FromDate:yyyyMMdd}, toDate={dto.ToDate:yyyyMMdd}, userId={dto.UserId}, audience={dto.Audience}");
            var query = BuildQuery(dto);
            if (query.Count() > SearchKeywordConst.EXPORT_MAX_ROWS)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchKeywordExportTooMany);
            }
            var rows = query.AsEnumerable().Select(x =>
            {
                FillDisplay(x);
                return (IReadOnlyList<string>)[
                    x.CreatedDate.ToString(SearchKeywordConst.EXPORT_TIME_FORMAT, CultureInfo.InvariantCulture),
                    x.UserName ?? String.Empty,
                    x.Account ?? String.Empty,
                    x.AudienceName,
                    x.Keyword,
                    x.SearchTabName,
                    x.ResultCount.ToString(CultureInfo.InvariantCulture),
                ];
            });
            var today = GetVietnamTime();
            var fileName = String.Format(SearchKeywordConst.EXPORT_FILE_NAME_FORMAT,
                (dto.FromDate ?? today).ToString(SearchKeywordConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture),
                (dto.ToDate ?? today).ToString(SearchKeywordConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture));
            return _excelExternal.CreateTable(fileName, SearchKeywordConst.EXPORT_SHEET_NAME, SearchKeywordConst.EXPORT_HEADERS, rows);
        }

        public void PurgeExpired()
        {
            var createdBefore = GetVietnamTime().AddMonths(-SearchKeywordConst.RETENTION_MONTHS);
            var deletedCount = _khoDbContext.SearchKeywordLogs.Where(x => x.CreatedDate < createdBefore).ExecuteDelete();
            _logger.LogInformation($"{nameof(PurgeExpired)} createdBefore={createdBefore:yyyyMMddHHmm}, deletedCount={deletedCount}");
        }

        // Xét theo quyền chứ không theo màn đang dùng: cán bộ mở màn tra cứu của độc giả thì vẫn là cán bộ
        private int FindCurrentAudience()
        {
            return _permissionService.HasAnyPermission(getCurrentUserId(), [PermissionConstants.FUNCTION_ARCHIVE_VIEW])
                ? SearchKeywordConst.AUDIENCE_STAFF
                : SearchKeywordConst.AUDIENCE_READER;
        }

        // Khoảng ngày tính trọn ngày, từ khoá khớp không phân biệt dấu, mới nhất trước
        private IQueryable<ViewSearchKeywordDto> BuildQuery(FindPagingSearchKeywordDto dto)
        {
            if (dto.FromDate != null && dto.ToDate != null && dto.FromDate.Value.Date > dto.ToDate.Value.Date)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorSearchKeywordDateRangeInvalid);
            }
            var fromDate = dto.FromDate?.Date;
            var toDateExclusive = dto.ToDate?.Date.AddDays(1);
            var keyword = VietnameseTextUtils.NormalizeKeyword(dto.Keyword ?? String.Empty);
            return from x in _khoDbContext.SearchKeywordLogs
                   join u in _khoDbContext.Users on x.UserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   where (fromDate == null || x.CreatedDate >= fromDate)
                       && (toDateExclusive == null || x.CreatedDate < toDateExclusive)
                       && (String.IsNullOrEmpty(dto.UserId) || x.UserId == dto.UserId)
                       && (dto.Audience == null || x.Audience == dto.Audience)
                       && (keyword == String.Empty || x.KeywordNormalized.Contains(keyword))
                   orderby x.CreatedDate descending, x.Id descending
                   select new ViewSearchKeywordDto
                   {
                       Id = x.Id,
                       CreatedDate = x.CreatedDate,
                       UserName = x.UserName,
                       Account = u != null ? u.UserName : null,
                       Audience = x.Audience,
                       Keyword = x.Keyword,
                       SearchTab = x.SearchTab,
                       ResultCount = x.ResultCount,
                   };
        }

        private static void FillDisplay(ViewSearchKeywordDto item)
        {
            item.AudienceName = SearchKeywordConst.AUDIENCE_NAMES.GetValueOrDefault(item.Audience, String.Empty);
            item.SearchTabName = SearchKeywordConst.TAB_NAMES.GetValueOrDefault(item.SearchTab, String.Empty);
        }
    }
}
