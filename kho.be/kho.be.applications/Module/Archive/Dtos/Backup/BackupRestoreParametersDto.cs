using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class BackupRestoreParametersDto
    {
        public int IncidentId { get; set; }
        public int RunId { get; set; }
        public List<int>? DossierIds { get; set; }
    }
}
