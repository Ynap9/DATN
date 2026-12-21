using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    public class DisposalScanResultDto
    {
        public int ListYear { get; set; }
        public int ExpiredDossierCount { get; set; }
        public int ExpiredDocumentCount { get; set; }
        public int DuplicateDossierCount { get; set; }
    }
}
