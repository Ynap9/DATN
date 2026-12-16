using ClosedXML.Excel;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.shared.Constants.DataReader;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;

namespace kho.be.infrastructure.external.DataReader.Implements
{
    public class ExcelReaderExternal : IExcelReaderExternal
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ILogger<ExcelReaderExternal> _logger;

        public ExcelReaderExternal(IFileStorageExternal fileStorageExternal, ILogger<ExcelReaderExternal> logger)
        {
            _fileStorageExternal = fileStorageExternal;
            _logger = logger;
        }

        // Tên sheet kèm dòng tiêu đề (dòng 1) của mọi sheet, bỏ ô tiêu đề trống
        public async Task<List<SheetHeaderDto>> GetSheetHeadersAsync(string source)
        {
            _logger.LogInformation($"{nameof(GetSheetHeadersAsync)}, source={source}");
            using var workbook = await OpenWorkbookAsync(source);
            return workbook.Worksheets
                .Select(worksheet => new SheetHeaderDto
                {
                    SheetName = worksheet.Name,
                    Headers = ReadRowCells(worksheet.Row(SpreadsheetConst.EXCEL_FIRST_ROW_NUMBER))
                        .Where(cell => !string.IsNullOrWhiteSpace(cell))
                        .Select(cell => cell!.Trim())
                        .ToList(),
                })
                .ToList();
        }

        // Dòng 1 là tiêu đề, các dòng sau là dữ liệu đánh số theo dòng thật trong Excel
        public async Task<SheetTable> ReadTableAsync(string source, string sheetName)
        {
            _logger.LogInformation($"{nameof(ReadTableAsync)}, source={source}, sheetName={sheetName}");
            using var workbook = await OpenWorkbookAsync(source);
            var worksheet = workbook.Worksheets.FirstOrDefault(w => w.Name == sheetName)
                ?? throw new UserFriendlyException(ErrorCodes.CoreErrorSheetNotFound);

            // Giữ cả dòng trống ở giữa để số dòng đánh theo vị trí vẫn khớp số dòng thật trong Excel
            var lastRowNumber = worksheet.LastRowUsed()?.RowNumber() ?? 0;
            var rows = Enumerable.Range(0, lastRowNumber).Select(_ => new List<string?>()).ToList();
            foreach (var row in worksheet.RowsUsed())
            {
                rows[row.RowNumber() - SpreadsheetConst.EXCEL_FIRST_ROW_NUMBER] = ReadRowCells(row);
            }

            var headers = rows.Count > 0 ? NormalizeCells(rows[0]) : new List<string>();
            var dataRows = rows
                .Skip(1)
                .Select((cells, index) => new SheetRow(index + SpreadsheetConst.FIRST_DATA_ROW_NUMBER, NormalizeCells(cells)))
                .ToList();
            return new SheetTable(headers, dataRows);
        }

        private async Task<XLWorkbook> OpenWorkbookAsync(string fileKey)
        {
            byte[] content;
            try
            {
                content = await _fileStorageExternal.DownloadAsync(fileKey);
            }
            catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.CoreErrorDownloadFileFailed)
            {
                // Kho file không tách "không có object" khỏi lỗi khác; file quá hạn đã bị job dọn xoá nên báo hết hạn
                throw new UserFriendlyException(ErrorCodes.CoreErrorExcelFileInvalid, SpreadsheetConst.FILE_EXPIRED_MESSAGE);
            }

            try
            {
                using var stream = new MemoryStream(content);
                return new XLWorkbook(stream);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(OpenWorkbookAsync)}, fileKey={fileKey}");
                throw new UserFriendlyException(ErrorCodes.CoreErrorExcelFileInvalid, SpreadsheetConst.FILE_NOT_EXCEL_MESSAGE);
            }
        }

        // Lấy chuỗi đúng như người dùng thấy trong Excel (ngày, số, kết quả công thức theo định dạng ô); bỏ ô trống cuối dòng
        private static List<string?> ReadRowCells(IXLRow row)
        {
            var lastCell = row.LastCellUsed();
            if (lastCell == null)
            {
                return new List<string?>();
            }

            var cells = new List<string?>(new string?[lastCell.Address.ColumnNumber]);
            foreach (var cell in row.CellsUsed())
            {
                cells[cell.Address.ColumnNumber - 1] = cell.GetFormattedString();
            }
            return cells;
        }

        private static List<string> NormalizeCells(IEnumerable<string?> cells)
        {
            return cells.Select(cell => cell?.Trim() ?? String.Empty).ToList();
        }
    }
}
