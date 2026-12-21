using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.Ledger;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/ledger")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class LedgerController : BaseController
    {
        private readonly ILedgerService _ledgerService;

        public LedgerController(ILogger<LedgerController> logger, ILedgerService ledgerService) : base(logger)
        {
            _ledgerService = ledgerService;
        }

        [HttpGet("reader")]
        [Permission(PermissionConstants.FUNCTION_LEDGER_VIEW)]
        public ApiResponse FindReaderLedger([FromQuery] FindPagingLedgerDto dto)
        {
            try
            {
                return new(_ledgerService.FindReaderLedger(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("read-request")]
        [Permission(PermissionConstants.FUNCTION_LEDGER_VIEW)]
        public ApiResponse FindReadRequestLedger([FromQuery] FindPagingLedgerDto dto)
        {
            try
            {
                return new(_ledgerService.FindReadRequestLedger(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("copy-request")]
        [Permission(PermissionConstants.FUNCTION_LEDGER_VIEW)]
        public ApiResponse FindCopyRequestLedger([FromQuery] FindPagingLedgerDto dto)
        {
            try
            {
                return new(_ledgerService.FindCopyRequestLedger(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("auth")]
        [Permission(PermissionConstants.FUNCTION_LEDGER_VIEW)]
        public ApiResponse FindAuthLedger([FromQuery] FindPagingLedgerDto dto)
        {
            try
            {
                return new(_ledgerService.FindAuthLedger(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("export")]
        [Permission(PermissionConstants.FUNCTION_LEDGER_VIEW)]
        public IActionResult Export([FromQuery] ExportLedgerDto dto)
        {
            try
            {
                var file = _ledgerService.Export(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
