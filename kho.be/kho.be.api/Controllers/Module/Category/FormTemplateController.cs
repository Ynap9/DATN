using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Category.Dtos.FormTemplate;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Category
{
    [Route("api/v{version:apiVersion}/category/form-template")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class FormTemplateController : BaseController
    {
        private readonly IFormTemplateService _formTemplateService;

        public FormTemplateController(ILogger<FormTemplateController> logger, IFormTemplateService formTemplateService) : base(logger)
        {
            _formTemplateService = formTemplateService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingFormTemplateDto dto)
        {
            try
            {
                return new(_formTemplateService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{code}")]
        [Permission(PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW)]
        public ApiResponse FindByCode([FromRoute] string code)
        {
            try
            {
                return new(_formTemplateService.FindByCode(code));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{code}/texts")]
        [Permission(PermissionConstants.FUNCTION_FORM_TEMPLATE_UPDATE)]
        public ApiResponse UpdateTexts([FromRoute] string code, [FromBody] UpdateFormTemplateTextsDto dto)
        {
            try
            {
                _formTemplateService.UpdateTexts(code, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Trả PDF inline để xem trong trang; lỗi thì trả ApiResponse như các API khác
        [HttpPost("{code}/preview")]
        [Permission(PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW)]
        public IActionResult Preview([FromRoute] string code, [FromBody] PreviewFormTemplateDto dto)
        {
            try
            {
                var pdf = _formTemplateService.Preview(code, dto);
                Response.Headers.ContentDisposition = $"inline; filename=\"{code.ToUpperInvariant()}.pdf\"";
                return File(pdf, "application/pdf");
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
