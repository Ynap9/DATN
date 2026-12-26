namespace kho.be.applications.Base.Dtos.Storage
{
    public class PackageArchiveCheckDto
    {
        public string Sha256 { get; set; } = String.Empty;
        // Tệp trong gói khác lúc niêm phong, tệp thiếu, niêm phong hỏng; rỗng là niêm phong còn nguyên
        public List<string> SealErrors { get; set; } = new();
    }
}
