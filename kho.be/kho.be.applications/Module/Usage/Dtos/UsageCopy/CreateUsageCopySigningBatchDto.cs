namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    public class CreateUsageCopySigningBatchDto
    {
        public List<int> CopyIds { get; set; } = [];
        public int TemplateId { get; set; }
    }
}
