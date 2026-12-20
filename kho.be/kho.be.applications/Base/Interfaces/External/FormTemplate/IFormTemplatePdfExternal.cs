namespace kho.be.applications.Base.Interfaces.External.FormTemplate
{
    public interface IFormTemplatePdfExternal
    {
        // PDF A4 của biểu mẫu; trường số liệu không có trong data in "{{TenTruong}}". Bảng nhận danh sách dòng, mỗi dòng một danh sách ô (chuỗi, số, ngày)

        // preview: ô chữ trống in "{{Khoa}}"; văn bản thật để trống
        byte[] Render(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview);
        // Cùng bố cục, ra DOCX để người dùng sửa tiếp trong Word; ô chữ trống để trống như văn bản thật
        byte[] RenderDocx(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data);
        // Trang phụ lục kèm văn bản (không phải biểu mẫu): tiêu đề, dòng phụ và một bảng
        byte[] RenderList(string title, string subtitle, IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]> rows);
        // Ghép các PDF theo thứ tự thành một tệp
        byte[] Merge(IReadOnlyList<byte[]> pdfs);
    }
}
