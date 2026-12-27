namespace kho.be.applications.Base.Interfaces.External.Search
{
    public interface ISearchExternal
    {
        bool IsConfigured { get; }

        // Ném lỗi khi không kết nối được, sai tài khoản hoặc cụm ở trạng thái đỏ
        void Check();

        // Tạo chỉ mục trang văn bản kèm tên thay thế; đã có thì bỏ qua
        void CreatePageIndex();
    }
}
