using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.ProjectConfigs.Services;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace sh.be.domain.Module.Ai.ProjectConfigs.Entities
{
    [Table(nameof(ProjectAiConfig), Schema = DbSchemas.Ai)]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), IsUnique = true, Name = UniqueProjectDocumentTypeIndexName)]
    [Index(nameof(PrimaryModelId), Name = $"IX_{nameof(ProjectAiConfig)}_{nameof(PrimaryModelId)}")]
    [Index(nameof(FallbackModelId), Name = $"IX_{nameof(ProjectAiConfig)}_{nameof(FallbackModelId)}")]
    public class ProjectAiConfig : ISoftDeleted
    {
        public const string UniqueProjectDocumentTypeIndexName = $"IX_{nameof(ProjectAiConfig)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        [MaxLength(ProjectAiConfigConst.AI_MODE_MAX_LENGTH)]
        public string AiMode { get; private set; } = String.Empty;
        public int PrimaryModelId { get; private set; }
        public int? FallbackModelId { get; private set; }
        public int? PromptTemplateId { get; private set; }
        [MaxLength(ProjectAiConfigConst.PARAMS_OVERRIDE_JSON_MAX_LENGTH)]
        public string? ParamsOverrideJson { get; private set; }
        [MaxLength(ProjectAiConfigConst.EXTRA_INSTRUCTION_MAX_LENGTH)]
        public string? ExtraInstruction { get; private set; }
        [MaxLength(ProjectAiConfigConst.PAGE_RULE_JSON_MAX_LENGTH)]
        public string? PageRuleJson { get; private set; }
        public int ParallelLimit { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private ProjectAiConfig()
        {
        }

        public static ProjectAiConfig Create(int projectId, int documentTypeId, string aiMode, int primaryModelId, int? fallbackModelId, int? promptTemplateId,
            string? paramsOverrideJson, string? extraInstruction, string? pageRuleJson, int parallelLimit, string? createdBy, DateTime createdDate)
        {
            var config = new ProjectAiConfig
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
            config.SetValues(aiMode, primaryModelId, fallbackModelId, promptTemplateId, paramsOverrideJson, extraInstruction, pageRuleJson, parallelLimit);
            return config;
        }

        public void Update(string aiMode, int primaryModelId, int? fallbackModelId, int? promptTemplateId, string? paramsOverrideJson, string? extraInstruction,
            string? pageRuleJson, int parallelLimit, string? modifiedBy, DateTime modifiedDate)
        {
            SetValues(aiMode, primaryModelId, fallbackModelId, promptTemplateId, paramsOverrideJson, extraInstruction, pageRuleJson, parallelLimit);
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }

        private void SetValues(string aiMode, int primaryModelId, int? fallbackModelId, int? promptTemplateId, string? paramsOverrideJson, string? extraInstruction,
            string? pageRuleJson, int parallelLimit)
        {
            if (!ProjectAiConfigConst.AI_MODES.Contains(aiMode))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Chế độ AI chỉ nhận {String.Join(", ", ProjectAiConfigConst.AI_MODES)}");
            }
            if (fallbackModelId == primaryModelId)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Model dự phòng phải khác model chính");
            }
            if (parallelLimit < ProjectAiConfigConst.PARALLEL_LIMIT_MIN || parallelLimit > ProjectAiConfigConst.PARALLEL_LIMIT_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Số văn bản đọc song song phải từ {ProjectAiConfigConst.PARALLEL_LIMIT_MIN} đến {ProjectAiConfigConst.PARALLEL_LIMIT_MAX}");
            }

            var paramsOverride = String.IsNullOrWhiteSpace(paramsOverrideJson) ? null : paramsOverrideJson.Trim();
            if (paramsOverride != null && (paramsOverride.Length > ProjectAiConfigConst.PARAMS_OVERRIDE_JSON_MAX_LENGTH || !IsJsonObject(paramsOverride)))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Tham số ghi đè phải là JSON object hợp lệ, tối đa {ProjectAiConfigConst.PARAMS_OVERRIDE_JSON_MAX_LENGTH} ký tự");
            }
            var instruction = String.IsNullOrWhiteSpace(extraInstruction) ? null : extraInstruction.Trim();
            if (instruction?.Length > ProjectAiConfigConst.EXTRA_INSTRUCTION_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Chỉ dẫn thêm tối đa {ProjectAiConfigConst.EXTRA_INSTRUCTION_MAX_LENGTH} ký tự");
            }
            var pageRule = String.IsNullOrWhiteSpace(pageRuleJson) ? null : pageRuleJson.Trim();
            if (pageRule?.Length > ProjectAiConfigConst.PAGE_RULE_JSON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Cách chọn trang tối đa {ProjectAiConfigConst.PAGE_RULE_JSON_MAX_LENGTH} ký tự");
            }
            ProjectAiConfigDomainService.ParsePageRule(pageRule);

            AiMode = aiMode;
            PrimaryModelId = primaryModelId;
            FallbackModelId = fallbackModelId;
            PromptTemplateId = promptTemplateId;
            ParamsOverrideJson = paramsOverride;
            ExtraInstruction = instruction;
            PageRuleJson = pageRule;
            ParallelLimit = parallelLimit;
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
