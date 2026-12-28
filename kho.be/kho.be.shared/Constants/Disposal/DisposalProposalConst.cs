namespace kho.be.shared.Constants.Disposal
{
    // Đề nghị huỷ tài liệu lưu trữ số: lập → cơ quan quản lý nhà nước thẩm định → quyết định → thực hiện huỷ (TT05 Đ50)
    public static class DisposalProposalConst
    {
        public const int STATUS_DRAFT = 1;
        public const int STATUS_PENDING_APPRAISAL = 2;
        public const int STATUS_APPRAISED = 3;
        public const int STATUS_DECIDED = 4;
        public const int STATUS_EXECUTING = 5;
        public const int STATUS_COMPLETED = 6;
        public const int STATUS_RETURNED = 7;
        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_DRAFT] = "Nháp",
            [STATUS_PENDING_APPRAISAL] = "Chờ thẩm định",
            [STATUS_APPRAISED] = "Đã thẩm định",
            [STATUS_DECIDED] = "Đã quyết định",
            [STATUS_EXECUTING] = "Đang huỷ",
            [STATUS_COMPLETED] = "Đã huỷ xong",
            [STATUS_RETURNED] = "Trả lại",
        };

        public const int APPRAISAL_AGREED = 1;
        public const int APPRAISAL_DISAGREED = 2;
        public static readonly IReadOnlyDictionary<int, string> APPRAISAL_NAMES = new Dictionary<int, string>
        {
            [APPRAISAL_AGREED] = "Đồng ý huỷ",
            [APPRAISAL_DISAGREED] = "Không đồng ý",
        };

        public const int EXECUTE_DESTROYED = 1;
        public const int EXECUTE_ERROR = 2;
        public static readonly IReadOnlyDictionary<int, string> EXECUTE_NAMES = new Dictionary<int, string>
        {
            [EXECUTE_DESTROYED] = "Đã huỷ",
            [EXECUTE_ERROR] = "Lỗi",
        };

        public const int CODE_MAX_LENGTH = 20;
        public const int TEXT_MAX_LENGTH = 2000;
        public const int DECISION_NO_MAX_LENGTH = 100;
        public const int DECISION_SIGNER_MAX_LENGTH = 200;
        public const int OBJECT_KEY_MAX_LENGTH = 500;

        public static readonly IReadOnlyList<int> EDITABLE_STATUSES = [STATUS_DRAFT, STATUS_RETURNED];
        // Đã có kết quả thẩm định
        public static readonly IReadOnlyList<int> APPRAISED_STATUSES = [STATUS_APPRAISED, STATUS_DECIDED, STATUS_EXECUTING, STATUS_COMPLETED];

        // Đang huỷ: còn dòng lỗi, chạy lại chỉ các dòng chưa huỷ
        public static readonly IReadOnlyList<int> EXECUTABLE_STATUSES = [STATUS_DECIDED, STATUS_EXECUTING];

        public const string CODE_PREFIX_FORMAT = "HUY-{0}-";
        public const string CODE_FORMAT = "HUY-{0}-{1:000}";
        // Khoá ứng dụng theo transaction: chọn dòng tuần tự để một dòng không vào hai đề nghị chưa xong và không trùng số mã
        public const string ITEM_LOCK_SQL = "EXEC sp_getapplock @Resource = N'huy.DisposalProposal.Item', @LockMode = 'Exclusive', @LockOwner = 'Transaction'";

        public const string REF_TYPE = "DisposalProposal";
        public const string DECISION_OBJECT_KEY_FORMAT = "disposal/proposal/{0}/decision/{1}.pdf";
        public const string DECISION_FILE_NAME_FORMAT = "QuyetDinhHuy_{0}.pdf";
        public const string APPRAISAL_FILE_NAME_FORMAT = "KetQuaThamDinh_{0}.docx";
        public const string EXPORT_DATE_FORMAT = "dd/MM/yyyy";

        public const string TEXT_TOO_LONG_FORMAT = "{0} tối đa {1} ký tự";
        public const string LABEL_NOTE = "Ghi chú";
        public const string LABEL_OPINION = "Ý kiến";
        public const string LABEL_REASON = "Lý do";
        public const string LABEL_DECISION_NO = "Số quyết định";
        public const string LABEL_DECISION_SIGNER = "Người ký";
        public const int MESSAGE_CODE_LIMIT = 10;
        public const string CODE_LIST_FORMAT = "{0}: {1}";
        public const string CODE_IN_PROPOSAL_FORMAT = "{0} ({1})";
        public const string CODE_MORE_FORMAT = "{0} và {1} dòng khác";
        public const string LIST_SEPARATOR = ", ";

        // Lịch sử của đề nghị đọc nhật ký theo mã đứng đầu câu, nên mọi câu nhật ký phải mở đầu bằng "<mã>: "
        public const string AUDIT_PREFIX_FORMAT = "{0}: ";
        public const string AUDIT_CREATE_FORMAT = "{0}: Lập đề nghị huỷ, {1} dòng";
        public const string AUDIT_UPDATE_FORMAT = "{0}: Sửa đề nghị huỷ, {1} dòng";
        public const string AUDIT_SUBMIT_FORMAT = "{0}: Gửi thẩm định, {1} dòng";
        public const string AUDIT_RETURN_FORMAT = "{0}: Trả lại đề nghị huỷ, {1}";
        public const string AUDIT_APPRAISE_FORMAT = "{0}: Thẩm định, đồng ý huỷ {1} dòng, không đồng ý {2} dòng";
        public const string AUDIT_DECIDE_FORMAT = "{0}: Nhập quyết định huỷ số {1} ngày {2:dd/MM/yyyy}";
        public const string AUDIT_EXECUTE_FORMAT = "{0}: Thực hiện huỷ";
        public const string AUDIT_EXECUTED_FORMAT = "{0}: Đã huỷ {1} dòng, lỗi {2} dòng";

        public const string NOTIFY_SUBMITTED_FORMAT = "Đề nghị {0}: {1} dòng của danh mục hết giá trị năm {2}, {3} gửi";

        public const string PROGRESS_EXECUTE_FORMAT = "Đã xử lý {0}/{1} dòng, lỗi {2}";
        public const string EXECUTE_ERROR_MESSAGE = "Lỗi khi xoá tệp, chạy lại để huỷ tiếp";
        // Dài nhất 100 ký tự số quyết định + mã đề nghị, vừa cột HandleNote
        public const string DESTROY_DETAIL_FORMAT = "Huỷ theo quyết định số {0} ngày {1:dd/MM/yyyy}, đề nghị {2}";
        public const string DESTROY_WITH_DOSSIER_FORMAT = "Huỷ cùng hồ sơ {0}";
        public const string EVENT_DESTROY_FORMAT = "{0} · xoá {1} tệp (kể cả bản ký lại, bản sao đã cấp) và các gói AIP ở kho file và các lượt sao lưu cũ; giữ {2} tệp ở lượt sao lưu mới nhất";

        // Ghi chú kết quả thực hiện: phần dữ liệu huỷ chưa xoá được
        public const string NOTE_SEPARATOR = "; ";
        public const string NOTE_DATABASE_BACKUP = "lượt sao lưu mới nhất còn giữ tệp của tài liệu đã huỷ để phục hồi khi cần, bản sao lưu cơ sở dữ liệu (.bak) còn đặc tả và chữ tách từ tài liệu; cả hai hết theo chu kỳ giữ, riêng bản đầy đủ định kỳ 3 năm không tự xoá";
        public const string NOTE_PACKAGE_KEPT_FORMAT = "Gói nộp {0} còn giữ vì có hồ sơ chưa huỷ, trong gói còn bản sao của: {1}";
        public const string NOTE_AIP_FORMAT = "Chưa dựng lại được gói AIP của hồ sơ: {0}";
    }
}
