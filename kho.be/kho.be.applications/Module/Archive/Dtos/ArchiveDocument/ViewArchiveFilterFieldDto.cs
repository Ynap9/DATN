using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDocument
{
    public class ViewArchiveFilterFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public string? CodeGroup { get; set; }
        // Mã của nhóm mã để chọn giá trị; trường không phải danh mục thì rỗng
        public List<ArchiveFilterCodeDto> Codes { get; set; } = [];
    }

    public class ArchiveFilterCodeDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

}
