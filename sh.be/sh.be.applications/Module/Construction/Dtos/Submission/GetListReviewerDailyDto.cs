namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class GetListReviewerDailyDto
    {
        public DateTime Date { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
    }
}
