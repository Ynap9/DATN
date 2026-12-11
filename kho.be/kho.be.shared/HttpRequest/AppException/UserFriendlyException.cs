using kho.be.shared.HttpRequest.AppException;
using kho.be.shared.HttpRequest.Error;

namespace kho.be.shared.HttpRequest.Exception
{
    public class UserFriendlyException : BaseException
    {
        public UserFriendlyException(int errorCode) : base(errorCode)
        {
        }

        public UserFriendlyException(int errorCode, string? messsage) : base(errorCode, messsage)
        {
        }

        public UserFriendlyException(int errorCode, System.Exception innerException) : base(errorCode, innerException)
        {
        }

        public override string Message => string.IsNullOrWhiteSpace(MessageLocalize) ? ErrorMessages.GetMessage(ErrorCode) : MessageLocalize;
    }
}
