using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Base.Interfaces.External.DataReader
{
    // Đọc file Excel .xlsx đã đẩy lên kho file, source là object key
    public interface IExcelReaderExternal
    {
        Task<List<SheetHeaderDto>> GetSheetHeadersAsync(string source);
        Task<SheetTable> ReadTableAsync(string source, string sheetName);
    }
}
