namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class GetListWrongFieldCountDto
    {
        public int DocumentFieldId { get; set; }
        public string Name { get; set; } = String.Empty;
        public int WrongCount { get; set; }
    }
}
