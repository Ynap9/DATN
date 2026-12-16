namespace kho.be.applications.Module.DigitalSignature.Dtos.Tool
{
    public class DiagnosticDto
    {
        public List<DiagnosticItemDto> Items { get; set; } = new();
    }

    public class DiagnosticItemDto
    {
        public string Key { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public string Message { get; set; } = String.Empty;
    }
}
