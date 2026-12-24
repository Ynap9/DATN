using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.domain.Module.Ai.ProjectConfigs.Entities;
using sh.be.domain.Module.Ai.ProjectConfigs.Services;
using sh.be.domain.Module.Ai.Prompts.Entities;
using sh.be.domain.Module.Ai.Prompts.Services;
using sh.be.domain.Module.Ai.Providers.Entities;
using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Ai
{
    public class AiOcrPromptTests
    {
        private static AiModel CreateModel(string? defaultParamsJson)
        {
            return AiModel.Create(1, AiProviderConst.PROTOCOL_OPENAI_COMPAT, "vintern", "Vintern", "vintern-1b", null, null, defaultParamsJson, null, null, true, "tester", DateTime.Now);
        }

        private static ProjectAiConfig CreateConfig(string? paramsOverrideJson = null, string? extraInstruction = null)
        {
            return ProjectAiConfig.Create(1, 1, ProjectAiConfigConst.AI_MODE_LOCAL, 1, null, null, paramsOverrideJson, extraInstruction, null, ProjectAiConfigConst.PARALLEL_LIMIT_DEFAULT, "tester", DateTime.Now);
        }

        [Fact]
        public void MergeParams_OverrideWinsAndMaxTokensFallsBackToModelLimit()
        {
            var merged = ProjectAiConfigDomainService.MergeParams(CreateModel("""{"temperature":0.1,"top_p":0.9}"""), CreateConfig("""{"temperature":0.3}"""));

            Assert.Equal(0.3, merged["temperature"].GetDouble());
            Assert.Equal(0.9, merged["top_p"].GetDouble());
            Assert.Equal(AiModelConst.MAX_OUTPUT_TOKENS_DEFAULT, merged[AiOcrConst.MAX_TOKENS_PARAM].GetInt32());
        }

        [Fact]
        public void ResolveUsable_MissingModelOrOtherProtocolIsUnavailable()
        {
            Assert.Throws<UserFriendlyException>(() => ProjectAiConfigDomainService.ResolveUsable(ProjectAiConfigConst.AI_MODE_API, null, null));
        }

        [Theory]
        [InlineData(ProjectAiConfigConst.AI_MODE_LOCAL, AiProviderConst.SCOPE_PUBLIC, false)]
        [InlineData(ProjectAiConfigConst.AI_MODE_LOCAL, AiProviderConst.SCOPE_LOCAL, true)]
        [InlineData(ProjectAiConfigConst.AI_MODE_API, AiProviderConst.SCOPE_PUBLIC, true)]
        public void ResolveUsable_LocalModeNeverUsesPublicProvider(string aiMode, string scope, bool isUsable)
        {
            var provider = AiProvider.Create("may-chu", "Máy chủ", AiProviderConst.PROTOCOL_OPENAI_COMPAT, "http://localhost:8001", scope, null, null, null, null, null, null, true, "tester", DateTime.Now);

            var error = Record.Exception(() => ProjectAiConfigDomainService.ResolveUsable(aiMode, CreateModel(null), provider));

            Assert.Equal(isUsable, error == null);
        }

        [Fact]
        public void ParsePageRule_ReadsSelectionAndFieldScopes()
        {
            var rule = ProjectAiConfigDomainService.ParsePageRule("""{"first":3,"last":1,"ranges":["5-7","9"],"skipOver":50,"fields":{"nguoi_ky":"last"}}""");

            Assert.Equal(3, rule.First);
            Assert.Equal(1, rule.Last);
            Assert.Equal(["5-7", "9"], rule.Ranges);
            Assert.Equal(50, rule.SkipOver);
            Assert.Equal(AiOcrConst.SCOPE_LAST, rule.Fields!["nguoi_ky"]);
            Assert.Null(ProjectAiConfigDomainService.ParsePageRule(null).First);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("""{"firsts":3}""")]
        [InlineData("""{"first":0}""")]
        [InlineData("""{"ranges":["7-5"]}""")]
        [InlineData("""{"ranges":["a"]}""")]
        [InlineData("""{"fields":{"nguoi_ky":"giua"}}""")]
        public void ParsePageRule_InvalidRuleNeverFallsBackToAllPages(string json)
        {
            Assert.Throws<UserFriendlyException>(() => ProjectAiConfigDomainService.ParsePageRule(json));
        }

        [Fact]
        public void ComposePerField_OnePromptPerActiveFieldWithExtraInstruction()
        {
            var template = PromptTemplate.Create(1, 1, "Bạn là trợ lý đọc văn bản", "Văn bản hành chính Việt Nam", null, null, "tester", DateTime.Now);
            var field = DocumentField.Create(1, "Số ký hiệu", "so_ky_hieu", "string", null, null, true, false, "so_ky_hieu", true, 1, "tester", DateTime.Now);
            var active = PromptFieldConfig.Create(1, 0, "so_ky_hieu", "Dòng bắt đầu bằng Số:", "125/QĐ-UBND", "NONE", true, 1, true, "tester", DateTime.Now);
            var inactive = PromptFieldConfig.Create(1, 0, "bo_qua", "Tắt", null, "NONE", false, 2, false, "tester", DateTime.Now);

            var composed = PromptTemplateDomainService.ComposePerField(template, [active, inactive], [field], [], "Ưu tiên bản gốc");

            Assert.Equal("Bạn là trợ lý đọc văn bản", composed.SystemPrompt);
            var only = Assert.Single(composed.Fields);
            Assert.Equal("so_ky_hieu", only.OutputKey);
            Assert.True(only.IsRequired);
            Assert.Contains("Văn bản hành chính Việt Nam", only.Prompt);
            Assert.Contains("Ưu tiên bản gốc", only.Prompt);
            Assert.Contains("Dòng bắt đầu bằng Số:", only.Prompt);
            Assert.Contains("Ví dụ: 125/QĐ-UBND", only.Prompt);
            Assert.Contains("đúng một khoá \"so_ky_hieu\"", only.Prompt);
            Assert.DoesNotContain("giá trị\"}", only.Prompt);
        }
    }
}
