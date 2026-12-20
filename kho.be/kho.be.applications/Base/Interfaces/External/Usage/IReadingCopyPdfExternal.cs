namespace kho.be.applications.Base.Interfaces.External.Usage
{
    public interface IReadingCopyPdfExternal
    {
        // Bản đọc của PDF gốc: dòng tên cơ quan lưu trữ ở lề dưới, chính giữa mọi trang; PDF không mở được thì lỗi bản đọc
        byte[] AddArchiveName(byte[] pdf, string archiveName);
        // Giữ các trang fromPage–toPage (đánh số từ 1); khoảng vượt số trang thật thì lỗi bản cấp
        byte[] ExtractPages(byte[] pdf, int fromPage, int toPage);
        // Chữ "BẢN SAO" góc trên bên phải trang đầu theo TT05 Đ40.4
        byte[] AddCopyMark(byte[] pdf);
        // Tệp văn bản xác thực PDF/A của gói DIP (TT05 Đ42.2): tiêu đề rồi từng dòng "nhãn: giá trị"
        byte[] BuildAuthenticationPdf(string title, IReadOnlyList<(string Label, string Value)> rows);
    }
}
