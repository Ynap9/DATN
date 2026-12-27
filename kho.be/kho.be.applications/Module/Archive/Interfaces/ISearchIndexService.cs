namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface ISearchIndexService
    {
        void Enqueue(int dossierId);
        void DeletePageTexts(List<int> documentIds);
    }
}
