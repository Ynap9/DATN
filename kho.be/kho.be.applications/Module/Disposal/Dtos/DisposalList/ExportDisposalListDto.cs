using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // Số, ký hiệu và địa danh in ở đầu danh mục; ngày lập là ngày kết xuất
    public class ExportDisposalListDto
    {
        public int Year { get; set; }
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
    }
}
