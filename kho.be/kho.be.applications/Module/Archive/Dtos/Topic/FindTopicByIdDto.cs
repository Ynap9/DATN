namespace kho.be.applications.Module.Archive.Dtos.Topic
{
    public class FindTopicByIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public string? Description { get; set; }
        public int DossierCount { get; set; }
        // Số hồ sơ Đang lưu công bố từ mục lục trở lên: chỉ các hồ sơ này hiện cho độc giả khi chuyên đề công khai
        public int PublishedDossierCount { get; set; }
        public bool IsPublic { get; set; }
        public int? NationalityScope { get; set; }
        public int? OrganizationScope { get; set; }
    }
}
