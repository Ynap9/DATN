using kho.be.applications.Base.Dtos.Search;

namespace kho.be.applications.Base.Interfaces.External.Search
{
    public interface ISearchExternal
    {
        bool IsConfigured { get; }

        // Ném lỗi khi không kết nối được, sai tài khoản hoặc cụm ở trạng thái đỏ
        void Check();

        bool PageIndexExists();

        // Tạo chỉ mục trang văn bản kèm tên thay thế; đã có thì bỏ qua
        void CreatePageIndex();

        // Ghi đè theo khoá văn bản + trang; một trang bị từ chối thì ném lỗi
        void SavePages(List<SearchPageDto> pages);

        // Gỡ trang của hồ sơ, trừ các văn bản còn giữ
        void DeleteDossierPages(int dossierId, List<int> keptDocumentIds);

        void DeleteDocumentPages(List<int> documentIds);

        // Chỉ tìm hồ sơ Đang lưu; mỗi văn bản một kết quả kèm vài trang khớp nhất
        SearchPageResultDto SearchPages(SearchPageQueryDto query);
    }
}
