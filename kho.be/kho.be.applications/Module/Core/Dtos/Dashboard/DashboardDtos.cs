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
    }

    public class DashboardAttentionDto
    {
        // DashboardConst.ATTENTION_*, FE chọn màn đích theo mã này
        public int Type { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public int Count { get; set; }
        // Lượt sao lưu / kiểm toàn vẹn / kiểm chữ ký để mở thẳng; khối đếm nhiều đối tượng thì null
        public int? RefId { get; set; }
    }

    public class DashboardPeriodDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DashboardActivityDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int CompletedRegistrationCount { get; set; }
        public int ReceivedDossierCount { get; set; }
        public int ReceivedPackageCount { get; set; }
        public List<DashboardRequestCountDto> Requests { get; set; } = [];
        public int NewReaderCount { get; set; }
        public int BackupPassedCount { get; set; }
        public int BackupNotPassedCount { get; set; }
        public int IntegrityRunCount { get; set; }
        public int IntegrityErrorRunCount { get; set; }
        // Theo lượt kiểm chữ ký hoàn thành gần nhất trong kỳ; null khi kỳ không có lượt nào
        public int? SignatureExpiringCount { get; set; }
        public DashboardOnTimeDto RegistrationOnTime { get; set; } = new();
        public DashboardOnTimeDto RequestOnTime { get; set; } = new();
    }

    // Phiếu nhận trong kỳ của một loại, chia theo kết quả hiện tại
    public class DashboardRequestCountDto
    {
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Total { get; set; }
        public int OpenCount { get; set; }
        public int DoneCount { get; set; }
        public int RejectedCount { get; set; }
        public int CancelledCount { get; set; }
    }

    // Đơn nhận trong kỳ đã trả lời hoặc đã quá hạn; đơn chưa trả lời còn hạn chưa tính. Percent null khi chưa có đơn nào
    public class DashboardOnTimeDto
    {
        public int OnTimeCount { get; set; }
        public int Total { get; set; }
        public double? Percent { get; set; }
    }
}
