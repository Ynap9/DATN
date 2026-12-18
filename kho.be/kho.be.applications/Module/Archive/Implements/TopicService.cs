using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.Topic;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class TopicService : BaseService, ITopicService
    {
        public TopicService(KhoDbContext khoDbContext, IMapper mapper, ILogger<TopicService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Danh sách chuyên đề theo tên, kèm số hồ sơ đang tham chiếu
        public List<GetListTopicDto> FindAll(FindTopicDto dto)
        {
            _logger.LogInformation($"{nameof(FindAll)} dto={JsonSerializer.Serialize(dto)}");
            var keyword = dto.Keyword?.Trim();
            return (from t in _khoDbContext.Topics
                    where string.IsNullOrEmpty(keyword) || t.Name.Contains(keyword)
                    orderby t.Name
                    select new GetListTopicDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        DossierCount = (from td in _khoDbContext.TopicDossiers
                                        join d in _khoDbContext.ArchiveDossiers on td.DossierId equals d.Id
                                        where td.TopicId == t.Id
                                        select td.Id).Count(),
                        PublishedDossierCount = (from td in _khoDbContext.TopicDossiers
                                                 join d in _khoDbContext.ArchiveDossiers on td.DossierId equals d.Id
                                                 where td.TopicId == t.Id && d.Status == ArchiveConst.STATUS_ACTIVE && d.PublishLevel >= PublishConst.LEVEL_CATALOG
                                                 select td.Id).Count(),
                        IsPublic = t.IsPublic,
                        NationalityScope = t.NationalityScope,
                        OrganizationScope = t.OrganizationScope,
                    }).ToList();
        }

        // Chi tiết chuyên đề: tên, mô tả, số hồ sơ
        public FindTopicByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            return (from t in _khoDbContext.Topics
                    where t.Id == id
                    select new FindTopicByIdDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Description = t.Description,
                        DossierCount = (from td in _khoDbContext.TopicDossiers
                                        join d in _khoDbContext.ArchiveDossiers on td.DossierId equals d.Id
                                        where td.TopicId == t.Id
                                        select td.Id).Count(),
                        PublishedDossierCount = (from td in _khoDbContext.TopicDossiers
                                                 join d in _khoDbContext.ArchiveDossiers on td.DossierId equals d.Id
                                                 where td.TopicId == t.Id && d.Status == ArchiveConst.STATUS_ACTIVE && d.PublishLevel >= PublishConst.LEVEL_CATALOG
                                                 select td.Id).Count(),
                        IsPublic = t.IsPublic,
                        NationalityScope = t.NationalityScope,
                        OrganizationScope = t.OrganizationScope,
                    }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
        }

        // Thêm chuyên đề; tên bắt buộc và không trùng chuyên đề khác
        public int Create(CreateTopicDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            var topic = new Topic();
            ApplyTopicInfo(topic, dto.Name, dto.Description);
            _khoDbContext.Topics.Add(topic);
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(TopicConst.AUDIT_CREATE_FORMAT, topic.Name), null, new { topic.Name, topic.Description });
            _khoDbContext.SaveChanges();
            return topic.Id;
        }

        // Sửa tên, mô tả chuyên đề
        public void Update(int id, UpdateTopicDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var topic = _khoDbContext.Topics.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            var oldData = new { topic.Name, topic.Description };
            ApplyTopicInfo(topic, dto.Name, dto.Description);
            topic.ModifiedBy = getCurrentUserId();
            topic.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(TopicConst.AUDIT_UPDATE_FORMAT, topic.Name), oldData, new { topic.Name, topic.Description });
            _khoDbContext.SaveChanges();
        }

        // Bật / tắt trưng bày chuyên đề cho độc giả kèm khoanh vùng; người duyệt công bố bật thẳng, không qua đề xuất
        public void UpdatePublic(int id, UpdateTopicPublicDto dto)
        {
            _logger.LogInformation($"{nameof(UpdatePublic)} id={id} dto={JsonSerializer.Serialize(dto)}");
            if ((dto.NationalityScope != null && !ReaderConst.NATIONALITY_NAMES.ContainsKey(dto.NationalityScope.Value))
                || (dto.OrganizationScope != null && !ReaderConst.ORGANIZATION_NAMES.ContainsKey(dto.OrganizationScope.Value)))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorPublishInvalid);
            }
            var topic = _khoDbContext.Topics.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            var oldData = new { topic.IsPublic, topic.NationalityScope, topic.OrganizationScope };
            topic.IsPublic = dto.IsPublic;
            // Không trưng bày thì khoanh vùng không còn nghĩa
            topic.NationalityScope = dto.IsPublic ? dto.NationalityScope : null;
            topic.OrganizationScope = dto.IsPublic ? dto.OrganizationScope : null;
            topic.ModifiedBy = getCurrentUserId();
            topic.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(PublishConst.AUDIT_TOPIC_PUBLIC_FORMAT, topic.Name, topic.IsPublic ? PublishConst.TOPIC_PUBLIC_ON : PublishConst.TOPIC_PUBLIC_OFF),
                oldData, new { topic.IsPublic, topic.NationalityScope, topic.OrganizationScope });
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm chuyên đề và mọi tham chiếu của nó; hồ sơ vẫn ở nguyên phông và nhóm
        public void Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)} id={id}");
            var topic = _khoDbContext.Topics.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            var links = _khoDbContext.TopicDossiers.Where(td => td.TopicId == id).ToList();
            topic.Deleted = true;
            foreach (var link in links)
            {
                link.Deleted = true;
            }
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(TopicConst.AUDIT_DELETE_FORMAT, topic.Name), new { topic.Name, topic.Description, DossierIds = links.Select(l => l.DossierId).ToList() }, null);
            _khoDbContext.SaveChanges();
        }

        // Phân trang hồ sơ của chuyên đề, tìm theo mã / tiêu đề; hồ sơ mọi trạng thái (hồ sơ Xem xét hủy vẫn giữ tham chiếu)
        public PagingResult<GetListTopicDossierDto> FindDossiers(int topicId, FindPagingTopicDossierDto dto)
        {
            _logger.LogInformation($"{nameof(FindDossiers)} topicId={topicId} dto={JsonSerializer.Serialize(dto)}");
            if (!_khoDbContext.Topics.Any(t => t.Id == topicId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            }
            var query = from td in _khoDbContext.TopicDossiers
                        join d in _khoDbContext.ArchiveDossiers on td.DossierId equals d.Id
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        // IgnoreQueryFilters bỏ lọc xoá mềm của cả câu truy vấn nên phải lọc tường minh tham chiếu và hồ sơ
                        where td.TopicId == topicId && !td.Deleted && !d.Deleted
                            && (string.IsNullOrEmpty(dto.Keyword) || d.FileCode.Contains(dto.Keyword) || d.Title.Contains(dto.Keyword))
                        orderby d.FileCode, d.Id
                        select new GetListTopicDossierDto
                        {
                            Id = d.Id,
                            FileCode = d.FileCode,
                            Title = d.Title,
                            FondsId = d.FondsId,
                            FondsCode = f.Code,
                            FromYear = d.StartDate != null ? d.StartDate.Value.Year : null,
                            ToYear = d.EndDate != null ? d.EndDate.Value.Year : null,
                            Status = d.Status,
                            PublishLevel = d.PublishLevel,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.StatusName = ArchiveConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(item.PublishLevel, String.Empty);
            }
            return new PagingResult<GetListTopicDossierDto> { Items = items, TotalItems = total };
        }

        // Gắn nhiều hồ sơ vào chuyên đề: chỉ hồ sơ Đang lưu, phông nào cũng được; hồ sơ đã có trong chuyên đề thì bỏ qua
        public void AddDossiers(int topicId, AddTopicDossiersDto dto)
        {
            _logger.LogInformation($"{nameof(AddDossiers)} topicId={topicId} dto={JsonSerializer.Serialize(dto)}");
            var topic = _khoDbContext.Topics.FirstOrDefault(t => t.Id == topicId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            var dossierIds = dto.DossierIds.Distinct().ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).Select(d => new { d.Id, d.Status }).ToList();
            if (dossiers.Count != dossierIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            }
            // Cả lượt bị từ chối khi có hồ sơ vừa đổi trạng thái, người dùng tải lại danh sách rồi chọn lại
            if (dossiers.Any(d => d.Status != ArchiveConst.STATUS_ACTIVE))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicDossierNotActive);
            }
            var existingIds = _khoDbContext.TopicDossiers.Where(td => td.TopicId == topicId).Select(td => td.DossierId).ToList();
            var addedIds = dossierIds.Except(existingIds).ToList();
            if (addedIds.Count == 0)
            {
                return;
            }
            _khoDbContext.TopicDossiers.AddRange(addedIds.Select(dossierId => new TopicDossier { TopicId = topicId, DossierId = dossierId }));
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(TopicConst.AUDIT_ADD_DOSSIERS_FORMAT, addedIds.Count, topic.Name), null, new { DossierIds = addedIds });
            _khoDbContext.SaveChanges();
        }

        // Bỏ hồ sơ khỏi chuyên đề: chỉ xoá tham chiếu, không đụng hồ sơ
        public void RemoveDossier(int topicId, int dossierId)
        {
            _logger.LogInformation($"{nameof(RemoveDossier)} topicId={topicId} dossierId={dossierId}");
            var topic = _khoDbContext.Topics.FirstOrDefault(t => t.Id == topicId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            var link = _khoDbContext.TopicDossiers.FirstOrDefault(td => td.TopicId == topicId && td.DossierId == dossierId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            link.Deleted = true;
            var fileCode = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => d.FileCode).First();
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(TopicConst.AUDIT_REMOVE_DOSSIER_FORMAT, fileCode, topic.Name), new { DossierId = dossierId }, null);
            _khoDbContext.SaveChanges();
        }

        // Id các chuyên đề đang chứa hồ sơ, để hộp chọn ở trang hồ sơ đánh dấu sẵn
        public List<int> FindTopicsOfDossier(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindTopicsOfDossier)} dossierId={dossierId}");
            if (!_khoDbContext.ArchiveDossiers.Any(d => d.Id == dossierId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            }
            return (from td in _khoDbContext.TopicDossiers
                    join t in _khoDbContext.Topics on td.TopicId equals t.Id
                    where td.DossierId == dossierId
                    select t.Id).ToList();
        }

        // Đặt lại các chuyên đề chứa hồ sơ: gắn mới chỉ khi hồ sơ Đang lưu, bỏ ra thì được với mọi trạng thái
        public void SetTopicsOfDossier(int dossierId, SetDossierTopicsDto dto)
        {
            _logger.LogInformation($"{nameof(SetTopicsOfDossier)} dossierId={dossierId} dto={JsonSerializer.Serialize(dto)}");
            var dossier = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.Id, d.FileCode, d.Status }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            var topicIds = dto.TopicIds.Distinct().ToList();
            if (_khoDbContext.Topics.Count(t => topicIds.Contains(t.Id)) != topicIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNotFound);
            }
            var links = (from td in _khoDbContext.TopicDossiers
                         join t in _khoDbContext.Topics on td.TopicId equals t.Id
                         where td.DossierId == dossierId
                         select td).ToList();
            var oldTopicIds = links.Select(l => l.TopicId).ToList();
            var addedIds = topicIds.Except(oldTopicIds).ToList();
            var removedLinks = links.Where(l => !topicIds.Contains(l.TopicId)).ToList();
            if (addedIds.Count == 0 && removedLinks.Count == 0)
            {
                return;
            }
            if (addedIds.Count > 0 && dossier.Status != ArchiveConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicDossierNotActive);
            }
            foreach (var link in removedLinks)
            {
                link.Deleted = true;
            }
            _khoDbContext.TopicDossiers.AddRange(addedIds.Select(topicId => new TopicDossier { TopicId = topicId, DossierId = dossierId }));
            AddAuditLog(AuditLogConstants.ACTION_TOPIC_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(TopicConst.AUDIT_SET_DOSSIER_TOPICS_FORMAT, dossier.FileCode), new { TopicIds = oldTopicIds }, new { TopicIds = topicIds });
            _khoDbContext.SaveChanges();
        }

        // Kiểm và gán tên, mô tả chung của thêm / sửa chuyên đề
        private void ApplyTopicInfo(Topic topic, string name, string? description)
        {
            name = name?.Trim() ?? String.Empty;
            if (name.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNameRequired);
            }
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (name.Length > TopicConst.NAME_MAX_LENGTH || description?.Length > TopicConst.DESCRIPTION_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    String.Format(TopicConst.TEXT_TOO_LONG_FORMAT, TopicConst.NAME_MAX_LENGTH, TopicConst.DESCRIPTION_MAX_LENGTH));
            }
            if (_khoDbContext.Topics.Any(t => t.Name == name && t.Id != topic.Id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorTopicNameExists);
            }
            topic.Name = name;
            topic.Description = description;
        }
    }
}
