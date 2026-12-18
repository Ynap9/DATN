namespace kho.be.applications.Module.Category.Dtos.BusinessRule
{
    public class ViewBusinessRuleDto
    {
        public int Id { get; set; }
        public string Group { get; set; } = String.Empty;
        public string GroupName { get; set; } = String.Empty;
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public decimal? Value { get; set; }
        public string? Unit { get; set; }
        public int? DayType { get; set; }
        public string? Basis { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
