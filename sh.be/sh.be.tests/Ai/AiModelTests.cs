using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Ai
{
    public class AiModelTests
    {
        private const string ValidTemplate = """{"model":"{{model}}","messages":[{"role":"user","content":"{{prompt}}"}],"max_tokens":"{{max_tokens}}"}""";
        private const string ValidMapping = """{"text":"$.choices[0].message.content","inputTokens":"$.usage.prompt_tokens","outputTokens":"$.usage.completion_tokens"}""";

        private static AiModel Create(string protocol = AiProviderConst.PROTOCOL_OPENAI_COMPAT, string code = "gpt-4o", string displayName = "GPT 4o",
            string remoteModelName = "gpt-4o", List<string>? capabilities = null, int? maxOutputTokens = null, string? defaultParamsJson = null,
            string? requestTemplateJson = null, string? responseMappingJson = null)
        {
            return AiModel.Create(1, protocol, code, displayName, remoteModelName, capabilities, maxOutputTokens, defaultParamsJson, requestTemplateJson,
                responseMappingJson, true, "tester", DateTime.Now);
        }

        [Fact]
        public void Create_NormalizesCodeCapabilitiesAndDefaults()
        {
            var model = Create(code: "  GPT-4o ", capabilities: ["json_mode", "VISION", "vision"]);

            Assert.Equal("gpt-4o", model.Code);
            Assert.Equal("VISION,JSON_MODE", model.Capabilities);
            Assert.Equal(AiModelConst.MAX_OUTPUT_TOKENS_DEFAULT, model.MaxOutputTokens);
            Assert.Equal(AiModelConst.DEFAULT_PARAMS_EMPTY_JSON, model.DefaultParamsJson);
            Assert.Null(model.RequestTemplateJson);
        }

        [Theory]
        [InlineData("a")]
        [InlineData("-abc")]
        [InlineData("gpt 4o")]
        public void Create_InvalidCode_Throws(string code)
        {
            Assert.Throws<UserFriendlyException>(() => Create(code: code));
        }

        [Fact]
        public void Create_EmptyCapabilities_IsAllowed()
        {
            Assert.Equal(String.Empty, Create(capabilities: []).Capabilities);
        }

        [Theory]
        [InlineData("", "gpt-4o", 10, "{}", "OCR")]
        [InlineData("GPT", "", 10, "{}", null)]
        [InlineData("GPT", "gpt 4o", 10, "{}", null)]
        [InlineData("GPT", "gpt-4o", 0, "{}", null)]
        [InlineData("GPT", "gpt-4o", 200001, "{}", null)]
        [InlineData("GPT", "gpt-4o", 10, "[1,2]", null)]
        [InlineData("GPT", "gpt-4o", 10, "{bad", null)]
        public void Create_InvalidValues_Throws(string displayName, string remoteModelName, int maxOutputTokens, string defaultParamsJson, string? capability)
        {
            Assert.Throws<UserFriendlyException>(() => Create(displayName: displayName, remoteModelName: remoteModelName, maxOutputTokens: maxOutputTokens,
                defaultParamsJson: defaultParamsJson, capabilities: capability == null ? null : [capability]));
        }

        [Fact]
        public void NonCustomProtocol_WithTemplate_Throws()
        {
            Assert.Throws<UserFriendlyException>(() => Create(requestTemplateJson: ValidTemplate, responseMappingJson: ValidMapping));
        }

        [Fact]
        public void CustomHttp_ValidTemplate_IsSaved()
        {
            var model = Create(protocol: AiProviderConst.PROTOCOL_CUSTOM_HTTP, requestTemplateJson: ValidTemplate, responseMappingJson: ValidMapping);

            Assert.Equal(ValidTemplate, model.RequestTemplateJson);
            Assert.Equal(ValidMapping, model.ResponseMappingJson);
        }

        [Theory]
        [InlineData(null, ValidMapping)]
        [InlineData(ValidTemplate, null)]
        [InlineData("""{"model":"{{model_name}}"}""", ValidMapping)]
        [InlineData("""["{{prompt}}"]""", ValidMapping)]
        [InlineData(ValidTemplate, """{"inputTokens":"$.usage.prompt_tokens"}""")]
        [InlineData(ValidTemplate, """{"text":"$.choices[0].message.content","cost":"$.usage.cost"}""")]
        [InlineData(ValidTemplate, """{"text":"$.choices[?(@.index==0)].message"}""")]
        [InlineData(ValidTemplate, """{"text":"choices[0]"}""")]
        [InlineData(ValidTemplate, """{"text":1}""")]
        public void CustomHttp_InvalidTemplate_Throws(string? requestTemplateJson, string? responseMappingJson)
        {
            Assert.Throws<UserFriendlyException>(() => Create(protocol: AiProviderConst.PROTOCOL_CUSTOM_HTTP, requestTemplateJson: requestTemplateJson,
                responseMappingJson: responseMappingJson));
        }

        [Fact]
        public void Update_ChangesValuesAndKeepsCode()
        {
            var model = Create();

            model.Update(AiProviderConst.PROTOCOL_OPENAI_COMPAT, "GPT mới", "gpt-4.1", [AiModelConst.CAPABILITY_PDF], 8000, """{"temperature":0}""", null, null,
                false, "editor", DateTime.Now);

            Assert.Equal("gpt-4o", model.Code);
            Assert.Equal("GPT mới", model.DisplayName);
            Assert.Equal("PDF", model.Capabilities);
            Assert.False(model.IsActive);
            Assert.Equal("editor", model.ModifiedBy);
        }
    }
}
