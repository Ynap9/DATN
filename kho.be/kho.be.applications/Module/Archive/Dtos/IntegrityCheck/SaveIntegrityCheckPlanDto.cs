namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class SaveIntegrityCheckPlanDto
    {
        // Trống là lập kế hoạch mới cho năm Year
        public int? Id { get; set; }
        public int Year { get; set; }
        public List<int> FondsIds { get; set; } = [];
        public string? Note { get; set; }
    }
}
