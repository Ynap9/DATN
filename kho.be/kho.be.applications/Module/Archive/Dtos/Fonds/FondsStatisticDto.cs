namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    // Thời gian tài liệu và số liệu tự tính của một phông
    public record FondsStatisticDto(int? FromYear, int? ToYear, int DossierCount, int TotalDocumentCount, int AccessionCount);
}
