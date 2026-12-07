namespace sh.be.shared.Constants.Ai
{
    public static class ProjectAiConfigConst
    {
        public const string AI_MODE_LOCAL = "LOCAL";
        public const string AI_MODE_API = "API";
        public static readonly IReadOnlyList<string> AI_MODES = [AI_MODE_LOCAL, AI_MODE_API];
        public const int AI_MODE_MAX_LENGTH = 10;

        public const int PARAMS_OVERRIDE_JSON_MAX_LENGTH = 4000;
        public const int EXTRA_INSTRUCTION_MAX_LENGTH = 2000;
        public const int PAGE_RULE_JSON_MAX_LENGTH = 1000;
        public const int PARALLEL_LIMIT_DEFAULT = 1;
        public const int PARALLEL_LIMIT_MIN = 1;
        public const int PARALLEL_LIMIT_MAX = AiProviderConst.MAX_CONCURRENCY_MAX;
    }
}
