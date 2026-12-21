namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    public class DashboardAttentionDto
    {
        // DashboardConst.ATTENTION_*, FE chọn màn đích theo mã này
        public int Type { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public int Count { get; set; }
        // Lượt sao lưu / kiểm toàn vẹn / kiểm chữ ký để mở thẳng; khối đếm nhiều đối tượng thì null
        public int? RefId { get; set; }
    }
}
