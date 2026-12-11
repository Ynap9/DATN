using Asp.Versioning;
using kho.be.shared.Constants.Swagger;
using kho.be.shared.Constants.Versioning;

namespace kho.be.api.Swagger
{
    public static class SwaggerDocumentName
    {
        public static string Build(string apiVersionGroupName, string? module)
        {
            return string.Format(SwaggerConstants.DOCUMENT_NAME_FORMAT, apiVersionGroupName, module);
        }

        public static string BuildApiVersionGroupName(ApiVersion apiVersion)
        {
            return apiVersion.ToString(ApiVersionConstants.GROUP_NAME_FORMAT);
        }

        public static bool IsAll(string documentName)
        {
            return documentName.EndsWith(Build(string.Empty, SwaggerConstants.ALL));
        }
    }
}
