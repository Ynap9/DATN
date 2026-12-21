namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    public class UsageCopyFileDto
    {
        public byte[] Content { get; set; } = [];
        public string FileName { get; set; } = String.Empty;
        public string ContentType { get; set; } = String.Empty;
    }
}
