using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.DigitalSignature.Dtos.Template;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.DigitalSignature
{
    [Route("api/v{version:apiVersion}/digital-signature/template")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class TemplateController : BaseController
    {
        private readonly ITemplateService _templateService;
        public TemplateController(ILogger<TemplateController> logger, ITemplateService templateService) : base(logger)
        {
            _templateService = templateService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse FindPaging([FromQuery] FindPagingTemplateDto dto)
        {
            try
            {
                var data = _templateService.FindPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("sample-file")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public IActionResult GetSampleFile()
        {
            try
            {
                var file = _templateService.GetSampleFile();
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                var data = _templateService.FindById(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_CREATE, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse Create([FromBody] CreateTemplateDto dto)
        {
            try
            {
                var data = _templateService.Create(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_UPDATE, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateTemplateDto dto)
        {
            try
            {
                _templateService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/config")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_UPDATE, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public async Task<ApiResponse> UpdateConfig([FromRoute] int id, [FromForm] UpdateConfigTemplateDto dto)
        {
            try
            {
                var data = await _templateService.UpdateConfig(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id}")]
        [Permission(PermissionConstants.FUNCTION_TEMPLATE_DELETE, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public async Task<ApiResponse> Delete([FromRoute] int id)
        {
            try
            {
                await _templateService.Delete(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
