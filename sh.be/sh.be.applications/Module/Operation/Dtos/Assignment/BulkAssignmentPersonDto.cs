namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignmentPersonDto
    {
        public string UserId { get; set; } = String.Empty;
        public string? FullName { get; set; }
        public int Documents { get; set; }
        public int Boxes { get; set; }
        public int Profiles { get; set; }
        public int Units { get; set; }
        public string? RangeLabel { get; set; }
        public int? ExistingActiveTicketId { get; set; }
        public string? QaBatchLabel { get; set; }
        public bool OverLimit { get; set; }
        public double? DocumentsPerDay { get; set; }
        public string? SpeedSource { get; set; }
        public double? ExpectedFinishDays { get; set; }
    }
}
