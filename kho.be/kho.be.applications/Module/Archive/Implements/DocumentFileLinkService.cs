using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.FileLink;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    // Hồ sơ gốc của tệp có ở nhiều hồ sơ Đang lưu cùng phông (cùng Sha256): chỉ ghi nhận, các văn bản còn lại giữ đặc tả và tệp của mình;
    // thay tệp bằng tài liệu liên kết làm khi đóng gói xuất
    public class DocumentFileLinkService : BaseService, IDocumentFileLinkService
    {
        private readonly IPreservationEventService _preservationEventService;

        public DocumentFileLinkService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DocumentFileLinkService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IPreservationEventService preservationEventService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _preservationEventService = preservationEventService;
        }

        // Văn bản của hồ sơ có tệp thuộc từ 2 hồ sơ Đang lưu cùng phông trở lên, kèm cờ là bản gốc / tệp đã có hồ sơ gốc; hồ sơ không Đang lưu thì rỗng
        public List<ViewDocumentFileFlagDto> FindSharedFlags(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindSharedFlags)} dossierId={dossierId}");
            var dossier = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.FondsId, d.Status }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (dossier.Status != ArchiveConst.STATUS_ACTIVE)
            {
                return [];
            }
            var dossierShas = _khoDbContext.ArchiveDocuments.Where(d => d.DossierId == dossierId).Select(d => d.Sha256);
            // Một truy vấn gom theo Sha256 trên index (FondsId, Sha256): số hồ sơ Đang lưu chứa từng tệp của hồ sơ này
            var sharedShas = (from d in _khoDbContext.ArchiveDocuments
                              join s in _khoDbContext.ArchiveDossiers on d.DossierId equals s.Id
                              where d.FondsId == dossier.FondsId && s.Status == ArchiveConst.STATUS_ACTIVE && dossierShas.Contains(d.Sha256)
                              group d.DossierId by d.Sha256 into g
                              where g.Distinct().Count() >= FileLinkConst.MIN_SHARED_DOSSIER_COUNT
                              select g.Key).ToList();
            if (sharedShas.Count == 0)
            {
                return [];
            }
            var originals = _khoDbContext.DocumentFileLinks.Where(l => l.FondsId == dossier.FondsId && sharedShas.Contains(l.Sha256))
                .ToDictionary(l => l.Sha256, l => l.OriginalDocumentId);
            return _khoDbContext.ArchiveDocuments.Where(d => d.DossierId == dossierId && sharedShas.Contains(d.Sha256))
                .Select(d => new { d.Id, d.Sha256 }).AsEnumerable()
                .Select(d => new ViewDocumentFileFlagDto
                {
                    DocumentId = d.Id,
                    HasOriginal = originals.ContainsKey(d.Sha256),
                    IsOriginal = originals.TryGetValue(d.Sha256, out var originalId) && originalId == d.Id,
                }).ToList();
        }

        // Tệp của văn bản và mọi văn bản cùng tệp ở các hồ sơ Đang lưu cùng phông (hồ sơ, phông, ngày vào kho, bản gốc)
        public ViewSharedFileDto FindShared(int documentId)
        {
            _logger.LogInformation($"{nameof(FindShared)} documentId={documentId}");
            var (document, items) = FindGroup(documentId);
            var originalId = _khoDbContext.DocumentFileLinks.Where(l => l.FondsId == document.FondsId && l.Sha256 == document.Sha256)
                .Select(l => (int?)l.OriginalDocumentId).FirstOrDefault();
            foreach (var item in items)
            {
                item.IsOriginal = item.DocumentId == originalId;
            }
            return new ViewSharedFileDto { FileName = document.FileName, Sha256 = document.Sha256, Items = items };
        }

        // Đặt / đổi hồ sơ gốc của tệp: lý do bắt buộc, bản gốc phải trong nhóm tệp trùng; xoá mềm dòng cũ, thêm dòng mới và ghi sự kiện
        // "metadata modification" cho mọi văn bản trong nhóm, một SaveChanges. Không bật AipOutdated
        public void SetOriginal(int documentId, SetOriginalDocumentDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SetOriginal)} documentId={documentId} dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFileLinkReasonRequired);
            }
            if (reason.Length > FileLinkConst.REASON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, FileLinkConst.REASON_MAX_LENGTH));
            }
            var (document, items) = FindGroup(documentId);
            var original = items.FirstOrDefault(i => i.DocumentId == dto.OriginalDocumentId);
            if (original == null)
            {
                // Văn bản cùng tệp nhưng hồ sơ không Đang lưu (vd Xem xét hủy) thì báo trạng thái, còn lại là không thuộc nhóm
                var sameFileInactive = (from d in _khoDbContext.ArchiveDocuments
                                        join s in _khoDbContext.ArchiveDossiers on d.DossierId equals s.Id
                                        where d.Id == dto.OriginalDocumentId && d.FondsId == document.FondsId && d.Sha256 == document.Sha256
                                            && s.Status != ArchiveConst.STATUS_ACTIVE
                                        select d.Id).Any();
                throw new UserFriendlyException(sameFileInactive ? ErrorCodes.ArchiveErrorFileLinkDossierNotActive : ErrorCodes.ArchiveErrorFileLinkOriginalNotInGroup);
            }
            var oldLink = _khoDbContext.DocumentFileLinks.FirstOrDefault(l => l.FondsId == document.FondsId && l.Sha256 == document.Sha256);
            if (oldLink?.OriginalDocumentId == original.DocumentId)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFileLinkAlreadyOriginal);
            }
            var now = GetVietnamTime();
            if (oldLink != null)
            {
                oldLink.Deleted = true;
                oldLink.DeletedBy = currentUserId;
                oldLink.DeletedDate = now;
            }
            _khoDbContext.DocumentFileLinks.Add(new DocumentFileLink
            {
                FondsId = document.FondsId,
                Sha256 = document.Sha256,
                OriginalDossierId = original.DossierId,
                OriginalDocumentId = original.DocumentId,
                Reason = reason,
                CreatedBy = currentUserId,
                CreatedDate = now,
            });
            var originalFileName = _khoDbContext.ArchiveDocuments.Where(d => d.Id == original.DocumentId).Select(d => d.FileName).First();
            var detail = String.Format(FileLinkConst.EVENT_SET_ORIGINAL_FORMAT, original.FileCode, originalFileName, reason);
            foreach (var item in items)
            {
                _preservationEventService.Add(item.DossierId, PreservationEventConst.OBJECT_DOCUMENT, item.DocumentId, PreservationEventConst.TYPE_METADATA_MODIFICATION,
                    detail.Length > PreservationEventConst.DETAIL_MAX_LENGTH ? detail[..PreservationEventConst.DETAIL_MAX_LENGTH] : detail,
                    PreservationEventConst.OUTCOME_SUCCESS, currentUserId);
            }
            AddAuditLog(AuditLogConstants.ACTION_ARCHIVE_FILE_LINK_SET, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FileLinkConst.AUDIT_SET_ORIGINAL_FORMAT, original.FileCode, originalFileName),
                oldLink == null ? null : new { oldLink.OriginalDossierId, oldLink.OriginalDocumentId },
                new { original.DossierId, original.DocumentId, Reason = reason });
            try
            {
                _khoDbContext.SaveChanges();
            }
            // Hai người đặt gốc cùng tệp một lúc: unique index (phông, SHA-256) chặn người sau
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                throw new UserFriendlyException(ErrorCodes.ConcurrencyConflict);
            }
        }

        // Hồ sơ gốc chuyển Xem xét hủy: gỡ mọi liên kết nó là gốc, ghi sự kiện cho văn bản cùng tệp ở các hồ sơ Đang lưu còn lại.
        // Chỉ thêm / sửa vào KhoDbContext, không SaveChanges, để lưu cùng lần quyết trùng
        public void RemoveByOriginalDossier(int dossierId)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(RemoveByOriginalDossier)} dossierId={dossierId}, userId={currentUserId}");
            RemoveLinks(dossierId, null, currentUserId, FileLinkConst.REMOVE_REASON_DISPOSAL, FileLinkConst.EVENT_REMOVE_ORIGINAL_FORMAT);
        }

        // Hồ sơ gốc / văn bản gốc (documentId có) đã huỷ: gỡ liên kết như RemoveByOriginalDossier, chạy trong tác vụ nền nên truyền người thực hiện.
        // Không SaveChanges, lưu cùng lần huỷ
        public void RemoveByDestroyed(int dossierId, int? documentId, string userId)
        {
            _logger.LogInformation($"{nameof(RemoveByDestroyed)} dossierId={dossierId}, documentId={documentId}, userId={userId}");
            RemoveLinks(dossierId, documentId, userId, FileLinkConst.REMOVE_REASON_DESTROYED, FileLinkConst.EVENT_REMOVE_DESTROYED_FORMAT);
        }

        private void RemoveLinks(int dossierId, int? documentId, string userId, string reason, string eventFormat)
        {
            var links = _khoDbContext.DocumentFileLinks.Where(l => l.OriginalDossierId == dossierId && (documentId == null || l.OriginalDocumentId == documentId)).ToList();
            if (links.Count == 0)
            {
                return;
            }
            var fileCode = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => d.FileCode).First();
            var now = GetVietnamTime();
            foreach (var link in links)
            {
                link.Deleted = true;
                link.DeletedBy = userId;
                link.DeletedDate = now;
                link.Reason = reason;
            }
            var fondsIds = links.Select(l => l.FondsId).Distinct().ToList();
            var shas = links.Select(l => l.Sha256).Distinct().ToList();
            var documents = _khoDbContext.ArchiveDocuments
                .Where(d => fondsIds.Contains(d.FondsId) && shas.Contains(d.Sha256) && d.DossierId != dossierId)
                .Select(d => new { d.Id, d.DossierId, d.FondsId, d.Sha256 }).ToList()
                .Where(d => links.Any(l => l.FondsId == d.FondsId && l.Sha256 == d.Sha256)).ToList();
            var dossierIds = documents.Select(d => d.DossierId).Distinct().ToList();
            // Đọc hồ sơ qua ngữ cảnh đang theo dõi: trạng thái lấy theo bản trong bộ nhớ, nên hồ sơ vừa Tiếp nhận trong cùng lần quyết
            // (chưa lưu) cũng tính là Đang lưu
            var activeDossierIds = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).ToList()
                .Where(d => d.Status == ArchiveConst.STATUS_ACTIVE).Select(d => d.Id).ToHashSet();
            var detail = String.Format(eventFormat, fileCode);
            foreach (var document in documents.Where(d => activeDossierIds.Contains(d.DossierId)))
            {
                _preservationEventService.Add(document.DossierId, PreservationEventConst.OBJECT_DOCUMENT, document.Id, PreservationEventConst.TYPE_METADATA_MODIFICATION,
                    detail, PreservationEventConst.OUTCOME_SUCCESS, userId);
            }
        }

        // Văn bản cần xem và nhóm tệp trùng của nó (văn bản cùng phông, cùng Sha256, hồ sơ Đang lưu), theo ngày vào kho rồi số thứ tự.
        // Văn bản không có hoặc hồ sơ không Đang lưu, hoặc tệp chỉ ở một hồ sơ thì báo lỗi
        private (ArchiveDocument Document, List<ViewSharedFileItemDto> Items) FindGroup(int documentId)
        {
            var document = _khoDbContext.ArchiveDocuments.FirstOrDefault(d => d.Id == documentId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            if (!_khoDbContext.ArchiveDossiers.Any(d => d.Id == document.DossierId && d.Status == ArchiveConst.STATUS_ACTIVE))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFileLinkDossierNotActive);
            }
            var items = (from d in _khoDbContext.ArchiveDocuments
                         join s in _khoDbContext.ArchiveDossiers on d.DossierId equals s.Id
                         join f in _khoDbContext.Fonds.IgnoreQueryFilters() on s.FondsId equals f.Id
                         where d.FondsId == document.FondsId && d.Sha256 == document.Sha256 && s.Status == ArchiveConst.STATUS_ACTIVE
                         orderby s.CreatedDate, s.Id, d.OrderNo
                         select new ViewSharedFileItemDto
                         {
                             DocumentId = d.Id,
                             OrderNo = d.OrderNo,
                             DossierId = s.Id,
                             FileCode = s.FileCode,
                             Title = s.Title,
                             FondsCode = f.Code,
                             ImportedDate = s.CreatedDate,
                         }).ToList();
            if (items.Select(i => i.DossierId).Distinct().Count() < FileLinkConst.MIN_SHARED_DOSSIER_COUNT)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFileLinkNotShared);
            }
            return (document, items);
        }
    }
}
