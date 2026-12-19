using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.StorageMedium;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/storage-medium")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class StorageMediumController : BaseController
    {
        private readonly IStorageMediumService _storageMediumService;

        public StorageMediumController(ILogger<StorageMediumController> logger, IStorageMediumService storageMediumService) : base(logger)
        {
            _storageMediumService = storageMediumService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingStorageMediumDto dto)
        {
            try
            {
                return new(_storageMediumService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_storageMediumService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("in-use")]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW)]
        public ApiResponse FindInUseOptions()
        {
            try
            {
                return new(_storageMediumService.FindInUseOptions());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE)]
        public ApiResponse Create([FromBody] SaveStorageMediumDto dto)
        {
            try
            {
                return new(_storageMediumService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] SaveStorageMediumDto dto)
        {
            try
            {
                _storageMediumService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}/status")]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE)]
        public ApiResponse ChangeStatus([FromRoute] int id, [FromBody] ChangeStorageMediumStatusDto dto)
        {
            try
            {
                _storageMediumService.ChangeStatus(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE)]
        public ApiResponse Delete([FromRoute] int id)
        {
            try
            {
                _storageMediumService.Delete(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
