namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class GetListIntegrityCheckPlanDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int FondsCount { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
}
