using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Packaging.Dtos.PackageBuild;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.Packaging
{
    [Route("api/v{version:apiVersion}/packaging/session")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PackageSessionController : BaseController
    {
        private readonly IPackageSessionService _packageSessionService;
        private readonly IPackageBuildService _packageBuildService;
        public PackageSessionController(ILogger<PackageSessionController> logger, IPackageSessionService packageSessionService, IPackageBuildService packageBuildService) : base(logger)
        {
            _packageSessionService = packageSessionService;
            _packageBuildService = packageBuildService;
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse Create([FromBody] CreatePackageSessionDto dto)
        {
            try
            {
                var data = _packageSessionService.Create(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/files")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        [RequestSizeLimit(PackageSessionConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = PackageSessionConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> AddFiles([FromRoute] int id, [FromForm] AddFilesPackageSessionDto dto)
        {
            try
            {
                var data = await _packageSessionService.AddFiles(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/start")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse Start([FromRoute] int id)
        {
            try
            {
                var data = _packageSessionService.Start(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/progress")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse GetProgress([FromRoute] int id)
        {
            try
            {
                var data = _packageSessionService.GetProgress(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/result")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse GetResult([FromRoute] int id)
        {
            try
            {
                var data = _packageSessionService.GetResult(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/documents")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse FindDocumentPaging([FromRoute] int id, [FromQuery] FindPagingPackageDocumentDto dto)
        {
            try
            {
                var data = _packageSessionService.FindDocumentPaging(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/cancel")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public async Task<ApiResponse> Cancel([FromRoute] int id)
        {
            try
            {
                var data = await _packageSessionService.Cancel(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/build")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public async Task<ApiResponse> Build([FromRoute] int id, [FromBody] BuildPackageSessionDto dto)
        {
            try
            {
                var data = await _packageBuildService.Build(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/build-progress")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse GetBuildProgress([FromRoute] int id)
        {
            try
            {
                var data = _packageBuildService.GetBuildProgress(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/packages")]
        [Permission(PermissionConstants.FUNCTION_PACKAGE_BUILD)]
        public ApiResponse GetPackages([FromRoute] int id)
        {
            try
            {
                var data = _packageBuildService.GetPackages(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
