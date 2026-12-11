using System.Text.Encodings.Web;
using System.Text.Json;

namespace kho.be.shared.Utils
{
    public static class AuditLogUtils
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public static string? ToJson(object? data)
        {
            return data == null ? null : JsonSerializer.Serialize(data, JsonOptions);
        }
    }
}
