namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface ISearchIndexService
    {
        void Enqueue(int dossierId);
        void RemoveDestroyedDocuments(List<int> documentIds);
        Task ProcessQueueAsync();
    }
}
