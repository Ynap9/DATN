namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    // Thẻ số liệu tại thời điểm xem; hồ sơ, văn bản, trang, dung lượng chỉ tính hồ sơ Đang lưu
    public class DashboardSummaryDto
    {
        public int FondsCount { get; set; }
        public int DossierCount { get; set; }
        public int PackageCount { get; set; }
        public int DocumentCount { get; set; }
        public long PageCount { get; set; }
        public long TotalSize { get; set; }
        public int DisposalReviewCount { get; set; }
        public int DestroyedCount { get; set; }
        public List<DashboardPublishLevelCountDto> PublishLevels { get; set; } = [];
        // Nhiều nhất trước; văn bản chưa có loại thì không nằm trong danh sách
        public List<DashboardDocumentTypeCountDto> DocumentTypes { get; set; } = [];
    }
}
