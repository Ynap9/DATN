namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class CostHeldDto
    {
        public string UserId { get; set; } = String.Empty;
        public string Role { get; set; } = String.Empty;
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public int HeldDocuments { get; set; }
        public int NotDoneDocuments { get; set; }
    }
}
