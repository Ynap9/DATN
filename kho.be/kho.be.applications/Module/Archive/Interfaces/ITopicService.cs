using kho.be.applications.Module.Archive.Dtos.Topic;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface ITopicService
    {
        List<GetListTopicDto> FindAll(FindTopicDto dto);
        FindTopicByIdDto FindById(int id);
        int Create(CreateTopicDto dto);
        void Update(int id, UpdateTopicDto dto);
        void Delete(int id);
        PagingResult<GetListTopicDossierDto> FindDossiers(int topicId, FindPagingTopicDossierDto dto);
        void AddDossiers(int topicId, AddTopicDossiersDto dto);
        void RemoveDossier(int topicId, int dossierId);
        List<int> FindTopicsOfDossier(int dossierId);
        void SetTopicsOfDossier(int dossierId, SetDossierTopicsDto dto);
        void UpdatePublic(int id, UpdateTopicPublicDto dto);
    }
}
