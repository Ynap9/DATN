using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    // Xuất lịch sử một hồ sơ lưu trữ ra PDF
    [Route("api/v{version:apiVersion}/archive/dossier")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveHistoryController : BaseController
    {
        private readonly IArchiveHistoryExportService _archiveHistoryExportService;

        public ArchiveHistoryController(ILogger<ArchiveHistoryController> logger, IArchiveHistoryExportService archiveHistoryExportService) : base(logger)
        {
            _archiveHistoryExportService = archiveHistoryExportService;
        }

        [HttpGet("{id:int}/history-export")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public IActionResult Export([FromRoute] int id)
        {
            try
            {
                var file = _archiveHistoryExportService.Export(id);
                Response.Headers.ContentDisposition = $"attachment; filename=\"{file.FileName}\"";
                return File(file.Content, file.ContentType);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
