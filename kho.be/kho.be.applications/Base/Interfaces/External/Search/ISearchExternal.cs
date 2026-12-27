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

        // Tạo bản chỉ mục mới chưa ai tìm tới, trả tên để ghi dữ liệu vào
        string CreateRebuildIndex(DateTime createdDate);

        // Chuyển tên thay thế sang bản chỉ mục này trong một lệnh, người đang tìm không bị gián đoạn
        void SwitchPageIndex(string indexName);

        // Xoá các bản chỉ mục không được tên thay thế trỏ tới
        void DeleteUnusedPageIndexes();

        SearchIndexSizeDto CountPages();

        // Mọi văn bản đang có trong chỉ mục
        List<SearchDocumentStateDto> FindDocumentStates();

        // Ghi đè theo khoá văn bản + trang; một trang bị từ chối thì ném lỗi. indexName trống thì ghi vào chỉ mục đang dùng
        void SavePages(List<SearchPageDto> pages, string? indexName = null);

        // Gỡ trang của hồ sơ, trừ các văn bản còn giữ
        void DeleteDossierPages(int dossierId, List<int> keptDocumentIds);

        void DeleteDocumentPages(List<int> documentIds);

        // Chỉ tìm hồ sơ Đang lưu; mỗi văn bản một kết quả kèm vài trang khớp nhất
        SearchPageResultDto SearchPages(SearchPageQueryDto query);

        // Hồ sơ Đang lưu có tiêu đề chứa cụm đang gõ, chữ cuối có thể gõ dở; reader null là cán bộ
        List<int> SuggestDossiers(string keyword, SearchReaderScopeDto? reader, int take);

        // Như trên nhưng theo trích yếu văn bản
        List<int> SuggestDocuments(string keyword, SearchReaderScopeDto? reader, int take);
    }
}
