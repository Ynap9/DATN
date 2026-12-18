using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Category.Dtos.Agency;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Category
{
    [Route("api/v{version:apiVersion}/category/agency")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AgencyController : BaseController
    {
        private readonly IAgencyService _agencyService;

        public AgencyController(ILogger<AgencyController> logger, IAgencyService agencyService) : base(logger)
        {
            _agencyService = agencyService;
        }

        [HttpGet("")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingAgencyDto dto)
        {
            try
            {
                return new(_agencyService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Ô chọn cơ quan ở màn phông và màn nạp gói nên người có quyền ở hai màn đó cũng gọi được
        [HttpGet("select")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_VIEW, PermissionConstants.FUNCTION_FONDS_VIEW, PermissionConstants.FUNCTION_ARCHIVE_IMPORT)]
        public ApiResponse FindForSelect([FromQuery] bool includeInactive = false)
        {
            try
            {
                return new(_agencyService.FindForSelect(includeInactive));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_agencyService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_UPDATE)]
        public ApiResponse Create([FromBody] CreateAgencyDto dto)
        {
            try
            {
                _agencyService.Create(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_UPDATE)]
        public ApiResponse Update([FromBody] UpdateAgencyDto dto)
        {
            try
            {
                _agencyService.Update(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/status")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_UPDATE)]
        public ApiResponse ChangeStatus([FromRoute] int id, [FromBody] ChangeAgencyStatusDto dto)
        {
            try
            {
                _agencyService.ChangeStatus(id, dto.Status);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/accounts")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_VIEW)]
        public ApiResponse FindAccounts([FromRoute] int id)
        {
            try
            {
                return new(_agencyService.FindAccounts(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/fonds")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_VIEW)]
        public ApiResponse FindFonds([FromRoute] int id)
        {
            try
            {
                return new(_agencyService.FindFonds(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/accounts")]
        [Permission(PermissionConstants.FUNCTION_AGENCY_UPDATE)]
        public async Task<ApiResponse> CreateAccount([FromRoute] int id, [FromBody] CreateAgencyAccountDto dto)
        {
            try
            {
                await _agencyService.CreateAccount(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
