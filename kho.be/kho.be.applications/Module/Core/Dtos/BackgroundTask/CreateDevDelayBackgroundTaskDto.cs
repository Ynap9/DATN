namespace kho.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class CreateDevDelayBackgroundTaskDto : DevDelayParametersDto
    {
        public Guid RequestId { get; set; }
        public string? RefType { get; set; }
        public string? RefId { get; set; }
        public string? ExclusiveKey { get; set; }
    }
}
