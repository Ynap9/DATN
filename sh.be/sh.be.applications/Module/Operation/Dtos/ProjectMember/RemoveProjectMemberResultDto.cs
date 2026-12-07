namespace sh.be.applications.Module.Operation.Dtos.ProjectMember
{
    public class RemoveProjectMemberResultDto
    {
        public int RevokedDocumentCount { get; set; }
        public int KeptDocumentCount { get; set; }
        public List<int> CancelledAssignmentTicketIds { get; set; } = new();
        public List<int> CancelledQaTicketIds { get; set; } = new();
        // Giữ cho FE cũ, luôn 0: Leader quản lý cả cặp nên gỡ Leader không còn ai mất người quản lý
        public int UnmanagedMemberCount { get; set; }
    }
}
