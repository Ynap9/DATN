using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/dossier")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveDossierController : BaseController
    {
        private readonly IArchiveDossierService _archiveDossierService;
        private readonly IArchiveEditService _archiveEditService;

        public ArchiveDossierController(ILogger<ArchiveDossierController> logger, IArchiveDossierService archiveDossierService,
            IArchiveEditService archiveEditService) : base(logger)
        {
            _archiveDossierService = archiveDossierService;
            _archiveEditService = archiveEditService;
        }

        [HttpGet("tree")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindTree()
        {
            try
            {
                return new(_archiveDossierService.FindTree());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingArchiveDossierDto dto)
        {
            try
            {
                return new(_archiveDossierService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_archiveDossierService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/documents")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindDocuments([FromRoute] int id, [FromQuery] FindPagingArchiveDossierDocumentDto dto)
        {
            try
            {
                return new(_archiveDossierService.FindDocuments(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("document/{documentId}/file-url")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindDocumentFileUrl([FromRoute] int documentId)
        {
            try
            {
                return new(_archiveDossierService.FindDocumentFileUrl(documentId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/aip-url")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW)]
        public ApiResponse FindAipUrl([FromRoute] int id)
        {
            try
            {
                return new(_archiveDossierService.FindAipUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/duplicate")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindDuplicate([FromRoute] int id)
        {
            try
            {
                return new(_archiveDossierService.FindDuplicate(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/duplicate-decision")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE)]
        public async Task<ApiResponse> Decide([FromRoute] int id, [FromBody] DecideArchiveDuplicateDto dto)
        {
            try
            {
                await _archiveDossierService.Decide(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateArchiveDossierDto dto)
        {
            try
            {
                dto.Id = id;
                _archiveEditService.UpdateDossier(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/edit-logs")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindEditLogs([FromRoute] int id)
        {
            try
            {
                return new(_archiveEditService.FindDossierEditLogs(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("move-group")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse MoveGroup([FromBody] MoveArchiveDossierGroupDto dto)
        {
            try
            {
                return new(_archiveEditService.MoveGroup(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/rebuild-aip")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse RebuildAip([FromRoute] int id)
        {
            try
            {
                return new(_archiveEditService.RebuildAip(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
