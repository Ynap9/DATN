using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace kho.be.applications.Module.Archive.Implements
{
    public class ArchiveAipService : BaseService, IArchiveAipService
    {
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPackageArchiveExternal _packageArchiveExternal;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPermissionService _permissionService;
        private readonly ArchiveSettings _archiveSettings;

        public ArchiveAipService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveAipService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPackageConfigService packageConfigService, IPackageArchiveExternal packageArchiveExternal, IPreservationEventService preservationEventService,
            IBackgroundTaskService backgroundTaskService, IPermissionService permissionService, IOptions<ArchiveSettings> archiveSettings)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _packageConfigService = packageConfigService;
            _packageArchiveExternal = packageArchiveExternal;
            _preservationEventService = preservationEventService;
            _backgroundTaskService = backgroundTaskService;
            _permissionService = permissionService;
            _archiveSettings = archiveSettings.Value;
        }

        // Dựng gói AIP_hoso từ đặc tả hiện hành trong DB + PDF đã tách + đủ sự kiện PREMIS; giá trị giữ nguyên như lúc nộp (cách làm E-ARK)
        public async Task<string> BuildAsync(int dossierId, string? userId)
        {
            _logger.LogInformation($"{nameof(BuildAsync)} dossierId={dossierId}, userId={userId}");
            var dossier = _khoDbContext.ArchiveDossiers.AsNoTracking().FirstOrDefault(d => d.Id == dossierId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            _permissionService.EnsureDossierNotDestroyed(dossierId);
            // Mốc phiên bản: có người sửa đặc tả trong lúc dựng thì gói vừa dựng đã cũ, cờ AipOutdated phải giữ
            var startModifiedDate = dossier.ModifiedDate;
            if (String.IsNullOrWhiteSpace(_archiveSettings.Code))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, ArchiveConst.AIP_ARCHIVE_CODE_MISSING);
            }
            var fondsCode = _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == dossier.FondsId).Select(f => f.Code).First();
            var config = _packageConfigService.GetVerifyConfig(PackageConst.AIP_HOSO, PackageSchemaConst.METADATA_TYPES.ToList());
            var packageSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
            var textSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT);
            var arcFileCode = $"{_archiveSettings.Code}.{dossier.FileCode}";

            var dossierValues = _packageConfigService.BuildDossierElementValues(dossier);
            dossierValues[PackageSessionConst.ARC_FILE_CODE] = arcFileCode;
            var documents = _khoDbContext.ArchiveDocuments.AsNoTracking().Where(d => d.DossierId == dossierId).OrderBy(d => d.OrderNo).ToList();
            var documentIds = documents.Select(d => d.Id).ToList();
            // Chỉ trường TT05 ra gói; trường nội bộ của loại tài liệu không ghi ra
            var documentValues = (from v in _khoDbContext.ArchiveDocumentDatas
                                  join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                  where documentIds.Contains(v.DocumentId) && f.Source == DocumentTypeConst.SOURCE_TT05
                                  select new { v.DocumentId, f.Code, v.Value })
                                 .AsEnumerable()
                                 .GroupBy(v => v.DocumentId)
                                 .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));

            var missing = packageSchema.Fields
                .Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED && dossierValues.GetValueOrDefault(f.ElementName, String.Empty).Length == 0)
                .Select(f => String.Format(ArchiveConst.AIP_MISSING_FIELD_FORMAT, f.DisplayName, f.ElementName))
                .ToList();
            var files = new List<PackageArchiveFileDto>();
            foreach (var document in documents)
            {
                var values = documentValues.GetValueOrDefault(document.Id) ?? new Dictionary<string, string>();
                values[PackageSessionConst.ARC_FILE_CODE] = arcFileCode;
                values[PackageSessionConst.DOC_ORDINAL] = document.OrderNo.ToString(CultureInfo.InvariantCulture);
                missing.AddRange(textSchema.Fields
                    .Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED && values.GetValueOrDefault(f.ElementName, String.Empty).Length == 0)
                    .Select(f => String.Format(ArchiveConst.AIP_MISSING_DOCUMENT_FIELD_FORMAT, f.DisplayName, f.ElementName, document.DocId)));
                files.Add(new PackageArchiveFileDto
                {
                    MetadataType = PackageSchemaConst.METADATA_TEXT,
                    DocKey = document.DocId,
                    Extension = ArchiveConst.PDF_EXTENSION,
                    MimeType = ArchiveConst.PDF_MIME_TYPE,
                    ObjectKey = document.ObjectKey,
                    Sha256 = document.Sha256,
                    MetadataFilePrefix = textSchema.MetadataFilePrefix,
                    Metadata = textSchema.Fields
                        .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = values.GetValueOrDefault(f.ElementName, String.Empty) })
                        .ToList(),
                });
            }
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.AIP_MISSING_FIELDS_FORMAT, string.Join(", ", missing.Distinct())));
            }

            var objid = PackageUtils.BuildPackageObjid(PackageConst.AIP_HOSO, fondsCode, Guid.NewGuid());
            var docIds = documents.ToDictionary(d => d.Id, d => d.DocId);
            var events = (from e in _khoDbContext.PreservationEvents
                          join u in _khoDbContext.Users on e.AgentUserId equals u.Id into agents
                          from u in agents.DefaultIfEmpty()
                          where e.DossierId == dossierId
                          orderby e.EventDate, e.Id
                          select new { e.ObjectType, e.ObjectId, e.EventType, e.EventDate, e.Detail, e.Outcome, AgentName = u != null ? u.FullName : PreservationEventConst.AGENT_SYSTEM })
                         .AsEnumerable()
                         .Select(e => new PackageArchiveEventDto
                         {
                             EventType = e.EventType,
                             EventDate = e.EventDate,
                             AgentName = e.AgentName,
                             Detail = e.Detail,
                             IsSuccess = e.Outcome == PreservationEventConst.OUTCOME_SUCCESS,
                             ObjectIdentifier = e.ObjectType == PreservationEventConst.OBJECT_DOCUMENT ? docIds.GetValueOrDefault(e.ObjectId, objid) : objid,
                         })
                         .ToList();
            var builtBy = userId != null
                ? _khoDbContext.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefault() ?? PreservationEventConst.AGENT_SYSTEM
                : PreservationEventConst.AGENT_SYSTEM;
            var archive = new PackageArchiveDto
            {
                PackageType = PackageConst.AIP_HOSO,
                Objid = objid,
                PackageCode = dossier.FileCode,
                FondsCode = fondsCode,
                BuiltBy = builtBy,
                ArchiveCode = _archiveSettings.Code,
                ArchiveName = _archiveSettings.Name,
                MetadataFilePrefix = packageSchema.MetadataFilePrefix,
                Metadata = packageSchema.Fields
                    .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = dossierValues.GetValueOrDefault(f.ElementName, String.Empty) })
                    .ToList(),
                Schemas = config.Schemas
                    .Select(s => new PackageArchiveSchemaDto { XsdFileName = s.XsdFileName, ElementNames = s.Fields.Select(f => f.ElementName).ToList() })
                    .ToList(),
                Files = files,
                Events = events,
            };

            var now = GetVietnamTime();
            var objectKey = String.Format(ArchiveConst.AIP_KEY_FORMAT, dossierId, now.ToString(ArchiveConst.AIP_TIME_FORMAT, CultureInfo.InvariantCulture));
            await _packageArchiveExternal.BuildAsync(archive, objectKey);

            var builtDate = GetVietnamTime();
            // Tắt cờ chỉ khi không ai sửa đặc tả trong lúc dựng; ExecuteUpdate không đổi ModifiedDate nên mốc phiên bản giữ nguyên
            var clearedCount = _khoDbContext.ArchiveDossiers
                .Where(d => d.Id == dossierId && d.ModifiedDate == startModifiedDate)
                .ExecuteUpdate(s => s
                    .SetProperty(d => d.AipObjectKey, objectKey)
                    .SetProperty(d => d.AipObjid, objid)
                    .SetProperty(d => d.AipBuiltDate, builtDate)
                    .SetProperty(d => d.AipOutdated, false));
            if (clearedCount == 0)
            {
                _khoDbContext.ArchiveDossiers
                    .Where(d => d.Id == dossierId)
                    .ExecuteUpdate(s => s
                        .SetProperty(d => d.AipObjectKey, objectKey)
                        .SetProperty(d => d.AipObjid, objid)
                        .SetProperty(d => d.AipBuiltDate, builtDate));
            }
            var fileName = objectKey[(objectKey.LastIndexOf('/') + 1)..];
            _preservationEventService.Add(dossierId, PreservationEventConst.OBJECT_DOSSIER, dossierId, PreservationEventConst.TYPE_INFORMATION_PACKAGE_CREATION,
                dossier.AipObjectKey == null ? String.Format(ArchiveConst.EVENT_AIP_BUILT_FORMAT, fileName) : ArchiveConst.EVENT_AIP_UPDATED,
                PreservationEventConst.OUTCOME_SUCCESS, userId);
            _khoDbContext.SaveChanges();
            return objectKey;
        }

        // Đưa việc dựng lại AIP của một hồ sơ vào tác vụ nền; khoá theo hồ sơ để không hai lần dựng cùng lúc
        public int EnqueueBuild(int dossierId, Guid requestId)
        {
            _logger.LogInformation($"{nameof(EnqueueBuild)} dossierId={dossierId}, requestId={requestId}");
            return _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_ARCHIVE_AIP_BUILD, ArchiveConst.REF_TYPE_DOSSIER, dossierId.ToString(CultureInfo.InvariantCulture),
                requestId, new ArchiveAipTaskParametersDto { DossierId = dossierId }, String.Format(ArchiveConst.AIP_EXCLUSIVE_KEY_FORMAT, dossierId));
        }

        // Đang có tác vụ Cập nhật AIP giữ khoá của hồ sơ thì lần dựng khác bỏ qua để tác vụ đó dựng
        public bool IsBuildTaskRunning(int dossierId)
        {
            var exclusiveKey = String.Format(ArchiveConst.AIP_EXCLUSIVE_KEY_FORMAT, dossierId);
            return _khoDbContext.BackgroundTasks.Any(t => t.ExclusiveKey == exclusiveKey);
        }
    }
}
