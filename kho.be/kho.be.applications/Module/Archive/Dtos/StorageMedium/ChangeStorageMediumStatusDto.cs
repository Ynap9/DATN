namespace kho.be.applications.Module.Archive.Dtos.StorageMedium
{
    public class ChangeStorageMediumStatusDto
    {
        public int Status { get; set; }
        public int? ReplacedById { get; set; }
        public DateTime? ConvertedDate { get; set; }
    }
}
