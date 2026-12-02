namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class CreateDevDelayBackgroundTaskDto : DevDelayParametersDto
    {
        public Guid RequestId { get; set; }
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? ExclusiveKey { get; set; }
    }
}
