namespace sh.be.shared.Constants.Ai
{
    public static class AiModelConst
    {
        public const string CAPABILITY_VISION = "VISION";
        public const string CAPABILITY_PDF = "PDF";
        public const string CAPABILITY_JSON_MODE = "JSON_MODE";
        public static readonly IReadOnlyList<string> CAPABILITIES = [CAPABILITY_VISION, CAPABILITY_PDF, CAPABILITY_JSON_MODE];
        public const char CAPABILITY_SEPARATOR = ',';

        public const int CODE_MAX_LENGTH = 50;
        public const int DISPLAY_NAME_MAX_LENGTH = 200;
        public const int REMOTE_MODEL_NAME_MAX_LENGTH = 200;
        public const int CAPABILITIES_MAX_LENGTH = 100;
        public const int DEFAULT_PARAMS_JSON_MAX_LENGTH = 4000;
        public const int RESPONSE_MAPPING_JSON_MAX_LENGTH = 2000;

        public const int MAX_OUTPUT_TOKENS_MIN = 1;
        public const int MAX_OUTPUT_TOKENS_MAX = 200000;
        public const int MAX_OUTPUT_TOKENS_DEFAULT = 4096;
        public const string DEFAULT_PARAMS_EMPTY_JSON = "{}";

        public const string REQUEST_TEMPLATE_PLACEHOLDER_PATTERN = @"\{\{(.*?)\}\}";
        public static readonly IReadOnlyList<string> REQUEST_TEMPLATE_PLACEHOLDERS = ["model", "prompt", "system_prompt", "image_base64", "mime_type", "max_tokens"];

        public const string RESPONSE_MAPPING_KEY_TEXT = "text";
        public const string RESPONSE_MAPPING_KEY_INPUT_TOKENS = "inputTokens";
        public const string RESPONSE_MAPPING_KEY_OUTPUT_TOKENS = "outputTokens";
        public static readonly IReadOnlyList<string> RESPONSE_MAPPING_KEYS = [RESPONSE_MAPPING_KEY_TEXT, RESPONSE_MAPPING_KEY_INPUT_TOKENS, RESPONSE_MAPPING_KEY_OUTPUT_TOKENS];
        public const string JSON_PATH_PATTERN = @"^\$(\.[A-Za-z_][A-Za-z0-9_-]*|\[\d+\])+$";

        public const int MAX_PAGE_SIZE = 200;
    }
}
