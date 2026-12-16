namespace kho.be.applications.Base.Dtos.DataReader
{
    public record SheetTable(IReadOnlyList<string> Headers, IReadOnlyList<SheetRow> Rows);

    // SheetRowNumber là số dòng thật trong file để báo lỗi đúng dòng người dùng thấy
    public record SheetRow(int SheetRowNumber, IReadOnlyList<string> Cells)
    {
        public string GetCell(int columnIndex)
        {
            return columnIndex >= 0 && columnIndex < Cells.Count ? Cells[columnIndex] : String.Empty;
        }
    }
}
