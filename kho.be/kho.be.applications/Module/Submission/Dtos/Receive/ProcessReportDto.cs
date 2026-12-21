using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Phần viên chức nhập của Báo cáo xử lý nghiệp vụ; lưu nguyên vào ReportJson
    public class SaveProcessReportDto
    {
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
        public string? AgencyProposal { get; set; }
        public string? ApproverProposal { get; set; }
    }

    public class ProcessReportFailedDto
    {
        public int OrderNo { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string Reason { get; set; } = String.Empty;
    }

    // Báo cáo xử lý nghiệp vụ: phần tự tính và phần đã lưu
    public class ProcessReportDto
    {
        public string? RegistrationCode { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public int ProposedCount { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public List<ProcessReportFailedDto> FailedItems { get; set; } = new();
        public SaveProcessReportDto? Saved { get; set; }
    }
}
