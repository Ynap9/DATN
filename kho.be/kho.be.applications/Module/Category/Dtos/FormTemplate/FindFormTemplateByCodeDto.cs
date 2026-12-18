namespace kho.be.applications.Module.Category.Dtos.FormTemplate
{
    public class FindFormTemplateByCodeDto : GetListFormTemplateDto
    {
        public List<ViewFormTextFieldDto> TextFields { get; set; } = [];
        public List<ViewFormDataFieldDto> DataFields { get; set; } = [];
    }
}
