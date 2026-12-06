using sh.be.shared.Constants.Operation;
using System.ComponentModel.DataAnnotations;

namespace sh.be.applications.Module.Operation.Dtos.ProjectMember
{
    public class AddProjectMemberDto
    {
        [Required]
        public int DocumentTypeId { get; set; }
        // Giữ cho FE cũ, bị bỏ qua: dòng mới không gắn người quản lý
        public string? ManagedByUserId { get; set; }
        [MaxLength(ProjectMemberConst.USERS_PER_REQUEST_MAX)]
        public List<AddMemberItemDto> Users { get; set; } = new();
        public List<int> StaffGroupIds { get; set; } = new();
        // Đơn giá áp chung cho mọi người được thêm; bỏ trống = chưa đặt giá, sửa sau qua PUT member/price
        public decimal? CompanyPrice { get; set; }
        public decimal? ActualPrice { get; set; }
    }
}
