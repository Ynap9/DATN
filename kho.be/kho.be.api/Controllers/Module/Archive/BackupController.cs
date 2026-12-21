using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.api.Filters;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    // Sao lưu và phục hồi: lượt sao lưu, nhật ký / biên bản / báo cáo quý / hồ sơ quá trình, sự cố và phục hồi. Bộ lọc khoá ghi cho controller này đi qua
    [Route("api/v{version:apiVersion}/archive/backup")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class BackupController : BaseController
    {
        private readonly IBackupService _backupService;
        private readonly IBackupIncidentService _backupIncidentService;

        public BackupController(ILogger<BackupController> logger, IBackupService backupService, IBackupIncidentService backupIncidentService) : base(logger)
        {
            _backupService = backupService;
            _backupIncidentService = backupIncidentService;
        }

        [HttpGet("run/paging")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public ApiResponse FindRunPaging([FromQuery] FindPagingBackupRunDto dto)
        {
            try
            {
                return new(_backupService.FindRunPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public ApiResponse FindRun([FromRoute] int id)
        {
            try
            {
                return new(_backupService.FindRun(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}/errors")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public async Task<ApiResponse> FindRunFileErrors([FromRoute] int id, [FromQuery] BaseRequestPagingDto dto)
        {
            try
            {
                return new(await _backupService.FindRunFileErrors(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("run")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse Start([FromBody] StartBackupDto dto)
        {
            try
            {
                var runId = _backupService.Start(dto);
                BackupLockFilter.ResetCache();
                return new(runId);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("run/{id:int}/report")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse UpdateRunReport([FromRoute] int id, [FromBody] UpdateBackupRunReportDto dto)
        {
            try
            {
                _backupService.UpdateRunReport(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}/database-url")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse FindDatabaseFileUrl([FromRoute] int id)
        {
            try
            {
                return new(_backupService.FindDatabaseFileUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}/report-export")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public IActionResult ExportRunReport([FromRoute] int id) => ToFile(() => _backupService.ExportRunReport(id));

        [HttpGet("log-export")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public IActionResult ExportLog([FromQuery] DateTime fromDate, [FromQuery] DateTime toDate) => ToFile(() => _backupService.ExportLog(fromDate, toDate));

        [HttpGet("quarter-export")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public IActionResult ExportQuarterReport([FromQuery] int year, [FromQuery] int quarter) => ToFile(() => _backupService.ExportQuarterReport(year, quarter));

        [HttpGet("process-zip")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public IActionResult CreateProcessZip([FromQuery] DateTime fromDate, [FromQuery] DateTime toDate) => ToFile(() => _backupService.CreateProcessZip(fromDate, toDate));

        [HttpGet("incident/paging")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public ApiResponse FindIncidentPaging([FromQuery] FindPagingBackupIncidentDto dto)
        {
            try
            {
                return new(_backupIncidentService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("incident/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public ApiResponse FindIncident([FromRoute] int id)
        {
            try
            {
                return new(_backupIncidentService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("incident")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse CreateIncident([FromBody] SaveBackupIncidentDto dto)
        {
            try
            {
                return new(_backupIncidentService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("incident/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse UpdateIncident([FromRoute] int id, [FromBody] SaveBackupIncidentDto dto)
        {
            try
            {
                _backupIncidentService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("incident/{id:int}/suggest-run")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse SuggestRestoreRun([FromRoute] int id)
        {
            try
            {
                return new(_backupIncidentService.SuggestRestoreRun(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("incident/{id:int}/restore")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse RestoreFiles([FromRoute] int id, [FromBody] RestoreBackupFilesDto dto)
        {
            try
            {
                return new(_backupIncidentService.RestoreFiles(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("incident/{id:int}/database-restore")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public ApiResponse RecordDatabaseRestore([FromRoute] int id, [FromBody] RecordDatabaseRestoreDto dto)
        {
            try
            {
                _backupIncidentService.RecordDatabaseRestore(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("incident/{id:int}/report-export")]
        [Permission(PermissionConstants.FUNCTION_BACKUP_VIEW)]
        public IActionResult ExportIncidentReport([FromRoute] int id) => ToFile(() => _backupIncidentService.ExportReport(id));

        // Chạy job định kỳ ngay (Gia tăng / Đầy đủ theo kind, kind 0 = dọn) để kiểm trên máy dev
        [HttpPost("dev-job")]
        [DevelopmentOnly]
        [Permission(PermissionConstants.FUNCTION_BACKUP_UPDATE)]
        public async Task<ApiResponse> DevJob([FromQuery] int kind)
        {
            try
            {
                if (kind == 0)
                {
                    return new(await _backupService.Purge());
                }
                await _backupService.RunScheduled(kind);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        private IActionResult ToFile(Func<ExportFileDto> export)
        {
            try
            {
                var file = export();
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
