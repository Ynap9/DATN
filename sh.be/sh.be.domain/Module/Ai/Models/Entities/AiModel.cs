using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace sh.be.domain.Module.Ai.Models.Entities
{
    [Table(nameof(AiModel), Schema = DbSchemas.Ai)]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    [Index(nameof(ProviderId), Name = $"IX_{nameof(AiModel)}_{nameof(ProviderId)}")]
    public class AiModel : ISoftDeleted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(AiModel)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProviderId { get; private set; }
        [MaxLength(AiModelConst.CODE_MAX_LENGTH)]
        public string Code { get; private set; } = String.Empty;
        [MaxLength(AiModelConst.DISPLAY_NAME_MAX_LENGTH)]
        public string DisplayName { get; private set; } = String.Empty;
        [MaxLength(AiModelConst.REMOTE_MODEL_NAME_MAX_LENGTH)]
        public string RemoteModelName { get; private set; } = String.Empty;
        [MaxLength(AiModelConst.CAPABILITIES_MAX_LENGTH)]
        public string Capabilities { get; private set; } = String.Empty;
        public int MaxOutputTokens { get; private set; }
        [MaxLength(AiModelConst.DEFAULT_PARAMS_JSON_MAX_LENGTH)]
        public string DefaultParamsJson { get; private set; } = String.Empty;
        public string? RequestTemplateJson { get; private set; }
        [MaxLength(AiModelConst.RESPONSE_MAPPING_JSON_MAX_LENGTH)]
        public string? ResponseMappingJson { get; private set; }
        public bool IsActive { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private AiModel()
        {
        }

        public static AiModel Create(int providerId, string providerProtocol, string code, string displayName, string remoteModelName, List<string>? capabilities, int? maxOutputTokens,
            string? defaultParamsJson, string? requestTemplateJson, string? responseMappingJson, bool isActive, string? createdBy, DateTime createdDate)
        {
            var normalizedCode = code.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(normalizedCode, AiProviderConst.CODE_PATTERN))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Mã model chỉ gồm chữ thường, số, dấu gạch ngang, dài 2–50 ký tự");
            }
            var model = new AiModel
            {
                ProviderId = providerId,
                Code = normalizedCode,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
            model.SetValues(providerProtocol, displayName, remoteModelName, capabilities, maxOutputTokens ?? AiModelConst.MAX_OUTPUT_TOKENS_DEFAULT,
                defaultParamsJson, requestTemplateJson, responseMappingJson, isActive);
            return model;
        }

        public void Update(string providerProtocol, string displayName, string remoteModelName, List<string>? capabilities, int maxOutputTokens, string? defaultParamsJson,
            string? requestTemplateJson, string? responseMappingJson, bool isActive, string? modifiedBy, DateTime modifiedDate)
        {
            SetValues(providerProtocol, displayName, remoteModelName, capabilities, maxOutputTokens, defaultParamsJson, requestTemplateJson, responseMappingJson,
                isActive);
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }

        private void SetValues(string providerProtocol, string displayName, string remoteModelName, List<string>? capabilities, int maxOutputTokens, string? defaultParamsJson,
            string? requestTemplateJson, string? responseMappingJson, bool isActive)
        {
            var trimmedDisplayName = displayName.Trim();
            if (trimmedDisplayName.Length == 0 || trimmedDisplayName.Length > AiModelConst.DISPLAY_NAME_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Tên hiển thị bắt buộc, tối đa {AiModelConst.DISPLAY_NAME_MAX_LENGTH} ký tự");
            }
            var trimmedRemoteModelName = remoteModelName.Trim();
            if (trimmedRemoteModelName.Length == 0 || trimmedRemoteModelName.Length > AiModelConst.REMOTE_MODEL_NAME_MAX_LENGTH
                || trimmedRemoteModelName.Any(Char.IsWhiteSpace))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Tên model gửi nhà cung cấp bắt buộc, tối đa {AiModelConst.REMOTE_MODEL_NAME_MAX_LENGTH} ký tự, không chứa khoảng trắng");
            }

            var requestedCapabilities = (capabilities ?? []).Select(c => c.Trim().ToUpperInvariant()).ToList();
            var unknownCapability = requestedCapabilities.FirstOrDefault(c => !AiModelConst.CAPABILITIES.Contains(c));
            if (unknownCapability != null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Khả năng {unknownCapability} không hợp lệ, chỉ nhận {String.Join(", ", AiModelConst.CAPABILITIES)}");
            }
            // Lưu theo thứ tự cố định của danh sách khả năng để cùng một tập luôn ra cùng một chuỗi
            var normalizedCapabilities = String.Join(AiModelConst.CAPABILITY_SEPARATOR, AiModelConst.CAPABILITIES.Where(requestedCapabilities.Contains));

            if (maxOutputTokens < AiModelConst.MAX_OUTPUT_TOKENS_MIN || maxOutputTokens > AiModelConst.MAX_OUTPUT_TOKENS_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Số token đầu ra tối đa phải từ {AiModelConst.MAX_OUTPUT_TOKENS_MIN} đến {AiModelConst.MAX_OUTPUT_TOKENS_MAX}");
            }

            var normalizedDefaultParams = String.IsNullOrWhiteSpace(defaultParamsJson) ? AiModelConst.DEFAULT_PARAMS_EMPTY_JSON : defaultParamsJson.Trim();
            if (normalizedDefaultParams.Length > AiModelConst.DEFAULT_PARAMS_JSON_MAX_LENGTH || !IsJsonObject(normalizedDefaultParams))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Tham số mặc định phải là JSON object hợp lệ, tối đa {AiModelConst.DEFAULT_PARAMS_JSON_MAX_LENGTH} ký tự");
            }

            var (normalizedRequestTemplate, normalizedResponseMapping) = NormalizeCustomHttpTemplate(providerProtocol, requestTemplateJson, responseMappingJson);

            DisplayName = trimmedDisplayName;
            RemoteModelName = trimmedRemoteModelName;
            Capabilities = normalizedCapabilities;
            MaxOutputTokens = maxOutputTokens;
            DefaultParamsJson = normalizedDefaultParams;
            RequestTemplateJson = normalizedRequestTemplate;
            ResponseMappingJson = normalizedResponseMapping;
            IsActive = isActive;
        }

        // Chỉ giao thức CUSTOM_HTTP tự mô tả cách gọi: mẫu request chỉ dùng placeholder đã biết, mapping chỉ trỏ JSONPath đơn tới kết quả và số token
        private static (string? RequestTemplateJson, string? ResponseMappingJson) NormalizeCustomHttpTemplate(string providerProtocol,
            string? requestTemplateJson, string? responseMappingJson)
        {
            var requestTemplate = String.IsNullOrWhiteSpace(requestTemplateJson) ? null : requestTemplateJson.Trim();
            var responseMapping = String.IsNullOrWhiteSpace(responseMappingJson) ? null : responseMappingJson.Trim();
            if (providerProtocol != AiProviderConst.PROTOCOL_CUSTOM_HTTP)
            {
                if (requestTemplate != null || responseMapping != null)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, $"Chỉ giao thức {AiProviderConst.PROTOCOL_CUSTOM_HTTP} dùng mẫu request và mapping kết quả");
                }
                return (null, null);
            }

            if (requestTemplate == null || responseMapping == null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Giao thức {AiProviderConst.PROTOCOL_CUSTOM_HTTP} bắt buộc có mẫu request và mapping kết quả");
            }
            if (!IsJsonObject(requestTemplate))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Mẫu request phải là JSON object hợp lệ");
            }
            var unknownPlaceholder = Regex.Matches(requestTemplate, AiModelConst.REQUEST_TEMPLATE_PLACEHOLDER_PATTERN)
                .Select(match => match.Groups[1].Value)
                .FirstOrDefault(name => !AiModelConst.REQUEST_TEMPLATE_PLACEHOLDERS.Contains(name));
            if (unknownPlaceholder != null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Mẫu request có placeholder lạ {{{{{unknownPlaceholder}}}}}, chỉ nhận {String.Join(", ", AiModelConst.REQUEST_TEMPLATE_PLACEHOLDERS.Select(name => $"{{{{{name}}}}}"))}");
            }

            if (responseMapping.Length > AiModelConst.RESPONSE_MAPPING_JSON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mapping kết quả tối đa {AiModelConst.RESPONSE_MAPPING_JSON_MAX_LENGTH} ký tự");
            }
            Dictionary<string, string>? mapping;
            try
            {
                mapping = JsonSerializer.Deserialize<Dictionary<string, string>>(responseMapping);
            }
            catch (JsonException)
            {
                mapping = null;
            }
            if (mapping == null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Mapping kết quả phải là JSON object, mỗi giá trị là một chuỗi JSONPath");
            }
            var unknownKey = mapping.Keys.FirstOrDefault(key => !AiModelConst.RESPONSE_MAPPING_KEYS.Contains(key));
            if (unknownKey != null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mapping kết quả có khoá lạ {unknownKey}, chỉ nhận {String.Join(", ", AiModelConst.RESPONSE_MAPPING_KEYS)}");
            }
            if (!mapping.ContainsKey(AiModelConst.RESPONSE_MAPPING_KEY_TEXT))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mapping kết quả bắt buộc có khoá {AiModelConst.RESPONSE_MAPPING_KEY_TEXT}");
            }
            var invalidPath = mapping.FirstOrDefault(item => !Regex.IsMatch(item.Value, AiModelConst.JSON_PATH_PATTERN));
            if (invalidPath.Key != null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"JSONPath của {invalidPath.Key} chỉ được là đường dẫn đơn dạng $.a.b[0].c, không có điều kiện hay biểu thức");
            }
            return (requestTemplate, responseMapping);
        }

        private static bool IsJsonObject(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                return document.RootElement.ValueKind == JsonValueKind.Object;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
