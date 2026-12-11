namespace kho.be.shared.Constants.BackgroundJob
{
    public static class BackgroundJobConst
    {
        public const string DASHBOARD_PATH = "/hangfire";
        public const string CONFIG_SECTION = "BackgroundJob";
        public const int RETRY_ATTEMPTS = 2;

        public const string QUEUE_DEFAULT = "default";
        public const string QUEUE_EXPORT = "export";
        public const string QUEUE_IMPORT = "import";
        public const int IMPORT_WORKER_COUNT = 1;
        public const int SERVER_ALIVE_SECONDS = 90;
    }
}
