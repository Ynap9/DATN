using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Usage.Dtos.Ledger;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    // Bốn sổ phục vụ độc giả (TT06/2025 Đ21.1c, 21.2a, 24.3; mẫu PL VI, VIII): quản lý trên hệ thống nên sổ chỉ là màn xem + xuất
    // từ Reader / UsageRequest / UsageCopy, không có bảng riêng. Màn xem mới nhất trước, bản xuất theo thứ tự thời gian như sổ giấy
    public class LedgerService : BaseService, ILedgerService
    {
        private readonly IExcelExternal _excelExternal;

        public LedgerService(KhoDbContext khoDbContext, IMapper mapper, ILogger<LedgerService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IExcelExternal excelExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _excelExternal = excelExternal;
        }

        public PagingResult<ReaderLedgerDto> FindReaderLedger(FindPagingLedgerDto dto)
        {
            _logger.LogInformation($"{nameof(FindReaderLedger)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = GetRange(dto.FromDate, dto.ToDate);
            var query = ReaderLedgerQuery(start, end).OrderByDescending(r => r.ReviewedDate).ThenByDescending(r => r.Id);
            return new PagingResult<ReaderLedgerDto> { Items = query.Paging(dto).ToList(), TotalItems = query.Count() };
        }

        public PagingResult<RequestLedgerDto> FindReadRequestLedger(FindPagingLedgerDto dto)
        {
            _logger.LogInformation($"{nameof(FindReadRequestLedger)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = GetRange(dto.FromDate, dto.ToDate);
            var query = RequestLedgerQuery(UsageRequestConst.KIND_READ, start, end).OrderByDescending(r => r.ReceivedDate).ThenByDescending(r => r.Id);
            var items = query.Paging(dto).ToList();
            FillRequestDetails(items);
            return new PagingResult<RequestLedgerDto> { Items = items, TotalItems = query.Count() };
        }

        public PagingResult<RequestLedgerDto> FindCopyRequestLedger(FindPagingLedgerDto dto)
        {
            _logger.LogInformation($"{nameof(FindCopyRequestLedger)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = GetRange(dto.FromDate, dto.ToDate);
            var query = RequestLedgerQuery(UsageRequestConst.KIND_COPY, start, end).OrderByDescending(r => r.ReceivedDate).ThenByDescending(r => r.Id);
            var items = query.Paging(dto).ToList();
            FillRequestDetails(items);
            return new PagingResult<RequestLedgerDto> { Items = items, TotalItems = query.Count() };
        }

        public PagingResult<AuthLedgerDto> FindAuthLedger(FindPagingLedgerDto dto)
        {
            _logger.LogInformation($"{nameof(FindAuthLedger)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = GetRange(dto.FromDate, dto.ToDate);
            var query = AuthLedgerQuery(start, end).OrderByDescending(c => c.SignedDate).ThenByDescending(c => c.Id);
            var items = query.Paging(dto).ToList();
            FillDocumentNames(items);
            return new PagingResult<AuthLedgerDto> { Items = items, TotalItems = query.Count() };
        }

        // Sheet bìa (cơ quan chủ quản, tên lưu trữ lấy từ chữ đã khai ở mẫu Quyết định phê duyệt; địa danh người xuất nhập) + sheet sổ
        public ExportFileDto Export(ExportLedgerDto dto)
        {
            _logger.LogInformation($"{nameof(Export)} dto={JsonSerializer.Serialize(dto)}");
            if (!LedgerConst.KIND_TITLES.ContainsKey(dto.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.LedgerErrorKindInvalid);
            }
            var placeName = dto.PlaceName?.Trim();
            if (String.IsNullOrEmpty(placeName))
            {
                throw new UserFriendlyException(ErrorCodes.LedgerErrorPlaceNameRequired);
            }
            if (placeName.Length > LedgerConst.PLACE_NAME_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.LedgerErrorPlaceNameTooLong);
            }
            var (start, end) = GetRange(dto.FromDate, dto.ToDate);
            var total = dto.Kind switch
            {
                LedgerConst.KIND_READER => ReaderLedgerQuery(start, end).Count(),
                LedgerConst.KIND_AUTH => AuthLedgerQuery(start, end).Count(),
                _ => RequestLedgerQuery(dto.Kind == LedgerConst.KIND_READ_REQUEST ? UsageRequestConst.KIND_READ : UsageRequestConst.KIND_COPY, start, end).Count(),
            };
            if (total > LedgerConst.EXPORT_MAX_ROWS)
            {
                throw new UserFriendlyException(ErrorCodes.LedgerErrorExportTooMany,
                    String.Format(LedgerConst.EXPORT_TOO_MANY_FORMAT, total, LedgerConst.EXPORT_MAX_ROWS));
            }

            List<IReadOnlyList<string>> rows;
            if (dto.Kind == LedgerConst.KIND_READER)
            {
                rows = ReaderLedgerQuery(start, end).OrderBy(r => r.ReviewedDate).ThenBy(r => r.Id).AsEnumerable()
                    .Select((r, index) => (IReadOnlyList<string>)[
                        (index + 1).ToString(CultureInfo.InvariantCulture),
                        r.ReviewedDate?.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
                        r.FullName,
                        r.NationalityName,
                        r.IdentityNo,
                        r.Organization ?? String.Empty,
                        r.ResearchTopic ?? String.Empty,
                        String.Join(LedgerConst.LINE_SEPARATOR, new[] { r.Address, r.PhoneNumber }.Where(v => !String.IsNullOrWhiteSpace(v))),
                        r.Note ?? String.Empty,
                    ])
                    .ToList();
            }
            else if (dto.Kind == LedgerConst.KIND_AUTH)
            {
                var items = AuthLedgerQuery(start, end).OrderBy(c => c.SignedDate).ThenBy(c => c.Id).ToList();
                FillDocumentNames(items);
                rows = items.Select(c => (IReadOnlyList<string>)[
                        c.AuthNo,
                        c.SignedDate.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture),
                        c.DocumentName,
                        c.RequestCode,
                        c.SignerName ?? String.Empty,
                        c.Note ?? String.Empty,
                    ])
                    .ToList();
            }
            else
            {
                var isRead = dto.Kind == LedgerConst.KIND_READ_REQUEST;
                var items = RequestLedgerQuery(isRead ? UsageRequestConst.KIND_READ : UsageRequestConst.KIND_COPY, start, end)
                    .OrderBy(r => r.ReceivedDate).ThenBy(r => r.Id).ToList();
                FillRequestDetails(items);
                rows = items.Select(r => isRead
                        ? (IReadOnlyList<string>)[
                            r.Code,
                            r.ReceivedDate.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture),
                            r.ReaderName ?? String.Empty,
                            r.FondsText,
                            r.FileCodes,
                            r.DossierCount.ToString(CultureInfo.InvariantCulture),
                        ]
                        : [
                            r.Code,
                            r.ReceivedDate.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture),
                            r.ReaderName ?? String.Empty,
                            r.FondsText,
                            r.TotalPages.ToString(CultureInfo.InvariantCulture),
                            r.AuthTypeText,
                            r.CopyFormatText,
                            r.Note ?? String.Empty,
                        ])
                    .ToList();
            }

            var templateJson = _khoDbContext.FormTemplates.AsNoTracking()
                .Where(t => t.Code == FormTemplateConst.CODE_QD_PHEDUYET).Select(t => t.TextValuesJson).FirstOrDefault();
            var texts = String.IsNullOrEmpty(templateJson) ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(templateJson) ?? [];
            var coverTopLines = new[] { FormTemplateConst.TEXT_GOVERNING_BODY, FormTemplateConst.TEXT_ARCHIVE_NAME }
                .Select(key => texts.GetValueOrDefault(key) is { Length: > 0 } value ? value : FormTemplateConst.TEXT_DEFAULTS[key])
                .ToList();
            var lastDate = end.AddDays(-1);
            var coverBottomLine = String.Format(LedgerConst.COVER_PLACE_TIME_FORMAT, placeName,
                start.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture), lastDate.ToString(LedgerConst.DATE_FORMAT, CultureInfo.InvariantCulture));
            var fileName = String.Format(LedgerConst.EXPORT_FILE_NAME_FORMAT, LedgerConst.KIND_FILE_NAMES[dto.Kind],
                start.ToString(LedgerConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture),
                lastDate.ToString(LedgerConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture));
            return _excelExternal.CreateTableWithCover(fileName, coverTopLines, LedgerConst.KIND_TITLES[dto.Kind], coverBottomLine,
                LedgerConst.EXPORT_SHEET_NAME, LedgerConst.KIND_HEADERS[dto.Kind], rows);
        }

        // Khoảng ngày [start, end) tính trọn ngày; thiếu đầu nào thì lấy đầu / cuối năm hiện tại
        private (DateTime Start, DateTime End) GetRange(DateTime? fromDate, DateTime? toDate)
        {
            var year = GetVietnamTime().Year;
            var start = fromDate?.Date ?? new DateTime(year, 1, 1);
            var last = toDate?.Date ?? new DateTime(year, 12, 31);
            if (start > last)
            {
                throw new UserFriendlyException(ErrorCodes.LedgerErrorDateRangeInvalid);
            }
            return (start, last.AddDays(1));
        }

        // Sổ đăng ký độc giả: đơn Đã duyệt, ngày ghi sổ là ngày duyệt
        private IQueryable<ReaderLedgerDto> ReaderLedgerQuery(DateTime start, DateTime end)
        {
            return _khoDbContext.Readers.AsNoTracking()
                .Where(r => r.Status == ReaderConst.STATUS_APPROVED && r.ReviewedDate >= start && r.ReviewedDate < end)
                .Select(r => new ReaderLedgerDto
                {
                    Id = r.Id,
                    ReviewedDate = r.ReviewedDate,
                    FullName = r.FullName,
                    NationalityName = r.NationalityName,
                    IdentityNo = r.IdentityNo,
                    Organization = r.Organization,
                    ResearchTopic = r.ResearchTopic,
                    Address = r.Address,
                    PhoneNumber = r.PhoneNumber,
                    Note = r.Note,
                });
        }

        // Sổ phiếu yêu cầu ghi mọi phiếu đã gửi, kể cả phiếu Từ chối / Độc giả huỷ; ngày ghi sổ là ngày nhận phiếu
        private IQueryable<RequestLedgerDto> RequestLedgerQuery(int kind, DateTime start, DateTime end)
        {
            return from r in _khoDbContext.UsageRequests.AsNoTracking()
                   join u in _khoDbContext.Users on r.ReaderUserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   where r.Kind == kind && r.ReceivedDate >= start && r.ReceivedDate < end
                   select new RequestLedgerDto
                   {
                       Id = r.Id,
                       Code = r.Code,
                       ReceivedDate = r.ReceivedDate,
                       ReaderName = u != null ? u.FullName : null,
                       DeliveryMethod = r.DeliveryMethod,
                   };
        }

        // Ghép các dòng phiếu: phông + khối (nhóm hồ sơ, bỏ nhóm hệ thống Chưa phân loại), mã hồ sơ, số hồ sơ; phiếu sao thêm tổng trang
        // (khoảng trang đã chọn, không chọn thì cả văn bản / cả hồ sơ), hình thức xác thực, định dạng, cách nhận bản giấy ở Ghi chú
        private void FillRequestDetails(List<RequestLedgerDto> items)
        {
            if (items.Count == 0)
            {
                return;
            }
            var requestIds = items.Select(r => r.Id).ToList();
            var lines = (from i in _khoDbContext.UsageRequestItems.AsNoTracking()
                         join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on i.DossierId equals d.Id
                         join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                         join g in _khoDbContext.FondsGroups.IgnoreQueryFilters() on d.GroupId equals g.Id into groups
                         from g in groups.DefaultIfEmpty()
                         where requestIds.Contains(i.RequestId)
                         orderby i.Id
                         select new
                         {
                             i.RequestId,
                             i.DossierId,
                             i.DocumentId,
                             i.FromPage,
                             i.ToPage,
                             i.CopyFormat,
                             i.AuthType,
                             d.FileCode,
                             d.NumberOfPage,
                             FondsName = f.Name,
                             GroupName = g != null && !g.IsSystem ? g.Name : null,
                         }).ToList();
            var documentIds = lines.Where(l => l.DocumentId != null && (l.FromPage == null || l.ToPage == null)).Select(l => l.DocumentId!.Value).Distinct().ToList();
            var documentPages = (from v in _khoDbContext.ArchiveDocumentDatas.AsNoTracking()
                                 join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                 where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_NUMBER_OF_PAGE
                                 select new { v.DocumentId, v.Value })
                                .AsEnumerable()
                                .GroupBy(v => v.DocumentId)
                                .ToDictionary(g => g.Key, g => int.TryParse(g.First().Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pages) ? pages : 0);
            var linesByRequest = lines.GroupBy(l => l.RequestId).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var item in items)
            {
                var requestLines = linesByRequest.GetValueOrDefault(item.Id) ?? [];
                item.FondsText = String.Join(LedgerConst.VALUE_SEPARATOR, requestLines
                    .Select(l => l.GroupName == null ? l.FondsName : String.Format(LedgerConst.FONDS_GROUP_FORMAT, l.FondsName, l.GroupName))
                    .Distinct());
                item.FileCodes = String.Join(LedgerConst.VALUE_SEPARATOR, requestLines.Select(l => l.FileCode).Distinct());
                item.DossierCount = requestLines.Select(l => l.DossierId).Distinct().Count();
                item.TotalPages = requestLines.Sum(l => l.FromPage != null && l.ToPage != null ? l.ToPage.Value - l.FromPage.Value + 1
                    : l.DocumentId != null ? documentPages.GetValueOrDefault(l.DocumentId.Value) : l.NumberOfPage);
                item.AuthTypeText = String.Join(LedgerConst.VALUE_SEPARATOR, requestLines.Where(l => l.AuthType != null)
                    .Select(l => UsageRequestConst.AUTH_NAMES.GetValueOrDefault(l.AuthType!.Value, String.Empty)).Distinct());
                item.CopyFormatText = String.Join(LedgerConst.VALUE_SEPARATOR, requestLines.Where(l => l.CopyFormat != null)
                    .Select(l => UsageRequestConst.COPY_FORMAT_NAMES.GetValueOrDefault(l.CopyFormat!.Value, String.Empty)).Distinct());
                item.Note = item.DeliveryMethod is UsageRequestConst.DELIVERY_PICKUP or UsageRequestConst.DELIVERY_POST
                    ? UsageRequestConst.DELIVERY_NAMES.GetValueOrDefault(item.DeliveryMethod)
                    : null;
            }
        }

        // Sổ xác thực: bản cấp đã có số xác thực và đã ký (bản sao có xác thực, gói DIP)
        private IQueryable<AuthLedgerDto> AuthLedgerQuery(DateTime start, DateTime end)
        {
            return from c in _khoDbContext.UsageCopies.AsNoTracking()
                   join r in _khoDbContext.UsageRequests.IgnoreQueryFilters() on c.RequestId equals r.Id
                   join u in _khoDbContext.Users on c.SignedBy equals u.Id into signers
                   from u in signers.DefaultIfEmpty()
                   where c.AuthNo != null && c.SignedDate >= start && c.SignedDate < end
                   select new AuthLedgerDto
                   {
                       Id = c.Id,
                       AuthNo = c.AuthNo!,
                       SignedDate = c.SignedDate!.Value,
                       DocumentId = c.DocumentId,
                       DossierId = c.DossierId,
                       RequestCode = r.Code,
                       SignerName = u != null ? u.FullName : null,
                       Note = c.Note,
                   };
        }

        // Tên văn bản là trích yếu (không có thì mã văn bản); bản cấp cả hồ sơ lấy tiêu đề hồ sơ
        private void FillDocumentNames(List<AuthLedgerDto> items)
        {
            var documentIds = items.Where(c => c.DocumentId != null).Select(c => c.DocumentId!.Value).Distinct().ToList();
            var dossierIds = items.Where(c => c.DocumentId == null && c.DossierId != null).Select(c => c.DossierId!.Value).Distinct().ToList();
            var subjects = (from v in _khoDbContext.ArchiveDocumentDatas.AsNoTracking()
                            join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                            where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_SUBJECT
                            select new { v.DocumentId, v.Value })
                           .AsEnumerable()
                           .GroupBy(v => v.DocumentId)
                           .ToDictionary(g => g.Key, g => g.First().Value);
            var docIds = _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().AsNoTracking().Where(d => documentIds.Contains(d.Id))
                .Select(d => new { d.Id, d.DocId }).ToDictionary(d => d.Id, d => d.DocId);
            var dossierTitles = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().AsNoTracking().Where(d => dossierIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Title }).ToDictionary(d => d.Id, d => d.Title);
            foreach (var item in items)
            {
                item.DocumentName = item.DocumentId != null
                    ? subjects.GetValueOrDefault(item.DocumentId.Value) ?? docIds.GetValueOrDefault(item.DocumentId.Value) ?? String.Empty
                    : item.DossierId != null ? dossierTitles.GetValueOrDefault(item.DossierId.Value) ?? String.Empty : String.Empty;
            }
        }
    }
}
