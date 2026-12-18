namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveAipService
    {
        Task<string> BuildAsync(int dossierId, string? userId);
        int EnqueueBuild(int dossierId, Guid requestId);
        bool IsBuildTaskRunning(int dossierId);
    }
}
