using System.Net.Http;

namespace sh.be.shared.HttpRequest.Error
{
    // Lỗi bên thứ 3 chỉ là tạm thời, chạy lại sau ít phút có thể qua: SQL deadlock / hết giờ chờ khoá, HTTP 429 / 5xx (gồm Google, S3 / MinIO),
    // mất mạng / hết giờ chờ, mất kết nối Redis
    public static class TransientErrorCodes
    {
        public static readonly int[] SqlNumbers = [ExternalErrorCodes.SqlDeadlock, ExternalErrorCodes.SqlLockTimeout];

        private const string SqlExceptionType = "Microsoft.Data.SqlClient.SqlException";
        private const string SqlNumberProperty = "Number";
        private const string GoogleApiExceptionType = "Google.GoogleApiException";
        private const string GoogleStatusProperty = "HttpStatusCode";
        private const string S3ExceptionType = "Amazon.S3.AmazonS3Exception";
        private const string S3StatusProperty = "StatusCode";
        private const string RedisConnectionExceptionType = "StackExchange.Redis.RedisConnectionException";

        public static bool IsTransientHttpStatus(int statusCode)
        {
            return statusCode == ExternalErrorCodes.HttpTooManyRequests || statusCode >= ExternalErrorCodes.HttpServerError;
        }

        public static bool IsTransient(System.Exception ex)
        {
            for (var current = ex; current != null; current = current.InnerException)
            {
                if (current is HttpRequestException { StatusCode: { } statusCode } && IsTransientHttpStatus((int)statusCode))
                {
                    return true;
                }
                // Không có mã HTTP là chưa tới được máy chủ (mất mạng, DNS); TimeoutException nằm trong lỗi hết giờ của HttpClient / Google SDK
                if (current is HttpRequestException { StatusCode: null } or TimeoutException)
                {
                    return true;
                }

                // sh.be.shared không tham chiếu SqlClient / Google / AWS nên đọc mã lỗi theo tên kiểu và tên thuộc tính
                var typeName = current.GetType().FullName;
                if (typeName == SqlExceptionType && ReadIntProperty(current, SqlNumberProperty) is { } number && SqlNumbers.Contains(number))
                {
                    return true;
                }
                if (typeName == GoogleApiExceptionType && ReadIntProperty(current, GoogleStatusProperty) is { } status && IsTransientHttpStatus(status))
                {
                    return true;
                }
                if (typeName == S3ExceptionType && ReadIntProperty(current, S3StatusProperty) is { } s3Status && IsTransientHttpStatus(s3Status))
                {
                    return true;
                }
                // Mất kết nối Redis: multiplexer tự nối lại ở nền nên chạy lại sau ít phút có thể qua (Redis hết giờ là RedisTimeoutException, đã là TimeoutException)
                if (typeName == RedisConnectionExceptionType)
                {
                    return true;
                }
            }
            return false;
        }

        private static int? ReadIntProperty(System.Exception ex, string propertyName)
        {
            return ex.GetType().GetProperty(propertyName)?.GetValue(ex) is { } value ? Convert.ToInt32(value) : null;
        }
    }
}
