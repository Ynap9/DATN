namespace sh.be.applications.Base.Dtos.Ai
{
    // Xin chỗ gọi model cho một văn bản: chỗ đồng thời và lời gọi mỗi phút của nhà cung cấp, token giữ chỗ của dự án
    public class AiCallGateRequestDto
    {
        public string Owner { get; set; } = String.Empty;
        public int ProviderId { get; set; }
        public int SlotCount { get; set; }
        public int SlotCapacity { get; set; }
        public int CallCount { get; set; }
        // null = nhà cung cấp không giới hạn số lời gọi mỗi phút
        public int? CallsPerMinute { get; set; }
        public int ProjectId { get; set; }
        public long BudgetTokens { get; set; }
        // Token còn được dùng theo sổ SQL; null = dự án không giới hạn
        public long? BudgetCapacity { get; set; }
        public int LeaseSeconds { get; set; }
    }

    public class AiCallGateResultDto
    {
        public string Status { get; set; } = String.Empty;
        public int WaitMilliseconds { get; set; }
        public AiCallLeaseDto? Lease { get; set; }
    }

    // Chỗ đã giữ; nhả phần gọi model ngay khi sh.ai trả, nhả token sau khi sổ token đã lưu
    public class AiCallLeaseDto
    {
        public string Member { get; set; } = String.Empty;
        public int ProviderId { get; set; }
        public int ProjectId { get; set; }
        public int SlotCount { get; set; }
        public int CallCount { get; set; }
        public bool HasRate { get; set; }
        public long BudgetTokens { get; set; }
        public bool HasBudget { get; set; }
    }
}
