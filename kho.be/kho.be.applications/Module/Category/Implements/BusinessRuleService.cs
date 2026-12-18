using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Category.Dtos.BusinessRule;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Category.Implements
{
    public class BusinessRuleService : BaseService, IBusinessRuleService
    {
        public BusinessRuleService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BusinessRuleService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Quy tắc hạn và giới hạn (không gồm cài đặt sinh lịch nghỉ), lọc nhóm, tìm theo tên / căn cứ
        public List<ViewBusinessRuleDto> FindByGroup(FindBusinessRuleDto dto)
        {
            _logger.LogInformation($"{nameof(FindByGroup)} dto={JsonSerializer.Serialize(dto)}");
            var rules = _khoDbContext.BusinessRules
                .Where(r => !r.IsSystemSetting
                    && (string.IsNullOrEmpty(dto.Group) || r.Group == dto.Group)
                    && (string.IsNullOrEmpty(dto.Keyword) || r.Name.Contains(dto.Keyword) || (r.Basis != null && r.Basis.Contains(dto.Keyword))))
                .OrderBy(r => r.SortOrder)
                .ToList();
            return rules.Select(r => new ViewBusinessRuleDto
            {
                Id = r.Id,
                Group = r.Group,
                GroupName = BusinessRuleConst.GROUP_NAMES.GetValueOrDefault(r.Group, r.Group),
                Code = r.Code,
                Name = r.Name,
                Value = r.Value,
                Unit = r.Unit,
                DayType = r.DayType,
                Basis = r.Basis,
                ModifiedDate = r.ModifiedDate,
            }).ToList();
        }

        // Sửa giá trị một quy tắc: ngưỡng tỉ lệ trong (0, 1], quy tắc còn lại là số nguyên dương; ghi nhật ký cũ → mới
        public void UpdateValue(int id, UpdateBusinessRuleValueDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateValue)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var rule = _khoDbContext.BusinessRules.FirstOrDefault(r => r.Id == id && !r.IsSystemSetting)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleNotFound);
            var value = dto.Value ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            var isRatio = BusinessRuleConst.RATIO_CODES.Contains(rule.Code);
            var isValid = isRatio
                ? value > 0 && value <= BusinessRuleConst.RATIO_MAX_VALUE
                : value > 0 && value <= BusinessRuleConst.INTEGER_MAX_VALUE && value == Math.Truncate(value);
            if (!isValid)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            var oldValue = rule.Value;
            rule.Value = value;
            rule.ModifiedBy = getCurrentUserId();
            rule.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_BUSINESS_RULE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(BusinessRuleConst.AUDIT_UPDATE_FORMAT, rule.Name, oldValue, rule.Value), new { rule.Code, Value = oldValue }, new { rule.Code, rule.Value });
            _khoDbContext.SaveChanges();
        }

        // Giá trị số của quy tắc theo mã, cho các luồng tính hạn / giới hạn dùng chung
        public decimal? GetValue(string code)
        {
            var rule = _khoDbContext.BusinessRules.FirstOrDefault(r => r.Code == code)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleNotFound);
            return rule.Value;
        }
    }
}
