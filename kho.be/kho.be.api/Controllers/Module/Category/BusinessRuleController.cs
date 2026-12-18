using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Category.Dtos.BusinessRule;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Category
{
    [Route("api/v{version:apiVersion}/category/business-rule")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class BusinessRuleController : BaseController
    {
        private readonly IBusinessRuleService _businessRuleService;

        public BusinessRuleController(ILogger<BusinessRuleController> logger, IBusinessRuleService businessRuleService) : base(logger)
        {
            _businessRuleService = businessRuleService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_RULE_VIEW)]
        public ApiResponse FindByGroup([FromQuery] FindBusinessRuleDto dto)
        {
            try
            {
                return new(_businessRuleService.FindByGroup(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/value")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse UpdateValue([FromRoute] int id, [FromBody] UpdateBusinessRuleValueDto dto)
        {
            try
            {
                _businessRuleService.UpdateValue(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
