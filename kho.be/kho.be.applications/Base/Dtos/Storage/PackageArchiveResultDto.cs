namespace kho.be.applications.Base.Dtos.Storage
{
    public class PackageArchiveResultDto
    {
        public long Size { get; set; }
        public string Sha256 { get; set; } = String.Empty;
        // Giờ của dấu thời gian; null là gói không niêm phong
        public DateTime? SealedDate { get; set; }
    }
}
