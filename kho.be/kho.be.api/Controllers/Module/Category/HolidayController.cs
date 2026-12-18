using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Category.Dtos.Holiday;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Category
{
    [Route("api/v{version:apiVersion}/category/holiday")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class HolidayController : BaseController
    {
        private readonly IHolidayService _holidayService;
        private readonly IWorkingDayService _workingDayService;

        public HolidayController(ILogger<HolidayController> logger, IHolidayService holidayService, IWorkingDayService workingDayService) : base(logger)
        {
            _holidayService = holidayService;
            _workingDayService = workingDayService;
        }

        [HttpGet("year/{year}")]
        [Permission(PermissionConstants.FUNCTION_RULE_VIEW)]
        public ApiResponse FindYear([FromRoute] int year)
        {
            try
            {
                return new(_holidayService.FindYear(year));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("year/{year}/generate")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse Generate([FromRoute] int year)
        {
            try
            {
                _holidayService.Generate(year);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("year/{year}/confirm")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse Confirm([FromRoute] int year)
        {
            try
            {
                _holidayService.Confirm(year);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse CreateHoliday([FromBody] CreateHolidayDto dto)
        {
            try
            {
                _holidayService.CreateHoliday(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse UpdateHoliday([FromRoute] int id, [FromBody] UpdateHolidayDto dto)
        {
            try
            {
                _holidayService.UpdateHoliday(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse DeleteHoliday([FromRoute] int id)
        {
            try
            {
                _holidayService.DeleteHoliday(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("rules")]
        [Permission(PermissionConstants.FUNCTION_RULE_VIEW)]
        public ApiResponse FindRules()
        {
            try
            {
                return new(_holidayService.FindRules());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("rules")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse CreateRule([FromBody] CreateHolidayRuleDto dto)
        {
            try
            {
                _holidayService.CreateRule(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("rules/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse UpdateRule([FromRoute] int id, [FromBody] UpdateHolidayRuleDto dto)
        {
            try
            {
                _holidayService.UpdateRule(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("settings")]
        [Permission(PermissionConstants.FUNCTION_RULE_VIEW)]
        public ApiResponse FindSettings()
        {
            try
            {
                return new(_holidayService.FindSettings());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("settings")]
        [Permission(PermissionConstants.FUNCTION_RULE_UPDATE)]
        public ApiResponse UpdateSettings([FromBody] UpdateHolidaySettingDto dto)
        {
            try
            {
                _holidayService.UpdateSettings(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("working-day/add")]
        [DevelopmentOnly]
        public ApiResponse DevAddWorkingDays([FromQuery] DateTime date, [FromQuery] int n)
        {
            try
            {
                return new(_workingDayService.AddWorkingDays(date, n));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
