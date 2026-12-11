namespace kho.be.shared.HttpRequest.AppException
{
    public class BaseException : System.Exception
    {
        public readonly int ErrorCode;
        // Câu trả người dùng; có thì dùng thay câu mặc định của ErrorCode
        public readonly string? MessageLocalize;

        public BaseException(int errorCode) : base()
        {
            ErrorCode = errorCode;
        }

        public BaseException(int errorCode, string? messageLocalize) : base()
        {
            ErrorCode = errorCode;
            MessageLocalize = messageLocalize;
        }

        // Giữ lỗi gốc ở InnerException để nơi phân loại lỗi (vd. TransientErrorCodes) vẫn đọc được, câu trả người dùng không đổi
        public BaseException(int errorCode, System.Exception innerException) : base(null, innerException)
        {
            ErrorCode = errorCode;
        }
    }
}
