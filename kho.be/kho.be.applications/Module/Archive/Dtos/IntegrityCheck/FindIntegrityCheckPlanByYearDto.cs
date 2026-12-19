namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class FindIntegrityCheckPlanByYearDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public List<int> FondsIds { get; set; } = [];
        public string? Note { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
}
