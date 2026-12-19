namespace kho.be.applications.Base.Interfaces.External.Usage
{
    public interface IReadingCopyPdfExternal
    {
        // Bản đọc của PDF gốc: dòng tên cơ quan lưu trữ ở lề dưới, chính giữa mọi trang; PDF không mở được thì lỗi bản đọc
        byte[] AddArchiveName(byte[] pdf, string archiveName);
    }
}
