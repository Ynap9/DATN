namespace kho.be.applications.Module.Category.Dtos.FormTemplate
{
    public class ViewFormDataFieldDto
    {
        public string Name { get; set; } = String.Empty;
        // Khác null là bảng: tên các cột theo thứ tự
        public List<string>? Columns { get; set; }
    }
}
