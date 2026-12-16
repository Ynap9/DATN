using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Packaging.Dtos.PackageConfig;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.Packaging
{
    [Route("api/v{version:apiVersion}/packaging/config")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PackageConfigController : BaseController
    {
        private readonly IPackageConfigService _packageConfigService;
        public PackageConfigController(ILogger<PackageConfigController> logger, IPackageConfigService packageConfigService) : base(logger)
        {
            _packageConfigService = packageConfigService;
        }

        [HttpGet("dropdown")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW)]
        public ApiResponse GetPackageTypeDropDown()
        {
            try
            {
                var data = _packageConfigService.GetPackageTypeDropDown();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW)]
        public ApiResponse FindFieldPaging([FromQuery] FindPagingPackageSchemaFieldDto dto)
        {
            try
            {
                var data = _packageConfigService.FindFieldPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("excel-template")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW)]
        public IActionResult ExportExcelTemplate([FromQuery] ExportPackageExcelTemplateDto dto)
        {
            try
            {
                var file = _packageConfigService.ExportExcelTemplate(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
