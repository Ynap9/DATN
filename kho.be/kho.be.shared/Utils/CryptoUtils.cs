using System.Security.Cryptography;
using System.Text;

namespace kho.be.shared.Utils
{
    public static class CryptoUtils
    {
        private static readonly char[] UpperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();
        private static readonly char[] LowerChars = "abcdefghijklmnopqrstuvwxyz".ToCharArray();
        private static readonly char[] DigitChars = "0123456789".ToCharArray();
        private static readonly char[] SpecialChars = "!@#$%^&*()-_=+[]{};:,.<>?/".ToCharArray();
        private static readonly char[] AllChars = [.. UpperChars, .. LowerChars, .. DigitChars, .. SpecialChars];

        // Chuỗi ngẫu nhiên có đủ chữ hoa, chữ thường, số, ký tự đặc biệt để qua luật mật khẩu mặc định của Identity
        public static string GenerateRandomString(int length)
        {
            if (length < 4)
            {
                throw new ArgumentException("Length must be at least 4 to fit all required character types.");
            }

            var result = new StringBuilder();
            result.Append(UpperChars[RandomNumberGenerator.GetInt32(UpperChars.Length)]);
            result.Append(LowerChars[RandomNumberGenerator.GetInt32(LowerChars.Length)]);
            result.Append(DigitChars[RandomNumberGenerator.GetInt32(DigitChars.Length)]);
            result.Append(SpecialChars[RandomNumberGenerator.GetInt32(SpecialChars.Length)]);
            for (var i = result.Length; i < length; i++)
            {
                result.Append(AllChars[RandomNumberGenerator.GetInt32(AllChars.Length)]);
            }

            var chars = result.ToString().ToCharArray();
            RandomNumberGenerator.Shuffle<char>(chars);
            return new string(chars);
        }
    }
}
