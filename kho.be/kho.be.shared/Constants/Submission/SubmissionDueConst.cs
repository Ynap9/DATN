namespace kho.be.shared.Constants.Submission
{
    // Nguồn nộp đến hạn (TT05 Đ20.2, NĐ 113 Đ17.7): hạn nộp vào lưu trữ lịch sử của từng cơ quan nộp
    public static class SubmissionDueConst
    {
        public const int STATUS_OVERDUE = 1;
        public const int STATUS_DUE_SOON = 2;
        public const int STATUS_REGISTERED = 3;
        public const int STATUS_NOT_DUE = 4;
        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            { STATUS_OVERDUE, "Quá hạn" },
            { STATUS_DUE_SOON, "Đến hạn trong {0} tháng" },
            { STATUS_REGISTERED, "Đã có đăng ký" },
            { STATUS_NOT_DUE, "Chưa đến hạn" },
        };

        // Xuất Excel danh sách
        public const string EXPORT_FILE_NAME_FORMAT = "NguonNopDenHan_{0}.xlsx";
        public const string EXPORT_FILE_DATE_FORMAT = "yyyyMMdd";
        public const string EXPORT_SHEET_NAME = "Nguồn nộp đến hạn";
        public static readonly IReadOnlyList<string> EXPORT_HEADERS = ["Mã cơ quan", "Cơ quan nộp", "Tài liệu đến năm", "Hạn nộp", "Tình trạng", "Đăng ký", "Đã nhắc"];

        // Job nhắc đầu tháng: mỗi cơ quan nhắc một lần trong cửa sổ cảnh báo của hạn hiện tại
        public const string RECURRING_JOB_ID = "submission-due-remind";
        public const string REF_TYPE_AGENCY = "Agency";
        public const string DATE_FORMAT = "dd/MM/yyyy";
        public const string REMIND_TEXT_FORMAT = "tài liệu năm {0} phải nộp vào lưu trữ lịch sử trước {1} ({2})";
        public const string NAME_SEPARATOR = ", ";
        public const int SUMMARY_NAME_LIMIT = 10;
        public const string SUMMARY_MORE_FORMAT = "{0} và {1} cơ quan khác";
        public const string MAIL_SUBJECT = "Nhắc hạn nộp hồ sơ, tài liệu vào lưu trữ lịch sử";
        public const string MAIL_BODY_FORMAT = "<p>Kính gửi {0},</p><p>Theo Luật Lưu trữ, {1}.</p>"
            + "<p>Đề nghị cơ quan lập đăng ký nộp lưu trên hệ thống kho lưu trữ.</p>";
        public const string SUMMARY_MAIL_SUBJECT_FORMAT = "{0} cơ quan sắp / quá hạn nộp vào lưu trữ lịch sử";
        public const string SUMMARY_MAIL_BODY_FORMAT = "<p>Các cơ quan dưới đây đã được nhắc hạn nộp vào lưu trữ lịch sử:</p><ul>{0}</ul>";
        public const string SUMMARY_MAIL_ITEM_FORMAT = "<li>{0}: {1}</li>";
        public const string AUDIT_REMIND_FORMAT = "Nhắc hạn nộp vào lưu trữ lịch sử cho {0} cơ quan";
    }
}
