namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    public class ReissueUsageCopyDto
    {
        public int RequestId { get; set; }
        public List<int> CopyIds { get; set; } = [];
    }
}
