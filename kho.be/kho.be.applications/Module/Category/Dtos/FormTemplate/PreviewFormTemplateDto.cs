namespace kho.be.applications.Module.Category.Dtos.FormTemplate
{
    public class PreviewFormTemplateDto
    {
        // Giá trị ô chữ đang sửa trên màn (chưa lưu); không gửi thì dùng giá trị đã lưu
        public Dictionary<string, string>? TextValues { get; set; }
        public bool WithSampleData { get; set; }
    }
}
