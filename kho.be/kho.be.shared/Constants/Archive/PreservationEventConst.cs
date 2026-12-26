using kho.be.shared.Constants.Packaging;

namespace kho.be.shared.Constants.Archive
{
    // Sự kiện bảo quản theo PREMIS: mã loại theo từ vựng eventType của Library of Congress, nhãn tiếng Việt cho màn Lịch sử xử lý.
    // Task sau thêm loại mới, không sửa loại cũ vì mã đã ghi trong bảng
    public static class PreservationEventConst
    {
        public const int OBJECT_DOSSIER = 1;
        public const int OBJECT_DOCUMENT = 2;

        public const string TYPE_INFORMATION_PACKAGE_CREATION = "information package creation";
        public const string TYPE_MESSAGE_DIGEST_CALCULATION = PackageBuildConst.PREMIS_EVENT_SEAL;
        public const string TYPE_FIXITY_CHECK = "fixity check";
        public const string TYPE_METADATA_MODIFICATION = "metadata modification";
        public const string TYPE_ACCESSION = "accession";
        public const string TYPE_DEACCESSION = "deaccession";
        public const string TYPE_APPRAISAL = "appraisal";
        public const string TYPE_DIGITAL_SIGNATURE_GENERATION = "digital signature generation";
        public const string TYPE_REPLICATION = "replication";
        public const string TYPE_DELETION = "deletion";

        public static readonly IReadOnlyDictionary<string, string> TYPE_LABELS = new Dictionary<string, string>
        {
            { TYPE_INFORMATION_PACKAGE_CREATION, "Tiếp nhận gói, dựng gói AIP" },
            { TYPE_MESSAGE_DIGEST_CALCULATION, "Niêm phong gói AIP" },
            { TYPE_FIXITY_CHECK, "Kiểm mã băm" },
            { TYPE_METADATA_MODIFICATION, "Sửa đặc tả" },
            { TYPE_ACCESSION, "Tiếp nhận hồ sơ trùng" },
            { TYPE_DEACCESSION, "Không tiếp nhận hồ sơ trùng" },
            { TYPE_APPRAISAL, "Xác định giá trị" },
            { TYPE_DIGITAL_SIGNATURE_GENERATION, "Ký số tệp" },
            { TYPE_REPLICATION, "Phục hồi tệp từ bản sao lưu" },
            { TYPE_DELETION, "Huỷ tài liệu" },
        };

        public const int OUTCOME_SUCCESS = 1;
        public const int OUTCOME_FAILURE = 2;

        // Phạm vi lọc của tab Lịch sử xử lý
        public const int SCOPE_ALL = 0;
        public const int SCOPE_DOSSIER = 1;
        public const int SCOPE_DOCUMENT = 2;

        public const string OBJECT_LABEL_DOSSIER = "Hồ sơ";
        public const string OBJECT_LABEL_DOCUMENT = "Văn bản";
        public const string OBJECT_LABEL_DOCUMENT_ORDER_PREFIX = "Văn bản .";
        public const string AGENT_SYSTEM = "Hệ thống";

        public const int EVENT_TYPE_MAX_LENGTH = 100;
        public const int DETAIL_MAX_LENGTH = 2000;
    }
}
