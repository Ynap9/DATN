namespace kho.be.applications.Base.Dtos.DataReader
{
    public record SheetTable(IReadOnlyList<string> Headers, IReadOnlyList<SheetRow> Rows);
}
