namespace kho.be.shared.Constants.Archive
{
    public static class AccessionConst
    {
        public const int STATUS_PROCESSING = 1;
        // Ít nhất một ZIP vào kho
        public const int STATUS_SUCCEEDED = 2;
        // Mọi ZIP lỗi hoặc tác vụ dừng giữa chừng
        public const int STATUS_FAILED = 3;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_PROCESSING] = "Đang xử lý",
            [STATUS_SUCCEEDED] = "Thành công",
            [STATUS_FAILED] = "Lỗi",
        };

        public const int PACKAGE_PENDING = 0;
        public const int PACKAGE_PASSED = 1;
        public const int PACKAGE_FAILED = 2;
        public const int PACKAGE_SKIPPED_DUPLICATE = 3;
        public const int PACKAGE_PENDING_DUPLICATE = 4;
        // Gói thu nộp đang được tác vụ nền kiểm
        public const int PACKAGE_CHECKING = 5;

        public static readonly IReadOnlyDictionary<int, string> PACKAGE_STATUS_NAMES = new Dictionary<int, string>
        {
            [PACKAGE_PENDING] = "Chờ đọc",
            [PACKAGE_PASSED] = "Đạt",
            [PACKAGE_FAILED] = "Lỗi",
            [PACKAGE_SKIPPED_DUPLICATE] = "Bỏ do trùng trong lần nộp",
            [PACKAGE_PENDING_DUPLICATE] = "Chờ xử lý trùng",
            [PACKAGE_CHECKING] = "Đang kiểm",
        };

        public const int MAX_ERRORS_PER_PACKAGE = 200;
        public const string MORE_ERRORS_FORMAT = "và {0} lỗi nữa";
        public const string INTERRUPTED_MESSAGE = "Tác vụ dừng giữa chừng";
        public const string ALL_FAILED_MESSAGE = "Mọi gói đều lỗi, không có hồ sơ nào vào kho";
        public const string PROGRESS_FORMAT = "Đã đọc {0}/{1} gói";

        // Lỗi đọc gói: dòng trong kết quả, không dùng mã lỗi
        public const string ZIP_INVALID = "Không mở được tệp ZIP";
        public const string METS_MISSING = "Thiếu METS.xml ở gốc gói";
        public const string PACKAGE_TYPE_NOT_ALLOWED = "Nạp gói chỉ nhận gói hồ sơ (SIP_hoso)";
        public const string OAIS_PACKAGE_TYPE_NOT_ALLOWED_FORMAT = "Đây là gói {0}, kho chỉ nhận gói nộp (SIP)";
        public const string SECRET_MODE_BLOCKED = "Tài liệu Mật phải giải mật trước khi nộp";
        public const string PICTURE_MEDIA_UNSUPPORTED = "Chưa hỗ trợ ảnh, ghi âm, ghi hình";
        public const string METS_INVALID_FORMAT = "Không đọc được {0}: {1}";
        public const string REPRESENTATION_METS_MISSING = "Thiếu METS.xml của gói đại diện trong thư mục representations";
        public const string EAD_MISSING = "Thiếu metadata/descriptive/EAD.xml";
        public const string EAD_DOC_MISSING = "Gói không có tệp EAD_DOC nào";
        public const string FILE_MISSING_FORMAT = "Tệp {0} ghi trong METS không có trong gói";
        public const string CHECKSUM_MISMATCH_FORMAT = "Tệp {0} lệch SHA-256 so với METS";
        public const string CHECKSUM_MISSING_FORMAT = "Tệp {0} không có mã băm SHA-256 trong METS";
        public const string PDF_MISSING_FORMAT = "Thiếu tệp data/{0}.pdf của văn bản {0}";
        public const string PDF_NOT_IN_METS_FORMAT = "Tệp data/{0}.pdf không khai trong METS của gói đại diện";
        public const string TOTAL_DOC_MISMATCH_FORMAT = "Số văn bản ({0}) khác totalDoc ({1})";
        public const string FONDS_CODE_MISSING = "METS không ghi mã phông (note IDENTIFICATIONCODE)";
        public const string FONDS_CODE_MISMATCH_FORMAT = "Mã phông trong gói ({0}) khác phông đã chọn ({1})";
        public const string FILE_CODE_MISSING = "EAD.xml không ghi mã hồ sơ (fileCode)";
        public const string SUBMISSION_AGREEMENT_MISSING = "METS không ghi mã đăng ký yêu cầu nộp (altRecordID)";
        public const string RECORD_STATUS_INVALID_FORMAT = "RECORDSTATUS \"{0}\" không hợp lệ, coi như NEW";
        public const string SUBMISSION_AGREEMENT_MISMATCH_FORMAT = "altRecordID trong METS ({0}) khác mã hồ sơ ({1}){2}";
        public const string SUBMISSION_AGREEMENT_REGISTRATION_FORMAT = " và mã đăng ký yêu cầu nộp ({0})";
        public const string ATTACHMENT_UNSUPPORTED_FORMAT = "Tệp đính kèm {0} không có đặc tả riêng, kho chưa nhận tệp đính kèm";
        public const string LINKED_DOCUMENT_UNSUPPORTED = "Gói có tài liệu liên kết, kho chưa hỗ trợ";
        public const string UNKNOWN_ELEMENT_FORMAT = "{0}: thẻ <{1}> không thuộc cấu hình đóng gói SIP_hoso";
        public const string TYPE_NAME_UNKNOWN_FORMAT = "{0}: typeName \"{1}\" không có trong Loại tài liệu";
        public const string MAINTENANCE_NOT_PERMANENT_FORMAT = "{0}: thời hạn lưu trữ \"{1}\" khác 01 (nguồn nộp chỉ nhận Vĩnh viễn)";
        public const string DOC_ID_DUPLICATE_FORMAT = "Văn bản {0} khai trùng trong gói";
        public const string DOC_ID_INVALID_FORMAT = "docId \"{0}\" không có số thứ tự sau dấu chấm cuối";
        public const string DOC_ID_FILE_MISMATCH_FORMAT = "docId trong {0} là \"{1}\", khác tên tệp";
        public const string ELEMENT_ERROR_FORMAT = "{0}: {1}";
        public const string DOSSIER_LABEL = "EAD.xml";
        public const string AIP_FIELD_MISSING_FORMAT = "{0}: thiếu {1} ({2}) — bắt buộc ở AIP_hoso, chưa dựng được gói AIP tới khi điền ở màn sửa đặc tả rồi bấm Cập nhật AIP";
        public const string AIP_FIELD_MISSING_REJECT_FORMAT = "{0}: thiếu {1} ({2}) — bắt buộc ở AIP_hoso, cơ quan nộp cần bổ sung rồi nộp lại";
        public const string DUPLICATE_IN_ACCESSION_FORMAT = "Bỏ do trùng mã hồ sơ {0} với {1} trong cùng lần nộp";
        public const string DUPLICATE_EXISTING_FORMAT = "Mã hồ sơ {0} trùng hồ sơ đang lưu: chờ viên chức xử lý trùng";

    }
}
