namespace kho.be.shared.Settings
{
    public class BackgroundJobSettings
    {
        public bool Enabled { get; set; } = true;
        public int WorkerCount { get; set; } = 2;
        public int ExportWorkerCount { get; set; } = 2;
        public BackgroundJobScheduleSettings Jobs { get; set; } = new();
    }

    public class BackgroundJobScheduleSettings
    {
        public string BackgroundTaskWatchdog { get; set; } = "*/5 * * * *";
        public string BackgroundTaskCleanup { get; set; } = "0 2 * * *";
        public string PackageSessionCleanup { get; set; } = "0 2 * * *";
        public string SigningBatchCleanup { get; set; } = "30 2 * * *";
        public string HolidayGenerate { get; set; } = "0 1 * * *";
        public string DisposalScan { get; set; } = "0 1 1 1 *";
        public string SubmissionDue { get; set; } = "0 7 1 * *";
        public string UsageCopyPurge { get; set; } = "30 1 * * *";
        public string TrackingRemind { get; set; } = "0 7 * * *";
        public string BackupIncremental { get; set; } = "0 1 * * *";
        public string BackupFull { get; set; } = "0 3 1 * *";
        public string BackupPurge { get; set; } = "0 5 * * *";
        public string SignatureCheck { get; set; } = "0 2 2 * *";
        public string SearchIndex { get; set; } = "* * * * *";
        public string SearchReconcile { get; set; } = "0 4 * * *";
        public string SearchKeywordPurge { get; set; } = "45 1 * * *";
    }
}
