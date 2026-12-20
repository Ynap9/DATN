using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Đăng ký nộp hồ sơ, tài liệu vào lưu trữ lịch sử (TT05 Đ20.3): cơ quan nộp lập, kho xét (Đ21). Mã yêu cầu, STT trong năm,
    // số lần nộp, hạn trả lời cấp ở lần gửi đầu; các con số tổng (số hồ sơ, số trang) tính từ mục lục, không lưu
    [Table(nameof(SubmissionRegistration), Schema = DbSchemas.ThuNop)]
    [Index(nameof(AgencyId), Name = $"IX_{nameof(SubmissionRegistration)}_{nameof(AgencyId)}")]
    [Index(nameof(Status), Name = $"IX_{nameof(SubmissionRegistration)}_{nameof(Status)}")]
    public class SubmissionRegistration : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(SubmissionRegistration)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(SubmissionConst.CODE_MAX_LENGTH)]
        public string? Code { get; set; }
        public int? YearSequence { get; set; }
        public int? Year { get; set; }
        [MaxLength(SubmissionConst.SUBMISSION_SYMBOL_MAX_LENGTH)]
        public string? SubmissionSymbol { get; set; }
        public int AgencyId { get; set; }
        public int? SubmissionNo { get; set; }
        public int? FondsId { get; set; }
        [MaxLength(SubmissionConst.PROPOSED_FONDS_NAME_MAX_LENGTH)]
        public string? ProposedFondsName { get; set; }
        public int? PaperStatus { get; set; }
        [MaxLength(SubmissionConst.PAPER_NOTE_MAX_LENGTH)]
        public string? PaperNote { get; set; }
        [MaxLength(SubmissionConst.CONTENT_SUMMARY_MAX_LENGTH)]
        public string ContentSummary { get; set; } = String.Empty;
        // i) Tổng dung lượng cơ quan khai, đơn vị MB
        [Precision(SubmissionConst.TOTAL_SIZE_PRECISION, SubmissionConst.TOTAL_SIZE_SCALE)]
        public decimal? TotalSize { get; set; }
        public int CatalogType { get; set; }
        [Column(TypeName = "date")]
        public DateTime? ExpectedSubmitDate { get; set; }
        public int? SubmitMethod { get; set; }
        [MaxLength(SubmissionConst.CONTACT_NAME_MAX_LENGTH)]
        public string? ContactName { get; set; }
        [MaxLength(SubmissionConst.CONTACT_TITLE_MAX_LENGTH)]
        public string? ContactTitle { get; set; }
        [MaxLength(SubmissionConst.CONTACT_PHONE_MAX_LENGTH)]
        public string? ContactPhone { get; set; }
        [MaxLength(SubmissionConst.CONTACT_EMAIL_MAX_LENGTH)]
        public string? ContactEmail { get; set; }
        [MaxLength(SubmissionConst.LONG_TEXT_MAX_LENGTH)]
        public string? SpecialNote { get; set; }
        public int? ClassificationType { get; set; }
        public int CurrentArchiveYear { get; set; }
        [MaxLength(SubmissionConst.DIGITIZATION_PROJECT_MAX_LENGTH)]
        public string? DigitizationProject { get; set; }
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string? RequestLetterObjectKey { get; set; }
        [MaxLength(SubmissionConst.FILE_NAME_MAX_LENGTH)]
        public string? RequestLetterFileName { get; set; }
        public int Status { get; set; }
        public DateTime? FirstSubmittedDate { get; set; }
        [Column(TypeName = "date")]
        public DateTime? ResponseDeadline { get; set; }
        public bool LateRegistration { get; set; }
        [MaxLength(SubmissionConst.LONG_TEXT_MAX_LENGTH)]
        public string? ReviewNote { get; set; }
        // Nội dung thống nhất khi Đồng ý (TT05 Đ21.2); cấu trúc dữ liệu theo loại mục lục nên không lưu
        [MaxLength(SubmissionConst.AGREED_TEXT_MAX_LENGTH)]
        public string? AgreedRequirement { get; set; }
        [MaxLength(SubmissionConst.AGREED_TEXT_MAX_LENGTH)]
        public string? AgreedMethod { get; set; }
        [Column(TypeName = "date")]
        public DateTime? AgreedFromDate { get; set; }
        [Column(TypeName = "date")]
        public DateTime? AgreedToDate { get; set; }
        public int? RejectReason { get; set; }
        [MaxLength(SubmissionConst.LONG_TEXT_MAX_LENGTH)]
        public string? RejectNote { get; set; }
        [MaxLength(450)]
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedDate { get; set; }
        // Phần viên chức nhập của Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ), JSON nvarchar(max) để lập lại / sửa được
        public string? HandoverJson { get; set; }
        // Tiếp nhận (TT05 Đ23): lúc bấm và người bấm; hạn phê duyệt = ngày tiếp nhận + quy tắc SUBMISSION_PROCESS_APPROVE (Đ25.6)
        public DateTime? ReceivedDate { get; set; }
        [MaxLength(450)]
        public string? ReceivedBy { get; set; }
        [Column(TypeName = "date")]
        public DateTime? ApprovalDeadline { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        // Phần viên chức nhập của Báo cáo xử lý nghiệp vụ (TT05 Đ24.4), JSON nvarchar(max)
        public string? ReportJson { get; set; }
        // Phê duyệt (TT05 Đ25.1): số, ngày quyết định và người duyệt; ZIP hồ sơ không đạt để cơ quan nộp tải về (Đ25.4b)
        [MaxLength(SubmissionApprovalConst.DECISION_NO_MAX_LENGTH)]
        public string? DecisionNo { get; set; }
        [Column(TypeName = "date")]
        public DateTime? DecisionDate { get; set; }
        [MaxLength(450)]
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string? ReturnObjectKey { get; set; }
        // Lần gửi báo cáo kết quả thu nộp cho cơ quan quản lý nhà nước (TT05 Đ25.5c)
        public DateTime? ReportedDate { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        [MaxLength(450)]
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
