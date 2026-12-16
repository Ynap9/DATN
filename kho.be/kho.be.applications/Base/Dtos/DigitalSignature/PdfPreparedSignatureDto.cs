namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class PdfPreparedSignatureDto
    {
        public byte[] Bytes { get; set; } = [];
        public int ContentsHexStart { get; set; }
        public int ContentsHexLength { get; set; }
        public byte[] SignedAttributes { get; set; } = [];
        public DateTime SignedAt { get; set; }
        // Dữ liệu kiểm tra dài hạn đã ghi trong phần được ký, null khi không lấy được trước lúc ký
        public DssEvidenceDto? Evidence { get; set; }
    }
}
