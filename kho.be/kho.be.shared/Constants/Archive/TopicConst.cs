namespace kho.be.shared.Constants.Archive
{
    public static class TopicConst
    {
        public const int NAME_MAX_LENGTH = 300;
        public const int DESCRIPTION_MAX_LENGTH = 2000;

        
        public const string TEXT_TOO_LONG_FORMAT = "Tên chuyên đề tối đa {0} ký tự, mô tả tối đa {1} ký tự";
        public const string AUDIT_CREATE_FORMAT = "Thêm chuyên đề {0}";
        public const string AUDIT_UPDATE_FORMAT = "Sửa chuyên đề {0}";
        public const string AUDIT_DELETE_FORMAT = "Xoá chuyên đề {0}";
        public const string AUDIT_ADD_DOSSIERS_FORMAT = "Thêm {0} hồ sơ vào chuyên đề {1}";
        public const string AUDIT_REMOVE_DOSSIER_FORMAT = "Bỏ hồ sơ {0} khỏi chuyên đề {1}";
        public const string AUDIT_SET_DOSSIER_TOPICS_FORMAT = "Đặt chuyên đề cho hồ sơ {0}";
    }
}
