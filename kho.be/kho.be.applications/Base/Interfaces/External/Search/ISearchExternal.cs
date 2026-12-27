namespace kho.be.applications.Base.Interfaces.External.Search
{
    public interface ISearchExternal
    {
        bool IsConfigured { get; }

        // Ném lỗi khi không kết nối được, sai tài khoản hoặc cụm ở trạng thái đỏ
        void Check();
    }
}
