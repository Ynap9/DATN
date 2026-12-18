using kho.be.applications.Module.Category.Dtos.BusinessRule;

namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IBusinessRuleService
    {
        List<ViewBusinessRuleDto> FindByGroup(FindBusinessRuleDto dto);
        void UpdateValue(int id, UpdateBusinessRuleValueDto dto);
        decimal? GetValue(string code);
    }
}
