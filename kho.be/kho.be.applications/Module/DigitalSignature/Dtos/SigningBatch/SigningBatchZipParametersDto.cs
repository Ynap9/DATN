namespace kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    // Tham số tác vụ nền nén file đã ký: ZIP ghi vào ObjectKey, tải về mang tên FileName
    public class SigningBatchZipParametersDto
    {
        public int SigningBatchId { get; set; }
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
