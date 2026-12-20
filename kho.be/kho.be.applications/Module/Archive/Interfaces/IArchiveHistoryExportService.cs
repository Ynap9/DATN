using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveHistoryExportService
    {
        ExportFileDto Export(int dossierId);
    }
}
