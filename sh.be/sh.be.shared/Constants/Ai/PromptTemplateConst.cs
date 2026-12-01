namespace sh.be.shared.Constants.Ai
{
    public static class PromptTemplateConst
    {
        public const string STATUS_DRAFT = "DRAFT";
        public const string STATUS_PUBLISHED = "PUBLISHED";
        public const string STATUS_ARCHIVED = "ARCHIVED";
        public const int STATUS_MAX_LENGTH = 20;
        public const int NOTE_MAX_LENGTH = 1000;

        public const string NORMALIZE_NONE = "NONE";
        public const string NORMALIZE_TRIM = "TRIM";
        public const string NORMALIZE_DIGITS = "DIGITS";
        public const string NORMALIZE_NUMBER = "NUMBER";
        public const string NORMALIZE_DATE_DMY = "DATE_DMY";
        public const string NORMALIZE_UPPER = "UPPER";
        public static readonly IReadOnlyList<string> NORMALIZE_RULES = [NORMALIZE_NONE, NORMALIZE_TRIM, NORMALIZE_DIGITS, NORMALIZE_NUMBER, NORMALIZE_DATE_DMY, NORMALIZE_UPPER];
        public const int NORMALIZE_RULE_MAX_LENGTH = 30;

        public const int PROMPT_MAX_LENGTH = 20000;
        public const int OUTPUT_KEY_MAX_LENGTH = 450;
        public const int FIELD_DESCRIPTION_MAX_LENGTH = 2000;
        public const int FIELD_EXAMPLE_MAX_LENGTH = 500;
        public static readonly IReadOnlyDictionary<string, string> NORMALIZE_RULE_DESCRIPTIONS = new Dictionary<string, string>
        {
            { NORMALIZE_TRIM, "bỏ khoảng trắng thừa" },
            { NORMALIZE_DIGITS, "chỉ gồm chữ số" },
            { NORMALIZE_NUMBER, "số, không dấu phân cách" },
            { NORMALIZE_DATE_DMY, "ngày dạng dd/MM/yyyy" },
            { NORMALIZE_UPPER, "chữ in hoa" },
        };
    }
}
