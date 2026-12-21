namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    // Tham số tác vụ nền cấp bản / dựng DIP: các bản cấp của một phiếu
    public class UsageCopyTaskParametersDto
    {
        public int RequestId { get; set; }
        public List<int> CopyIds { get; set; } = [];
    }
}
