using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.PublishRequest;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/publish")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PublishRequestController : BaseController
    {
        private readonly IPublishRequestService _publishRequestService;

        public PublishRequestController(ILogger<PublishRequestController> logger, IPublishRequestService publishRequestService) : base(logger)
        {
            _publishRequestService = publishRequestService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_VIEW)]
        public ApiResponse FindRequestPaging([FromQuery] FindPagingPublishRequestDto dto)
        {
            try
            {
                return new(_publishRequestService.FindRequestPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_VIEW)]
        public ApiResponse FindRequestById([FromRoute] int id)
        {
            try
            {
                return new(_publishRequestService.FindRequestById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Người duyệt cũng gọi được để hạ mức (tự duyệt ngay)
        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_PROPOSE, PermissionConstants.FUNCTION_PUBLISH_APPROVE)]
        public async Task<ApiResponse> CreateRequest([FromBody] CreatePublishRequestDto dto)
        {
            try
            {
                return new(await _publishRequestService.CreateRequest(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/approve")]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_APPROVE)]
        public async Task<ApiResponse> ApproveRequest([FromRoute] int id, [FromBody] DecidePublishRequestDto dto)
        {
            try
            {
                return new(await _publishRequestService.ApproveRequest(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/reject")]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_APPROVE)]
        public async Task<ApiResponse> RejectRequest([FromRoute] int id, [FromBody] DecidePublishRequestDto dto)
        {
            try
            {
                await _publishRequestService.RejectRequest(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
