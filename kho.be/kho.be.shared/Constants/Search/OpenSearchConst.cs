namespace kho.be.shared.Constants.Search
{
    public static class OpenSearchConst
    {
        public const string CONFIG_SECTION = "OpenSearch";
        public const int REQUEST_TIMEOUT_SECONDS = 3;
        public const int WRITE_TIMEOUT_SECONDS = 30;
        // Gợi ý chậm thì bỏ, người dùng đang gõ tiếp
        public const int SUGGEST_TIMEOUT_SECONDS = 1;
        public const int SAVE_BATCH_SIZE = 200;

        // Code chỉ gọi tên thay thế; đổi cấu trúc thì tăng số phiên bản, nạp đủ rồi mới chuyển tên thay thế sang
        public const string PAGE_ALIAS_FORMAT = "{0}-pages";
        public const string PAGE_INDEX_FORMAT = "{0}-pages-v1";
        // Bản dựng lại mang thời điểm tạo. Mẫu tên phải bao mọi bản để dọn được bản thừa
        public const string PAGE_REBUILD_INDEX_FORMAT = "{0}-pages-{1:yyyyMMddHHmmss}";
        public const string PAGE_INDEX_PATTERN_FORMAT = "{0}-pages-*";
        // Văn bản - trang
        public const string PAGE_ID_FORMAT = "{0}-{1}";

        public const string FOLD_FIELD = "fold";

        // Đặc tả đã chỉnh lý nên đáng tin hơn chữ nhận dạng; đúng dấu hơn bỏ dấu
        public const double BOOST_CODE = 60;
        public const double BOOST_SUBJECT = 6;
        public const double BOOST_METADATA = 3;
        public const double BOOST_CONTENT = 1.5;
        public const double FOLD_BOOST_RATIO = 0.5;
        // Tối đa 2 từ thì phải khớp hết, nhiều hơn thì khớp từ 75%
        public const string MINIMUM_SHOULD_MATCH = "2<75%";
        public const int PHRASE_SLOP = 2;
        // Số từ tối đa mà chữ cuối đang gõ dở được mở rộng ra
        public const int SUGGEST_MAX_EXPANSIONS = 200;
        // Số (có thể kèm một chữ cái: 325a), dấu gạch chéo, ký hiệu gồm các cụm nối bằng "-" hoặc "/"
        public const string CODE_PATTERN = @"(\d+\p{L}?)\s*/\s*([\p{L}\d&]+(?:\s*[-/]\s*[\p{L}\d&]+)*)";
        public const string METADATA_QUERY_NAME = "metadata";

        public const int PAGES_PER_DOCUMENT = 3;
        public const int HIGHLIGHT_FRAGMENT_SIZE = 160;
        public const string HIGHLIGHT_PRE_TAG = "<mark>";
        public const string HIGHLIGHT_POST_TAG = "</mark>";
        public const string PAGES_INNER_HITS = "pages";
        public const string DOCUMENT_COUNT_AGGREGATION = "documents";
        public const string DOSSIER_COUNT_AGGREGATION = "dossiers";
        public const int DOCUMENT_COUNT_PRECISION = 40000;
        // Số văn bản đọc mỗi lần khi so chỉ mục với DB
        public const int STATE_BATCH_SIZE = 1000;
        // OpenSearch không cho lật quá số kết quả này
        public const int MAX_RESULT_WINDOW = 10000;

        public const string ANALYZER_TEXT = "vi_text";
        public const string ANALYZER_TEXT_SEARCH = "vi_text_search";
        public const string ANALYZER_FOLD = "vi_fold";
        public const string ANALYZER_FOLD_SEARCH = "vi_fold_search";
        public const string NORMALIZER_CODE = "vi_code";
        public const string CHAR_FILTER_TONE = "vi_tone";
        public const string CHAR_FILTER_SPACE = "vi_space";
        public const string FILTER_ABBREVIATION = "vi_abbreviation";
        public const string FILTER_ABBREVIATION_FOLD = "vi_abbreviation_fold";
        public const string FILTER_I_Y = "vi_i_y";

        public const string ICU_TOKENIZER = "icu_tokenizer";
        public const string ICU_NORMALIZER = "icu_normalizer";
        public const string ICU_FOLDING = "icu_folding";

        // Hai kiểu đặt dấu của cùng một từ (hoà / hòa, uỷ / ủy) đưa về một kiểu
        public static readonly string[] TONE_MAPPINGS =
        [
            "oà => òa", "oá => óa", "oả => ỏa", "oã => õa", "oạ => ọa",
            "oè => òe", "oé => óe", "oẻ => ỏe", "oẽ => õe", "oẹ => ọe",
            "uỳ => ùy", "uý => úy", "uỷ => ủy", "uỹ => ũy", "uỵ => ụy",
            // "qu" là phụ âm nên dấu nằm ở y, giữ nguyên
            "quỳ => quỳ", "quý => quý", "quỷ => quỷ", "quỹ => quỹ", "quỵ => quỵ",
        ];

        // Ký hiệu có nơi nhập "KH - UBND", có nơi "KH-UBND": bỏ hết khoảng trắng để coi là một
        public static readonly string[] SPACE_MAPPINGS = ["\\u0020 => "];

        // Hai cách viết i / y của cùng một tiếng (kỹ / kĩ, quý / quí). Chỉ đổi khi khớp cả tiếng nên tên như Thy, Vy giữ nguyên
        public static readonly string[] I_Y_RULES =
        [
            "hy => hi", "hỳ => hì", "hý => hí", "hỷ => hỉ", "hỹ => hĩ", "hỵ => hị",
            "ky => ki", "kỳ => kì", "ký => kí", "kỷ => kỉ", "kỹ => kĩ", "kỵ => kị",
            "ly => li", "lỳ => lì", "lý => lí", "lỷ => lỉ", "lỹ => lĩ", "lỵ => lị",
            "my => mi", "mỳ => mì", "mý => mí", "mỷ => mỉ", "mỹ => mĩ", "mỵ => mị",
            "sy => si", "sỳ => sì", "sý => sí", "sỷ => sỉ", "sỹ => sĩ", "sỵ => sị",
            "ty => ti", "tỳ => tì", "tý => tí", "tỷ => tỉ", "tỹ => tĩ", "tỵ => tị",
            "quy => qui", "quỳ => quì", "quý => quí", "quỷ => quỉ", "quỹ => quĩ", "quỵ => quị",
        ];

        // Tên loại văn bản lấy theo Nghị định 30/2020/NĐ-CP Phụ lục III, còn lại là tên cơ quan, thuật ngữ hay gặp.
        // Chỉ nhận từ viết tắt có một nghĩa. Từ nhiều nghĩa (TT, CP, KH, BC, CV, CT, HĐ, TB, CTr) làm kết quả lẫn văn bản không liên quan
        public static readonly string[] ABBREVIATIONS =
        [
            "ubnd, ủy ban nhân dân",
            "hđnd, hội đồng nhân dân",
            "ubmttq, ủy ban mặt trận tổ quốc",
            "qđ, quyết định",
            "nq, nghị quyết",
            "qyđ, quy định",
            "ttr, tờ trình",
            "bb, biên bản",
            "bgn, bản ghi nhớ",
            "guq, giấy ủy quyền",
            "ggt, giấy giới thiệu",
            "tnhh, trách nhiệm hữu hạn",
            "tnmt, tài nguyên môi trường, tài nguyên và môi trường",
            "bql, ban quản lý",
            "gpmb, giải phóng mặt bằng",
            "gcn, giấy chứng nhận",
            "qsdđ, quyền sử dụng đất",
            "pccc, phòng cháy chữa cháy",
            "tthc, thủ tục hành chính",
            "cchc, cải cách hành chính",
            "cntt, công nghệ thông tin",
            "khcn, khoa học công nghệ, khoa học và công nghệ",
            "bcđ, ban chỉ đạo",
            "cbcc, cán bộ công chức",
            "hđlđ, hợp đồng lao động",
            "bhxh, bảo hiểm xã hội",
            "tscđ, tài sản cố định",
            "attp, an toàn thực phẩm",
            "vsattp, atvstp, vệ sinh an toàn thực phẩm, an toàn vệ sinh thực phẩm",
        ];

        // Bỏ dấu thì thành từ khác (NĐ thành ND: nhân dân, nội dung) nên chỉ áp cho bản có dấu
        public static readonly string[] ACCENTED_ABBREVIATIONS =
        [
            "nđ, nghị định",
        ];
    }
}
