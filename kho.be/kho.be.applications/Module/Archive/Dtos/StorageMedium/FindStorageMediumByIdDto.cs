namespace kho.be.applications.Module.Archive.Dtos.StorageMedium
{
    public class FindStorageMediumByIdDto : GetListStorageMediumDto
    {
        public string? SerialNumber { get; set; }
        public string? Location { get; set; }
        public string? Note { get; set; }
        // Có phương tiện khác ghi nó là phương tiện thay thế: không xoá được
        public bool IsReplacement { get; set; }
    }
}
