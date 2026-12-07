namespace sh.be.applications.Module.Operation.Dtos.ProjectMember
{
    public class UpdateProjectMemberDto
    {
        // Giữ cho FE cũ, bị bỏ qua: Leader quản lý cả cặp, không gắn người quản lý từng nhân viên
        public string? ManagedByUserId { get; set; }
        public bool ClearManager { get; set; }
        public bool? IsActive { get; set; }
    }
}
