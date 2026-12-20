namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    // Một văn bản cần ký: đối tượng nhận bản đã ký và tệp nguồn trên kho file
    public class SystemSigningSourceDto
    {
        public string RefType { get; set; } = String.Empty;
        public int RefId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public string SourceObjectKey { get; set; } = String.Empty;
    }
}
