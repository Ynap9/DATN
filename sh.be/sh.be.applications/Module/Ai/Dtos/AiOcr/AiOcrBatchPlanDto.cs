using sh.be.applications.Base.Dtos.Ai;

namespace sh.be.applications.Module.Ai.Dtos.AiOcr
{
    // Mọi thứ cần để đọc một văn bản của cặp dự án · loại văn bản, dựng một lần rồi dùng cho mọi văn bản của cặp (có API key: không log, không trả ra API)
    public class AiOcrBatchPlanDto
    {
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public int AiModelId { get; set; }
        public int ProviderId { get; set; }
        public int ProviderMaxConcurrency { get; set; }
        public int? ProviderRateLimitPerMinute { get; set; }
        public int ParallelLimit { get; set; }
        public int FieldConcurrency { get; set; }
        public int SlotCount { get; set; }
        public long EstimatedTokens { get; set; }
        public AiOcrModelDto Model { get; set; } = new();
        public AiOcrPagesDto Pages { get; set; } = new();
        public string SystemPrompt { get; set; } = String.Empty;
        public List<AiOcrFieldDto> Fields { get; set; } = [];
        // OutputKey (không phân biệt hoa thường) → trường; kết quả AI ghép về trường theo Id, không theo tên
        public Dictionary<string, int> DocumentFieldIdByKey { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        // Trường của cặp trong dự án → thứ tự cột import (dòng dữ liệu mới cần)
        public Dictionary<int, int> OrderFieldImportByFieldId { get; set; } = [];
        // Mọi trường bật OCR của cặp trong dự án, để xét văn bản đã sửa
        public HashSet<int> OcrFieldIds { get; set; } = [];
    }

    public class AiOcrSubmissionOutcomeDto
    {
        public string Kind { get; set; } = String.Empty;
        public long Tokens { get; set; }
        public int ChangedFieldCount { get; set; }
    }
}
