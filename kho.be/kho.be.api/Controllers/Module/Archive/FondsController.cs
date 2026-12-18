using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.Fonds;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/fonds")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class FondsController : BaseController
    {
        private readonly IFondsService _fondsService;

        public FondsController(ILogger<FondsController> logger, IFondsService fondsService) : base(logger)
        {
            _fondsService = fondsService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingFondsDto dto)
        {
            try
            {
                return new(_fondsService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("open-for-import")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW, PermissionConstants.FUNCTION_ARCHIVE_IMPORT)]
        public ApiResponse FindOpenForImport()
        {
            try
            {
                return new(_fondsService.FindOpenForImport());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("languages")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW)]
        public ApiResponse FindLanguages()
        {
            try
            {
                return new(_fondsService.FindLanguages());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_fondsService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse Create([FromBody] CreateFondsDto dto)
        {
            try
            {
                return new(_fondsService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateFondsDto dto)
        {
            try
            {
                _fondsService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/close")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse Close([FromRoute] int id, [FromBody] CloseFondsDto dto)
        {
            try
            {
                _fondsService.Close(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/classification-type")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse UpdateClassificationType([FromRoute] int id, [FromBody] UpdateClassificationTypeDto dto)
        {
            try
            {
                _fondsService.UpdateClassificationType(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/groups")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW, PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindGroupTree([FromRoute] int id)
        {
            try
            {
                return new(_fondsService.FindGroupTree(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/groups")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse CreateGroup([FromRoute] int id, [FromBody] CreateFondsGroupDto dto)
        {
            try
            {
                _fondsService.CreateGroup(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("groups/{groupId}")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse UpdateGroup([FromRoute] int groupId, [FromBody] UpdateFondsGroupDto dto)
        {
            try
            {
                _fondsService.UpdateGroup(groupId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("groups/{groupId}")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse DeleteGroup([FromRoute] int groupId)
        {
            try
            {
                _fondsService.DeleteGroup(groupId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("groups/{groupId}/move")]
        [Permission(PermissionConstants.FUNCTION_FONDS_UPDATE)]
        public ApiResponse MoveGroup([FromRoute] int groupId, [FromBody] MoveFondsGroupDto dto)
        {
            try
            {
                _fondsService.MoveGroup(groupId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
