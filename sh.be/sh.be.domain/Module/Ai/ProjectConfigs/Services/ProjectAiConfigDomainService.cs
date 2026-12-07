using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.domain.Module.Ai.ProjectConfigs.Entities;
using sh.be.domain.Module.Ai.Providers.Entities;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace sh.be.domain.Module.Ai.ProjectConfigs.Services
{
    public static class ProjectAiConfigDomainService
    {
        // Khoá lạ bị từ chối: gõ nhầm tên khoá mà bỏ qua thì dự án âm thầm đọc mọi trang và tốn tiền
        private static readonly JsonSerializerOptions PageRuleOptions = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

        // Luật chọn trang của dự án; để trống là đọc mọi trang, sai khuôn thì không đọc
        public static PageRule ParsePageRule(string? pageRuleJson)
        {
            if (String.IsNullOrWhiteSpace(pageRuleJson))
            {
                return new PageRule();
            }
            PageRule? rule;
            try
            {
                rule = JsonSerializer.Deserialize<PageRule>(pageRuleJson, PageRuleOptions);
            }
            catch (JsonException)
            {
                rule = null;
            }
            if (rule == null || rule.First < 1 || rule.Last < 1 || rule.SkipOver < 1
                || rule.Ranges?.Any(range => !IsPageRange(range)) == true
                || rule.Fields?.Values.Any(scope => scope is not (AiOcrConst.SCOPE_FIRST or AiOcrConst.SCOPE_LAST or AiOcrConst.SCOPE_ALL)) == true)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable, "Cách chọn trang trong cấu hình AI của dự án không hợp lệ");
            }
            return rule;

            static bool IsPageRange(string range)
            {
                var match = Regex.Match(range ?? String.Empty, @"^(\d{1,5})(?:-(\d{1,5}))?$");
                if (!match.Success)
                {
                    return false;
                }
                var from = int.Parse(match.Groups[1].Value);
                return from >= 1 && (!match.Groups[2].Success || int.Parse(match.Groups[2].Value) >= from);
            }
        }

        // OCR chỉ gọi được model còn dùng của nhà cung cấp còn dùng và nói giao thức OpenAI; dự án chế độ nội bộ không được gửi văn bản ra nhà cung cấp công khai
        public static (AiModel Model, AiProvider Provider) ResolveUsable(string aiMode, AiModel? model, AiProvider? provider)
        {
            if (model == null || provider == null || !model.IsActive || !provider.IsActive || provider.Protocol != AiProviderConst.PROTOCOL_OPENAI_COMPAT
                || (aiMode == ProjectAiConfigConst.AI_MODE_LOCAL && provider.Scope != AiProviderConst.SCOPE_LOCAL))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable,
                    "Model không dùng được: model và nhà cung cấp phải đang bật, giao thức OPENAI_COMPAT; dự án chế độ LOCAL chỉ dùng nhà cung cấp LOCAL");
            }
            return (model, provider);
        }

        // Tham số gọi model: mặc định của model, khoá trùng thì lấy của dự án; chưa có max_tokens thì lấy trần đầu ra của model
        public static Dictionary<string, JsonElement> MergeParams(AiModel model, ProjectAiConfig config)
        {
            var merged = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(model.DefaultParamsJson) ?? [];
            if (!String.IsNullOrWhiteSpace(config.ParamsOverrideJson))
            {
                foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(config.ParamsOverrideJson) ?? [])
                {
                    merged[key] = value;
                }
            }
            if (!merged.ContainsKey(AiOcrConst.MAX_TOKENS_PARAM))
            {
                merged[AiOcrConst.MAX_TOKENS_PARAM] = JsonSerializer.SerializeToElement(model.MaxOutputTokens);
            }
            return merged;
        }
    }

    public record PageRule(int? First = null, int? Last = null, List<string>? Ranges = null, int? SkipOver = null, Dictionary<string, string>? Fields = null);
}
