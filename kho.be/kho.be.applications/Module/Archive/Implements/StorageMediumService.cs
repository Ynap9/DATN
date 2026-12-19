using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.StorageMedium;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    // Sổ phương tiện lưu trữ (TT05 Đ30.4, NĐ 113 Đ18.2b–c): hạn chuyển đổi = ngày hết độ bền − 1 năm, chỉ tô màu trên màn, không nhắc
    public class StorageMediumService : BaseService, IStorageMediumService
    {
        public StorageMediumService(KhoDbContext khoDbContext, IMapper mapper, ILogger<StorageMediumService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Tìm theo mã / tên, lọc loại, trạng thái, cờ hạn; sắp theo mã
        public PagingResult<GetListStorageMediumDto> FindPaging(FindPagingStorageMediumDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var today = GetVietnamTime().Date;
            var warningDate = today.AddMonths(StorageMediumConst.CONVERT_WARNING_MONTHS);
            var keyword = dto.Keyword?.Trim();
            var query = from m in _khoDbContext.StorageMedia
                        let deadline = (m.DurabilityEndDate ?? m.InUseDate.AddYears(m.DurabilityYears ?? 0)).AddYears(-StorageMediumConst.CONVERT_BEFORE_END_YEARS)
                        where (String.IsNullOrEmpty(keyword) || m.Code.Contains(keyword) || m.Name.Contains(keyword))
                            && (dto.Type == null || m.Type == dto.Type)
                            && (dto.Status == null || m.Status == dto.Status)
                            && (dto.Deadline == null
                                || (dto.Deadline == StorageMediumConst.DEADLINE_OVERDUE && m.Status == StorageMediumConst.STATUS_IN_USE && deadline < today)
                                || (dto.Deadline == StorageMediumConst.DEADLINE_SOON && m.Status == StorageMediumConst.STATUS_IN_USE && deadline >= today && deadline < warningDate))
                        orderby m.Code, m.Id
                        select m;
            var media = query.Paging(dto).ToList();
            var total = query.Count();
            var replacedByCodes = FindCodes(media.Where(m => m.ReplacedById != null).Select(m => m.ReplacedById!.Value).Distinct().ToList());
            var items = media.Select(m =>
            {
                var item = new GetListStorageMediumDto();
                Fill(item, m, today, replacedByCodes);
                return item;
            }).ToList();
            return new PagingResult<GetListStorageMediumDto> { Items = items, TotalItems = total };
        }

        public FindStorageMediumByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var medium = FindMedium(id);
            var item = new FindStorageMediumByIdDto
            {
                SerialNumber = medium.SerialNumber,
                Location = medium.Location,
                Note = medium.Note,
                IsReplacement = _khoDbContext.StorageMedia.Any(m => m.ReplacedById == id),
            };
            Fill(item, medium, GetVietnamTime().Date, FindCodes(medium.ReplacedById != null ? [medium.ReplacedById.Value] : []));
            return item;
        }

        // Phương tiện Đang dùng cho ô chọn phương tiện thay thế
        public List<GetListStorageMediumOptionDto> FindInUseOptions()
        {
            _logger.LogInformation($"{nameof(FindInUseOptions)}");
            return _khoDbContext.StorageMedia.Where(m => m.Status == StorageMediumConst.STATUS_IN_USE).OrderBy(m => m.Code)
                .Select(m => new GetListStorageMediumOptionDto { Id = m.Id, Code = m.Code, Name = m.Name })
                .ToList();
        }

        public int Create(SaveStorageMediumDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            var medium = new StorageMedium();
            ApplyInfo(medium, dto);
            _khoDbContext.StorageMedia.Add(medium);
            AddAuditLog(AuditLogConstants.ACTION_STORAGE_MEDIUM_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(StorageMediumConst.AUDIT_CREATE_FORMAT, medium.Code), null, AuditData(medium));
            _khoDbContext.SaveChanges();
            return medium.Id;
        }

        // Sửa thông tin ở mọi trạng thái (sửa nhầm); trạng thái chỉ đổi qua ChangeStatus
        public void Update(int id, SaveStorageMediumDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var medium = FindMedium(id);
            var oldData = AuditData(medium);
            ApplyInfo(medium, dto);
            medium.ModifiedBy = getCurrentUserId();
            medium.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_STORAGE_MEDIUM_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(StorageMediumConst.AUDIT_UPDATE_FORMAT, medium.Code), oldData, AuditData(medium));
            _khoDbContext.SaveChanges();
        }

        // Chỉ Đang dùng mới đổi được, sang Đã chuyển đổi (bắt buộc phương tiện thay thế Đang dùng + ngày chuyển đổi) hoặc Ngừng dùng
        public void ChangeStatus(int id, ChangeStorageMediumStatusDto dto)
        {
            _logger.LogInformation($"{nameof(ChangeStatus)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var medium = FindMedium(id);
            if (medium.Status != StorageMediumConst.STATUS_IN_USE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumNotInUse);
            }
            if (dto.Status != StorageMediumConst.STATUS_CONVERTED && dto.Status != StorageMediumConst.STATUS_RETIRED)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest);
            }
            var oldData = AuditData(medium);
            if (dto.Status == StorageMediumConst.STATUS_CONVERTED)
            {
                if (dto.ReplacedById == null || dto.ConvertedDate == null)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumReplacementRequired);
                }
                var convertedDate = dto.ConvertedDate.Value.Date;
                if (dto.ReplacedById == id
                    || !_khoDbContext.StorageMedia.Any(m => m.Id == dto.ReplacedById && m.Status == StorageMediumConst.STATUS_IN_USE)
                    || convertedDate < medium.InUseDate || convertedDate > GetVietnamTime().Date)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumReplacementInvalid);
                }
                medium.ReplacedById = dto.ReplacedById;
                medium.ConvertedDate = convertedDate;
            }
            medium.Status = dto.Status;
            medium.ModifiedBy = getCurrentUserId();
            medium.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_STORAGE_MEDIUM_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(StorageMediumConst.AUDIT_STATUS_FORMAT, medium.Code, StorageMediumConst.STATUS_NAMES[medium.Status]), oldData, AuditData(medium));
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm; phương tiện đã chuyển đổi hoặc đang là phương tiện thay thế của phương tiện khác giữ lại làm lịch sử
        public void Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)} id={id}");
            var medium = FindMedium(id);
            if (medium.Status == StorageMediumConst.STATUS_CONVERTED || _khoDbContext.StorageMedia.Any(m => m.ReplacedById == id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumDeleteConverted);
            }
            medium.Deleted = true;
            medium.DeletedBy = getCurrentUserId();
            medium.DeletedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_STORAGE_MEDIUM_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(StorageMediumConst.AUDIT_DELETE_FORMAT, medium.Code), AuditData(medium), null);
            _khoDbContext.SaveChanges();
        }

        private StorageMedium FindMedium(int id)
        {
            return _khoDbContext.StorageMedia.FirstOrDefault(m => m.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumNotFound);
        }

        private Dictionary<int, string> FindCodes(List<int> ids)
        {
            // Đọc cả dòng đã xoá mềm để lịch sử chuyển đổi không mất mã
            return ids.Count == 0
                ? []
                : _khoDbContext.StorageMedia.IgnoreQueryFilters().Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id, m => m.Code);
        }

        private static void Fill(GetListStorageMediumDto item, StorageMedium medium, DateTime today, Dictionary<int, string> replacedByCodes)
        {
            var deadline = (medium.DurabilityEndDate ?? medium.InUseDate.AddYears(medium.DurabilityYears ?? 0)).AddYears(-StorageMediumConst.CONVERT_BEFORE_END_YEARS);
            item.Id = medium.Id;
            item.Code = medium.Code;
            item.Name = medium.Name;
            item.Type = medium.Type;
            item.TypeName = StorageMediumConst.TYPE_NAMES.GetValueOrDefault(medium.Type, String.Empty);
            item.Purpose = medium.Purpose;
            item.PurposeName = StorageMediumConst.PURPOSE_NAMES.GetValueOrDefault(medium.Purpose, String.Empty);
            item.CapacityGb = medium.CapacityGb;
            item.InUseDate = medium.InUseDate;
            item.DurabilityYears = medium.DurabilityYears;
            item.DurabilityEndDate = medium.DurabilityEndDate;
            item.ConvertDeadline = deadline;
            item.DeadlineState = medium.Status != StorageMediumConst.STATUS_IN_USE ? StorageMediumConst.DEADLINE_NONE
                : deadline < today ? StorageMediumConst.DEADLINE_OVERDUE
                : deadline < today.AddMonths(StorageMediumConst.CONVERT_WARNING_MONTHS) ? StorageMediumConst.DEADLINE_SOON
                : StorageMediumConst.DEADLINE_NONE;
            item.Status = medium.Status;
            item.StatusName = StorageMediumConst.STATUS_NAMES.GetValueOrDefault(medium.Status, String.Empty);
            item.ReplacedById = medium.ReplacedById;
            item.ReplacedByCode = medium.ReplacedById != null ? replacedByCodes.GetValueOrDefault(medium.ReplacedById.Value) : null;
            item.ConvertedDate = medium.ConvertedDate;
        }

        private void ApplyInfo(StorageMedium medium, SaveStorageMediumDto dto)
        {
            var code = dto.Code?.Trim() ?? String.Empty;
            var name = dto.Name?.Trim() ?? String.Empty;
            if (code.Length == 0 || name.Length == 0 || dto.InUseDate == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumRequired);
            }
            var serialNumber = String.IsNullOrWhiteSpace(dto.SerialNumber) ? null : dto.SerialNumber.Trim();
            var location = String.IsNullOrWhiteSpace(dto.Location) ? null : dto.Location.Trim();
            var note = String.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            if (code.Length > StorageMediumConst.CODE_MAX_LENGTH || name.Length > StorageMediumConst.NAME_MAX_LENGTH
                || serialNumber?.Length > StorageMediumConst.SERIAL_NUMBER_MAX_LENGTH || location?.Length > StorageMediumConst.LOCATION_MAX_LENGTH
                || note?.Length > StorageMediumConst.NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(StorageMediumConst.TEXT_TOO_LONG_FORMAT, StorageMediumConst.CODE_MAX_LENGTH,
                    StorageMediumConst.NAME_MAX_LENGTH, StorageMediumConst.SERIAL_NUMBER_MAX_LENGTH, StorageMediumConst.LOCATION_MAX_LENGTH, StorageMediumConst.NOTE_MAX_LENGTH));
            }
            if (dto.DurabilityYears == null && dto.DurabilityEndDate == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumDurabilityRequired);
            }
            var inUseDate = dto.InUseDate.Value.Date;
            var durabilityEndDate = dto.DurabilityEndDate?.Date;
            if (!StorageMediumConst.TYPE_NAMES.ContainsKey(dto.Type) || !StorageMediumConst.PURPOSE_NAMES.ContainsKey(dto.Purpose)
                || dto.CapacityGb < 0
                || dto.DurabilityYears < 1 || dto.DurabilityYears > StorageMediumConst.DURABILITY_YEARS_MAX
                || durabilityEndDate <= inUseDate
                || medium.ConvertedDate < inUseDate)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, StorageMediumConst.INVALID_VALUE_MESSAGE);
            }
            if (_khoDbContext.StorageMedia.Any(m => m.Code == code && m.Id != medium.Id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStorageMediumCodeExists);
            }
            medium.Code = code;
            medium.Name = name;
            medium.Type = dto.Type;
            medium.SerialNumber = serialNumber;
            medium.CapacityGb = dto.CapacityGb;
            medium.Purpose = dto.Purpose;
            medium.Location = location;
            medium.InUseDate = inUseDate;
            medium.DurabilityYears = dto.DurabilityYears;
            medium.DurabilityEndDate = durabilityEndDate;
            medium.Note = note;
        }

        private static object AuditData(StorageMedium m)
        {
            return new
            {
                m.Code, m.Name, m.Type, m.SerialNumber, m.CapacityGb, m.Purpose, m.Location, m.InUseDate, m.DurabilityYears, m.DurabilityEndDate,
                m.Status, m.ReplacedById, m.ConvertedDate, m.Note,
            };
        }
    }
}
