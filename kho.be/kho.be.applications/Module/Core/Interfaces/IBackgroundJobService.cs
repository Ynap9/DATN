using kho.be.applications.Base.Dtos.BackgroundJob;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface IBackgroundJobService
    {
        BackgroundJobConnectionDto CheckConnection();
    }
}
