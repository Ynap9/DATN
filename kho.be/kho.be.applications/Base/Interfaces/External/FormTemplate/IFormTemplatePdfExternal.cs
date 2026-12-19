namespace kho.be.applications.Base.Interfaces.External.FormTemplate
{
    public interface IFormTemplatePdfExternal
    {
        // PDF A4 của biểu mẫu; trường số liệu không có trong data in "{{TenTruong}}". Bảng nhận danh sách dòng, mỗi dòng một danh sách ô (chuỗi, số, ngày)

        // preview: ô chữ trống in "{{Khoa}}"; văn bản thật để trống
        byte[] Render(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview);
        // Cùng bố cục, ra DOCX để người dùng sửa tiếp trong Word; ô chữ trống để trống như văn bản thật
        byte[] RenderDocx(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data);
    }
}
