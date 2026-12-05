namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class CostUnassignedDto
    {
        public int DocumentTypeId { get; set; }
        public string DocumentTypeName { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public int FieldCount { get; set; }
    }
}
