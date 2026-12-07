namespace sh.be.shared.Settings
{
    public class BackgroundJobSettings
    {
        public bool Enabled { get; set; } = true;
        public int WorkerCount { get; set; } = 2;
        public int ExportWorkerCount { get; set; } = 2;
        // Số dự án OCR cả dự án chạy cùng lúc trên một máy; tác vụ OCR chạy hàng giờ nên đặt queue riêng, không giữ worker của import / xuất / job định kỳ
        public int AiOcrWorkerCount { get; set; } = 2;
        public BackgroundJobScheduleSettings Jobs { get; set; } = new();
    }

    public class BackgroundJobScheduleSettings
    {
        public string ProjectDeadlineCheck { get; set; } = "0 7 * * *";
        public string SubmissionExportCleanup { get; set; } = "0 2 * * *";
        public string PackageSessionCleanup { get; set; } = "0 2 * * *";
        public string SigningBatchCleanup { get; set; } = "30 2 * * *";
        public string BackgroundTaskWatchdog { get; set; } = "*/5 * * * *";
        public string BackgroundTaskCleanup { get; set; } = "0 2 * * *";
        public string QaReturnedDailyNotification { get; set; } = "30 17 * * *";
    }
}
