namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    public class AccessionSigningSummaryDto
    {
        public int AccessionId { get; set; }
        public int? AccessionNo { get; set; }
        public int DocumentCount { get; set; }
        public int? OpenSigningBatchId { get; set; }
    }
}
