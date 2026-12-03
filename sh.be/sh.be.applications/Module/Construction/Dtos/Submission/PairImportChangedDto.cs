namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    // Payload SignalR PairImportChanged: cặp bắt đầu / thôi chạy import nền
    public class PairImportChangedDto
    {
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public bool IsRunning { get; set; }
        public int TaskId { get; set; }
        public DateTime? FinishedDate { get; set; }
    }
}
