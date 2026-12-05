namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostUserTotalDto : ViewCostMoneyDto
    {
        public int HeldDocuments { get; set; }
        public int DoneCount { get; set; }
        public int Quantity { get; set; }
    }
}
