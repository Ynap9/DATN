namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class StartIntegrityCheckRunDto
    {
        public int PlanId { get; set; }
        public int FondsId { get; set; }
        public string Device { get; set; } = String.Empty;
        public Guid RequestId { get; set; }
    }
}
