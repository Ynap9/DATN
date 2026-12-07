namespace sh.be.applications.Base.Dtos.Ai
{
    public class AiOcrExtractRequestDto
    {
        public string CorrelationId { get; set; } = String.Empty;
        public AiOcrFileDto File { get; set; } = new();
        public AiOcrPagesDto Pages { get; set; } = new();
        public AiOcrRenderDto? Render { get; set; }
        public AiOcrModelDto Model { get; set; } = new();
        public AiOcrPromptDto Prompt { get; set; } = new();
        public AiOcrOutputDto Output { get; set; } = new();
    }

    public class AiOcrFileDto
    {
        public string Url { get; set; } = String.Empty;
        public long? MaxBytes { get; set; }
    }

    public class AiOcrPagesDto
    {
        public int? First { get; set; }
        public int? Last { get; set; }
        public List<string>? Ranges { get; set; }
        public int? Max { get; set; }
        public string? Overflow { get; set; }
    }

    public class AiOcrRenderDto
    {
        public int? Dpi { get; set; }
        public int? MaxSide { get; set; }
        public int? JpegQuality { get; set; }
    }

    public class AiOcrModelDto
    {
        public string BaseUrl { get; set; } = String.Empty;
        public string? RemoteName { get; set; }
        public string? ApiKey { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
        public int? TimeoutSeconds { get; set; }
        public Dictionary<string, object>? Params { get; set; }
    }

    public class AiOcrPromptDto
    {
        public string Mode { get; set; } = String.Empty;
        public string? System { get; set; }
        public string? User { get; set; }
        public List<AiOcrFieldDto> Fields { get; set; } = [];
        // Số trường đọc song song tối đa; sh.ai lấy số nhỏ hơn giữa giá trị này và cấu hình của nó
        public int? FieldConcurrency { get; set; }
    }

    public class AiOcrFieldDto
    {
        public string Key { get; set; } = String.Empty;
        public bool Required { get; set; }
        public string? Prompt { get; set; }
        public string? Scope { get; set; }
    }

    public class AiOcrOutputDto
    {
        public string Mode { get; set; } = String.Empty;
    }
}
