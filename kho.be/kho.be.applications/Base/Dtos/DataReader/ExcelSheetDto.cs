namespace kho.be.applications.Base.Dtos.DataReader
{
    // Một sheet gồm nhiều bảng xếp dọc; ô giữ kiểu số / ngày để Excel cộng được
    public class ExcelSheetDto
    {
        public string SheetName { get; set; } = String.Empty;
        public string? Title { get; set; }
        public IReadOnlyList<ExcelSectionDto> Sections { get; set; } = [];
    }

    public class ExcelSectionDto
    {
        public string? Title { get; set; }
        public IReadOnlyList<string> Headers { get; set; } = [];
        public IReadOnlyList<IReadOnlyList<object>> Rows { get; set; } = [];
    }
}
