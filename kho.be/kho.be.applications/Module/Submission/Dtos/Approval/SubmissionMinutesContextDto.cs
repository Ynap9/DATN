using kho.be.applications.Module.Submission.Dtos.Receive;
using kho.be.domain.Module.Submission.Entities;
using kho.be.shared.Constants.Submission;
using System.Globalization;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Số liệu chung của một đăng ký dùng khi dựng các văn bản phê duyệt
    public class SubmissionMinutesContextDto
    {
        public SubmissionRegistration Registration { get; set; } = null!;
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        public List<SubmissionDossierResultDto> Passed { get; set; } = [];
        public List<SubmissionDossierResultDto> Failed { get; set; } = [];
        public int CatalogCount { get; set; }
        public string? DecisionNoText { get; set; }
        public Dictionary<int, (DateTime? Start, DateTime? End)> Years { get; set; } = [];
        public Dictionary<int, int> Pages { get; set; } = [];
        public Dictionary<int, long> Sizes { get; set; } = [];
        public Dictionary<int, Dictionary<string, string?>> Defaults { get; set; } = [];

        public string YearRange(int dossierId)
        {
            var (start, end) = Years.GetValueOrDefault(dossierId);
            return start == null && end == null ? String.Empty
                : String.Format(CultureInfo.InvariantCulture, SubmissionApprovalConst.YEAR_RANGE_FORMAT, start?.Year, end?.Year);
        }
    }
}
