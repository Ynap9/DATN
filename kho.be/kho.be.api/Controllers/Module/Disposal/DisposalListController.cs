using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Disposal
{
    [Route("api/v{version:apiVersion}/disposal/list")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DisposalListController : BaseController
    {
        private readonly IDisposalListService _disposalListService;

        public DisposalListController(ILogger<DisposalListController> logger, IDisposalListService disposalListService) : base(logger)
        {
            _disposalListService = disposalListService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingDisposalListDto dto)
        {
            try
            {
                return new(_disposalListService.FindListPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("years")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW)]
        public ApiResponse FindYears()
        {
            try
            {
                return new(_disposalListService.FindListYears());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("scan")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE)]
        public async Task<ApiResponse> Scan()
        {
            try
            {
                return new(await _disposalListService.ScanExpired());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}/note")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE)]
        public ApiResponse UpdateNote([FromRoute] int id, [FromBody] UpdateDisposalNoteDto dto)
        {
            try
            {
                _disposalListService.UpdateNote(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/extend")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE)]
        public ApiResponse FindExtendForm([FromRoute] int id)
        {
            try
            {
                return new(_disposalListService.FindExtendForm(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/extend")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE)]
        public ApiResponse Extend([FromRoute] int id, [FromBody] ExtendDisposalItemDto dto)
        {
            try
            {
                _disposalListService.ExtendItem(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/retain")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE)]
        public ApiResponse Retain([FromRoute] int id, [FromBody] RetainDisposalItemDto dto)
        {
            try
            {
                _disposalListService.Retain(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("file")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW)]
        public IActionResult Export([FromQuery] ExportDisposalListDto dto)
        {
            try
            {
                var file = _disposalListService.ExportList(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
