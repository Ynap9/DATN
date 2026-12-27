namespace kho.be.applications.Base.Interfaces.External.Search
{
    public interface IPdfTextExternal
    {
        // Lớp chữ từng trang theo thứ tự trang, trang không có chữ là chuỗi rỗng; PDF không mở được thì danh sách rỗng
        List<string> ReadPages(byte[] pdf);
    }
}
