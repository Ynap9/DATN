using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Archive.Dtos.Fonds;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Archive.Implements
{
    public class FondsService : BaseService, IFondsService
    {
        private static readonly Regex CodeRegex = new(FondsConst.CODE_PATTERN, RegexOptions.Compiled);

        public FondsService(KhoDbContext khoDbContext, IMapper mapper, ILogger<FondsService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        private record FondsStatistic(int? FromYear, int? ToYear, int DossierCount, int TotalDocumentCount, int AccessionCount);

        // Phân trang phông, tìm theo mã / tên, lọc loại, cơ quan hình thành, trạng thái; kèm thời gian tài liệu và số hồ sơ tự tính
        public PagingResult<GetListFondsDto> FindPaging(FindPagingFondsDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from f in _khoDbContext.Fonds
                        join a in _khoDbContext.Agencies on f.AgencyId equals a.Id into agencies
                        from a in agencies.DefaultIfEmpty()
                        where (string.IsNullOrEmpty(dto.Keyword) || f.Code.Contains(dto.Keyword) || f.Name.Contains(dto.Keyword))
                            && (dto.Type == null || f.Type == dto.Type)
                            && (dto.AgencyId == null || f.AgencyId == dto.AgencyId)
                            && (dto.Status == null || f.Status == dto.Status)
                        orderby f.Id descending
                        select new GetListFondsDto
                        {
                            Id = f.Id,
                            Code = f.Code,
                            Name = f.Name,
                            Type = f.Type,
                            AgencyId = f.AgencyId,
                            AgencyName = a != null ? a.Name : null,
                            Status = f.Status,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            var statistics = FindFondsStatistics(items.Select(i => i.Id).ToList());
            foreach (var item in items)
            {
                if (statistics.TryGetValue(item.Id, out var statistic))
                {
                    item.FromYear = statistic.FromYear;
                    item.ToYear = statistic.ToYear;
                    item.DossierCount = statistic.DossierCount;
                }
            }
            return new PagingResult<GetListFondsDto> { Items = items, TotalItems = total };
        }

        // Chi tiết phông: đặc tả, tên ngôn ngữ, cơ quan hình thành, người đóng, các số tự tính và cờ khoá mã
        public FindFondsByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            var languageCodes = SplitLanguage(fonds.Language);
            var languageNames = _khoDbContext.PackageCodeValues
                .Where(v => v.CodeGroup == PackageCodeGroupConst.LANGUAGE && languageCodes.Contains(v.Code))
                .ToDictionary(v => v.Code, v => v.Name);
            var statistic = FindFondsStatistics([id]).GetValueOrDefault(id);
            return new FindFondsByIdDto
            {
                Id = fonds.Id,
                Code = fonds.Code,
                Name = fonds.Name,
                Type = fonds.Type,
                AgencyId = fonds.AgencyId,
                AgencyName = _khoDbContext.Agencies.Where(a => a.Id == fonds.AgencyId).Select(a => a.Name).FirstOrDefault(),
                ClassificationType = fonds.ClassificationType,
                Status = fonds.Status,
                ClosedDate = fonds.ClosedDate,
                CloseBasis = fonds.CloseBasis,
                CloseReason = fonds.CloseReason,
                ClosedBy = fonds.ClosedBy,
                ClosedByName = _khoDbContext.Users.Where(u => u.Id == fonds.ClosedBy).Select(u => u.FullName).FirstOrDefault(),
                Language = fonds.Language,
                LanguageNames = languageCodes.Select(c => languageNames.GetValueOrDefault(c, c)).ToList(),
                RiskRecovery = fonds.RiskRecovery,
                Note = fonds.Note,
                FromYear = statistic?.FromYear,
                ToYear = statistic?.ToYear,
                DossierCount = statistic?.DossierCount ?? 0,
                TotalDocumentCount = statistic?.TotalDocumentCount ?? 0,
                AccessionCount = statistic?.AccessionCount ?? 0,
                GroupCount = _khoDbContext.FondsGroups.Count(g => g.FondsId == id && !g.IsSystem),
                HasAccession = HasAccession(id),
            };
        }

        // Phông đang mở, rút gọn cho bước nạp gói chọn phông nhận hồ sơ
        public List<GetListFondsForImportDto> FindOpenForImport()
        {
            _logger.LogInformation($"{nameof(FindOpenForImport)}");
            return _khoDbContext.Fonds
                .Where(f => f.Status == FondsConst.STATUS_OPEN)
                .OrderBy(f => f.Code)
                .Select(f => new GetListFondsForImportDto { Id = f.Id, Code = f.Code, Name = f.Name, AgencyId = f.AgencyId })
                .ToList();
        }

        // Danh mục mã ngôn ngữ cho ô Ngôn ngữ của phông; người lưu trữ không có quyền xem cấu hình đóng gói nên lấy qua phông
        public List<ViewFondsLanguageDto> FindLanguages()
        {
            _logger.LogInformation($"{nameof(FindLanguages)}");
            return _khoDbContext.PackageCodeValues
                .Where(v => v.CodeGroup == PackageCodeGroupConst.LANGUAGE)
                .OrderBy(v => v.SortOrder)
                .ThenBy(v => v.Code)
                .Select(v => new ViewFondsLanguageDto { Code = v.Code, Name = v.Name })
                .ToList();
        }

        // Thêm phông trạng thái Mở kèm nhóm Chưa phân loại trong cùng một lần lưu
        public int Create(CreateFondsDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            if (!FondsConst.CLASSIFICATION_TYPE_NAMES.ContainsKey(dto.ClassificationType))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsValueInvalid);
            }
            var fonds = new Fonds
            {
                ClassificationType = dto.ClassificationType,
                Status = FondsConst.STATUS_OPEN,
            };
            ApplyFondsInfo(fonds, dto.Code, dto.Name, dto.Type, dto.AgencyId, dto.Language, dto.RiskRecovery, dto.Note);
            // Tạo phông và nhóm trong một transaction để phông không bao giờ thiếu nhóm Chưa phân loại; cần Id phông nên lưu hai lần
            using var transaction = _khoDbContext.Database.BeginTransaction();
            _khoDbContext.Fonds.Add(fonds);
            _khoDbContext.SaveChanges();
            _khoDbContext.FondsGroups.Add(new FondsGroup
            {
                FondsId = fonds.Id,
                Level = 1,
                Name = FondsConst.UNCLASSIFIED_GROUP_NAME,
                SortOrder = 0,
                IsSystem = true,
            });
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(FondsConst.AUDIT_CREATE_FORMAT, fonds.Code, fonds.Name), null,
                new { fonds.Id, fonds.Code, fonds.Name, fonds.Type, fonds.AgencyId, fonds.ClassificationType, fonds.Language, fonds.RiskRecovery, fonds.Note });
            _khoDbContext.SaveChanges();
            transaction.Commit();
            return fonds.Id;
        }

        // Sửa đặc tả phông (kể cả phông đã đóng); mã, loại phông và cơ quan hình thành khoá khi phông đã có lần nộp,
        // vì các lần nộp đã ghi phải giữ đúng cơ quan nộp là cơ quan hình thành
        public void Update(int id, UpdateFondsDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            var oldData = new { fonds.Code, fonds.Name, fonds.Type, fonds.AgencyId, fonds.Language, fonds.RiskRecovery, fonds.Note };
            var lockedChanged = dto.Code.Trim() != fonds.Code || dto.Type != fonds.Type
                || (dto.Type != FondsConst.TYPE_COLLECTION && dto.AgencyId != fonds.AgencyId);
            if (lockedChanged && HasAccession(id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsHasAccession);
            }
            ApplyFondsInfo(fonds, dto.Code, dto.Name, dto.Type, dto.AgencyId, dto.Language, dto.RiskRecovery, dto.Note);
            fonds.ModifiedBy = getCurrentUserId();
            fonds.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FondsConst.AUDIT_UPDATE_FORMAT, fonds.Code, fonds.Name), oldData,
                new { fonds.Code, fonds.Name, fonds.Type, fonds.AgencyId, fonds.Language, fonds.RiskRecovery, fonds.Note });
            _khoDbContext.SaveChanges();
        }

        // Đóng phông: trạng thái cuối, không mở lại; phông đóng không nhận lần nộp mới nhưng vẫn sửa đặc tả và chuyển nhóm được.
        // Lần nộp đang xử lý không kiểm lại trạng thái phông nên phải chờ nó xong mới đóng
        public void Close(int id, CloseFondsDto dto)
        {
            _logger.LogInformation($"{nameof(Close)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            if (fonds.Status == FondsConst.STATUS_CLOSED)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsClosed);
            }
            if (dto.ClosedDate == null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, FondsConst.CLOSED_DATE_REQUIRED_MESSAGE);
            }
            var reason = dto.Reason?.Trim();
            if (string.IsNullOrEmpty(reason))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsCloseReasonRequired);
            }
            var basis = string.IsNullOrWhiteSpace(dto.Basis) ? null : dto.Basis.Trim();
            if (reason.Length > FondsConst.CLOSE_REASON_MAX_LENGTH || basis?.Length > FondsConst.CLOSE_BASIS_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    String.Format(FondsConst.CLOSE_TEXT_TOO_LONG_FORMAT, FondsConst.CLOSE_REASON_MAX_LENGTH, FondsConst.CLOSE_BASIS_MAX_LENGTH));
            }
            var runningTaskId = _khoDbContext.Accessions
                .Where(a => a.FondsId == id && a.Status == AccessionConst.STATUS_PROCESSING)
                .Select(a => a.BackgroundTaskId)
                .FirstOrDefault();
            if (runningTaskId != null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning, String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId));
            }
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            fonds.Status = FondsConst.STATUS_CLOSED;
            fonds.ClosedDate = dto.ClosedDate.Value.Date;
            fonds.CloseBasis = basis;
            fonds.CloseReason = reason;
            fonds.ClosedBy = currentUserId;
            fonds.ModifiedBy = currentUserId;
            fonds.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_FONDS_CLOSE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FondsConst.AUDIT_CLOSE_FORMAT, fonds.Code, fonds.Name), new { Status = FondsConst.STATUS_OPEN },
                new { fonds.Status, fonds.ClosedDate, fonds.CloseBasis, fonds.CloseReason });
            _khoDbContext.SaveChanges();
        }

        // Đổi kiểu phương án phân loại (1 trong 6 kiểu), cây nhóm giữ nguyên
        public void UpdateClassificationType(int id, UpdateClassificationTypeDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateClassificationType)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            if (!FondsConst.CLASSIFICATION_TYPE_NAMES.ContainsKey(dto.ClassificationType))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsValueInvalid);
            }
            var oldType = fonds.ClassificationType;
            fonds.ClassificationType = dto.ClassificationType;
            fonds.ModifiedBy = getCurrentUserId();
            fonds.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FondsConst.AUDIT_CLASSIFICATION_FORMAT, fonds.Code, fonds.Name),
                new { ClassificationType = oldType }, new { fonds.ClassificationType });
            _khoDbContext.SaveChanges();
        }

        // Cây nhóm theo thứ tự hiển thị: Chưa phân loại đứng đầu không đánh số, cấp 1 số La Mã "I.", cấp 2 "2.1.", cấp 3 "2.1.1."
        // (số đầu là thứ tự Ả Rập của nhóm cấp 1). Số tự tính theo thứ tự, không lưu
        public List<ViewFondsGroupDto> FindGroupTree(int fondsId)
        {
            _logger.LogInformation($"{nameof(FindGroupTree)} fondsId={fondsId}");
            if (!_khoDbContext.Fonds.Any(f => f.Id == fondsId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            }
            var groups = _khoDbContext.FondsGroups.Where(g => g.FondsId == fondsId).OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToList();
            var childrenByParent = groups.Where(g => g.ParentId != null).GroupBy(g => g.ParentId!.Value).ToDictionary(x => x.Key, x => x.ToList());
            var dossierCounts = FindGroupDossierCounts(fondsId);
            var result = new List<ViewFondsGroupDto>();
            // childPrefix là số Ả Rập của nhóm để ghép số nhóm con: nhóm lớn hiện "II." nhưng con của nó là "2.1."
            void AddGroup(FondsGroup group, string? number, string childPrefix)
            {
                var children = childrenByParent.GetValueOrDefault(group.Id) ?? [];
                result.Add(new ViewFondsGroupDto
                {
                    Id = group.Id,
                    ParentId = group.ParentId,
                    Level = group.Level,
                    Number = number,
                    Name = group.Name,
                    IsSystem = group.IsSystem,
                    DossierCount = dossierCounts.GetValueOrDefault(group.Id),
                    HasChildren = children.Count > 0,
                });
                for (var i = 0; i < children.Count; i++)
                {
                    var childNumber = $"{childPrefix}{i + 1}.";
                    AddGroup(children[i], childNumber, childNumber);
                }
            }
            foreach (var system in groups.Where(g => g.ParentId == null && g.IsSystem))
            {
                AddGroup(system, null, String.Empty);
            }
            var roots = groups.Where(g => g.ParentId == null && !g.IsSystem).ToList();
            for (var i = 0; i < roots.Count; i++)
            {
                var roman = String.Empty;
                var remain = i + 1;
                foreach (var (value, symbol) in FondsConst.ROMAN_NUMERALS)
                {
                    for (; remain >= value; remain -= value)
                    {
                        roman += symbol;
                    }
                }
                AddGroup(roots[i], $"{roman}.", $"{i + 1}.");
            }
            return result;
        }

        // Thêm nhóm vào cuối nhóm cha (không có cha là nhóm lớn); tối đa 3 cấp, nhóm đang có hồ sơ không thêm nhóm con được
        // vì hồ sơ chỉ nằm ở nhóm nhỏ nhất
        public void CreateGroup(int fondsId, CreateFondsGroupDto dto)
        {
            _logger.LogInformation($"{nameof(CreateGroup)} fondsId={fondsId} dto={JsonSerializer.Serialize(dto)}");
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == fondsId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            var name = ValidateGroupName(dto.Name);
            var level = 1;
            if (dto.ParentId != null)
            {
                var parent = _khoDbContext.FondsGroups.FirstOrDefault(g => g.Id == dto.ParentId && g.FondsId == fondsId)
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
                if (parent.IsSystem)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupSystem);
                }
                if (parent.Level >= FondsConst.MAX_LEVEL)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupMaxLevel);
                }
                if (CountGroupDossiers(parent.Id) > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupHasDossier);
                }
                level = parent.Level + 1;
            }
            var maxSortOrder = _khoDbContext.FondsGroups
                .Where(g => g.FondsId == fondsId && g.ParentId == dto.ParentId)
                .Max(g => (int?)g.SortOrder) ?? 0;
            var group = new FondsGroup
            {
                FondsId = fondsId,
                ParentId = dto.ParentId,
                Level = level,
                Name = name,
                SortOrder = maxSortOrder + 1,
            };
            _khoDbContext.FondsGroups.Add(group);
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(FondsConst.AUDIT_GROUP_CREATE_FORMAT, group.Name, fonds.Code, fonds.Name), null,
                new { group.ParentId, group.Level, group.Name });
            _khoDbContext.SaveChanges();
        }

        // Đổi tên nhóm; nhóm Chưa phân loại không đổi tên
        public void UpdateGroup(int groupId, UpdateFondsGroupDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateGroup)} groupId={groupId} dto={JsonSerializer.Serialize(dto)}");
            var group = _khoDbContext.FondsGroups.FirstOrDefault(g => g.Id == groupId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            if (group.IsSystem)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupSystem);
            }
            var oldName = group.Name;
            group.Name = ValidateGroupName(dto.Name);
            group.ModifiedBy = getCurrentUserId();
            group.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FondsConst.AUDIT_GROUP_RENAME_FORMAT, oldName, group.Name, FindFondsCode(group.FondsId)), new { Name = oldName }, new { group.Name });
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm nhóm chỉ khi không còn hồ sơ và không còn nhóm con; nhóm Chưa phân loại không xoá
        public void DeleteGroup(int groupId)
        {
            _logger.LogInformation($"{nameof(DeleteGroup)} groupId={groupId}");
            var group = _khoDbContext.FondsGroups.FirstOrDefault(g => g.Id == groupId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            if (group.IsSystem)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupSystem);
            }
            if (_khoDbContext.FondsGroups.Any(g => g.ParentId == groupId) || CountGroupDossiers(groupId) > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotDeletable);
            }
            group.Deleted = true;
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(FondsConst.AUDIT_GROUP_DELETE_FORMAT, group.Name, FindFondsCode(group.FondsId)), new { group.ParentId, group.Level, group.Name }, null);
            _khoDbContext.SaveChanges();
        }

        // Đưa nhóm lên / xuống một bậc trong cùng nhóm cha (không sang cha khác); đứng đầu / cuối thì giữ nguyên.
        // Đánh lại thứ tự cả nhóm anh em trong một lần lưu để số thứ tự liền mạch
        public void MoveGroup(int groupId, MoveFondsGroupDto dto)
        {
            _logger.LogInformation($"{nameof(MoveGroup)} groupId={groupId} dto={JsonSerializer.Serialize(dto)}");
            if (dto.Direction != FondsConst.MOVE_UP && dto.Direction != FondsConst.MOVE_DOWN)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, FondsConst.MOVE_DIRECTION_INVALID_MESSAGE);
            }
            var group = _khoDbContext.FondsGroups.FirstOrDefault(g => g.Id == groupId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            if (group.IsSystem)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupSystem);
            }
            var siblings = _khoDbContext.FondsGroups
                .Where(g => g.FondsId == group.FondsId && g.ParentId == group.ParentId && !g.IsSystem)
                .OrderBy(g => g.SortOrder).ThenBy(g => g.Id)
                .ToList();
            var index = siblings.IndexOf(group);
            var targetIndex = dto.Direction == FondsConst.MOVE_UP ? index - 1 : index + 1;
            if (targetIndex < 0 || targetIndex >= siblings.Count)
            {
                return;
            }
            (siblings[index], siblings[targetIndex]) = (siblings[targetIndex], siblings[index]);
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            for (var i = 0; i < siblings.Count; i++)
            {
                if (siblings[i].SortOrder != i + 1)
                {
                    siblings[i].SortOrder = i + 1;
                    siblings[i].ModifiedBy = currentUserId;
                    siblings[i].ModifiedDate = now;
                }
            }
            AddAuditLog(AuditLogConstants.ACTION_FONDS_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FondsConst.AUDIT_GROUP_MOVE_FORMAT, group.Name, FondsConst.MOVE_DIRECTION_NAMES[dto.Direction], FindFondsCode(group.FondsId)),
                null, siblings.Select(g => new { g.Id, g.Name, g.SortOrder }).ToList());
            _khoDbContext.SaveChanges();
        }

        // Kiểm và gán đặc tả chung của thêm / sửa phông: mã đúng dạng và không trùng, cơ quan hình thành bắt buộc với Phông và Công trình
        // (Sưu tập để trống), cơ quan mới chọn phải đang hoạt động, ngôn ngữ là mã của bảng mã language
        private void ApplyFondsInfo(Fonds fonds, string code, string name, int type, int? agencyId, string? language, bool riskRecovery, string? note)
        {
            code = code.Trim();
            if (!CodeRegex.IsMatch(code))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsCodeInvalid);
            }
            if (_khoDbContext.Fonds.Any(f => f.Code == code && f.Id != fonds.Id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsCodeExists);
            }
            name = name.Trim();
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (name.Length == 0 || name.Length > FondsConst.NAME_MAX_LENGTH || note?.Length > FondsConst.NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    String.Format(FondsConst.NAME_NOTE_INVALID_FORMAT, FondsConst.NAME_MAX_LENGTH, FondsConst.NOTE_MAX_LENGTH));
            }
            if (!FondsConst.TYPE_NAMES.ContainsKey(type))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, FondsConst.TYPE_INVALID_MESSAGE);
            }
            if (type == FondsConst.TYPE_COLLECTION)
            {
                agencyId = null;
            }
            else if (agencyId == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsAgencyRequired);
            }
            // Phông cũ đang trỏ cơ quan đã ngừng nộp vẫn sửa được khi giữ nguyên cơ quan đó
            if (agencyId != null && agencyId != fonds.AgencyId)
            {
                var agencyStatus = _khoDbContext.Agencies.Where(a => a.Id == agencyId).Select(a => (int?)a.Status).FirstOrDefault()
                    ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyNotFound);
                if (agencyStatus != AgencyConst.STATUS_ACTIVE)
                {
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyInactive, FondsConst.AGENCY_INACTIVE_MESSAGE);
                }
            }
            var languageCodes = SplitLanguage(language);
            if (languageCodes.Count > 0)
            {
                var validCount = _khoDbContext.PackageCodeValues
                    .Count(v => v.CodeGroup == PackageCodeGroupConst.LANGUAGE && languageCodes.Contains(v.Code));
                var joined = String.Join(FondsConst.LANGUAGE_SEPARATOR, languageCodes);
                if (validCount != languageCodes.Count || joined.Length > FondsConst.LANGUAGE_MAX_LENGTH)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsValueInvalid);
                }
            }
            fonds.Code = code;
            fonds.Name = name;
            fonds.Type = type;
            fonds.AgencyId = agencyId;
            fonds.Language = languageCodes.Count > 0 ? String.Join(FondsConst.LANGUAGE_SEPARATOR, languageCodes) : null;
            fonds.RiskRecovery = riskRecovery;
            fonds.Note = note;
        }

        // Chuỗi mã ngôn ngữ cách nhau dấu phẩy thành danh sách mã không trùng, giữ thứ tự nhập
        private static List<string> SplitLanguage(string? language)
        {
            return (language ?? String.Empty)
                .Split(FondsConst.LANGUAGE_SEPARATOR, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToList();
        }

        // Tên nhóm bắt buộc, tối đa độ dài cột
        private static string ValidateGroupName(string name)
        {
            name = name.Trim();
            if (name.Length == 0 || name.Length > FondsConst.GROUP_NAME_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(FondsConst.GROUP_NAME_INVALID_FORMAT, FondsConst.GROUP_NAME_MAX_LENGTH));
            }
            return name;
        }

        // Mã phông cho nội dung nhật ký của thao tác trên nhóm
        private string FindFondsCode(int fondsId)
        {
            return _khoDbContext.Fonds.Where(f => f.Id == fondsId).Select(f => f.Code).First();
        }

        // Phông đã có lần nộp (lần được cấp số; lần mà mọi gói lỗi không tính) thì khoá mã, loại phông và cơ quan hình thành
        private bool HasAccession(int fondsId)
        {
            return _khoDbContext.Accessions.Any(a => a.FondsId == fondsId && a.AccessionNo != null);
        }

        // Thời gian tài liệu (năm sớm / muộn nhất), số hồ sơ Đang lưu, tổng số văn bản của hồ sơ Đang lưu, số lần nộp của từng phông;
        // phông chưa có hồ sơ và lần nộp thì không có trong kết quả
        private Dictionary<int, FondsStatistic> FindFondsStatistics(List<int> fondsIds)
        {
            var dossiers = _khoDbContext.ArchiveDossiers
                .Where(d => fondsIds.Contains(d.FondsId) && d.Status == ArchiveConst.STATUS_ACTIVE)
                .GroupBy(d => d.FondsId)
                .Select(g => new
                {
                    FondsId = g.Key,
                    FromYear = g.Min(d => d.StartDate != null ? (int?)d.StartDate.Value.Year : null),
                    ToYear = g.Max(d => d.EndDate != null ? (int?)d.EndDate.Value.Year : null),
                    DossierCount = g.Count(),
                })
                .ToDictionary(g => g.FondsId);
            var documentCounts = (from x in _khoDbContext.ArchiveDocuments
                                  join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                                  where fondsIds.Contains(d.FondsId) && d.Status == ArchiveConst.STATUS_ACTIVE
                                  group x by d.FondsId into g
                                  select new { FondsId = g.Key, Count = g.Count() })
                                 .ToDictionary(g => g.FondsId, g => g.Count);
            var accessionCounts = _khoDbContext.Accessions
                .Where(a => fondsIds.Contains(a.FondsId) && a.AccessionNo != null)
                .GroupBy(a => a.FondsId)
                .Select(g => new { FondsId = g.Key, Count = g.Count() })
                .ToDictionary(g => g.FondsId, g => g.Count);
            return dossiers.Keys.Union(accessionCounts.Keys).ToDictionary(id => id, id =>
            {
                var dossier = dossiers.GetValueOrDefault(id);
                return new FondsStatistic(dossier?.FromYear, dossier?.ToYear, dossier?.DossierCount ?? 0,
                    documentCounts.GetValueOrDefault(id), accessionCounts.GetValueOrDefault(id));
            });
        }

        // Số hồ sơ Đang lưu ở từng nhóm của phông (chỉ hồ sơ nằm thẳng trong nhóm)
        private Dictionary<int, int> FindGroupDossierCounts(int fondsId)
        {
            return _khoDbContext.ArchiveDossiers
                .Where(d => d.FondsId == fondsId && d.Status == ArchiveConst.STATUS_ACTIVE)
                .GroupBy(d => d.GroupId)
                .Select(g => new { GroupId = g.Key, Count = g.Count() })
                .ToDictionary(g => g.GroupId, g => g.Count);
        }

        // Số hồ sơ đang nằm ở một nhóm, mọi trạng thái (hồ sơ Xem xét hủy vẫn thuộc nhóm), để chặn thêm nhóm con và xoá nhóm
        private int CountGroupDossiers(int groupId)
        {
            return _khoDbContext.ArchiveDossiers.Count(d => d.GroupId == groupId);
        }

        public List<int> FindGroupWithDescendantIds(int groupId)
        {
            var fondsId = _khoDbContext.FondsGroups.Where(g => g.Id == groupId).Select(g => (int?)g.FondsId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            var childrenByParent = _khoDbContext.FondsGroups.Where(g => g.FondsId == fondsId && g.ParentId != null)
                .Select(g => new { g.Id, ParentId = g.ParentId!.Value }).AsEnumerable()
                .GroupBy(g => g.ParentId).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
            var result = new List<int> { groupId };
            for (var i = 0; i < result.Count; i++)
            {
                result.AddRange(childrenByParent.GetValueOrDefault(result[i]) ?? []);
            }
            return result;
        }

        // Lấy cả nhóm đã xoá mềm để đường dẫn của hồ sơ cũ không bị đứt
        public List<ArchiveDossierGroupPathDto> FindGroupPath(int fondsId, int groupId)
        {
            var groups = _khoDbContext.FondsGroups.IgnoreQueryFilters().Where(g => g.FondsId == fondsId)
                .Select(g => new { g.Id, g.ParentId, g.Name }).ToDictionary(g => g.Id);
            var groupPath = new List<ArchiveDossierGroupPathDto>();
            int? currentGroupId = groupId;
            while (currentGroupId is int id && groups.TryGetValue(id, out var group) && groupPath.Count <= groups.Count)
            {
                groupPath.Insert(0, new ArchiveDossierGroupPathDto { Id = group.Id, Name = group.Name });
                currentGroupId = group.ParentId;
            }
            return groupPath;
        }
    }
}
