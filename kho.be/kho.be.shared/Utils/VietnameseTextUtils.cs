using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace kho.be.shared.Utils
{
    public static partial class VietnameseTextUtils
    {
        // Ngưỡng đo trên 160 trang quét thật: trang hỏng có 30–59% từ đúng âm tiết và từ 17% chữ cái đứng lẻ. Xét cả hai để không loại
        // trang tiếng nước ngoài (ít âm tiết đúng nhưng cũng ít chữ cái đứng lẻ)
        private const double BROKEN_SYLLABLE_RATIO = 0.6;
        private const double BROKEN_SINGLE_LETTER_RATIO = 0.15;
        // Ít từ quá thì tỷ lệ không có nghĩa
        private const int MIN_WORDS_TO_JUDGE = 10;

        // Lớp chữ nhận dạng sai tới mức không còn là tiếng Việt; chữ chỉ sai dấu thì không tính là hỏng
        public static bool IsBroken(string text)
        {
            var words = WordRegex().Matches(text).Select(match => match.Value).ToList();
            var longWords = words.Where(word => word.Length > 1).ToList();
            if (longWords.Count < MIN_WORDS_TO_JUDGE)
            {
                return false;
            }
            var singleLetterRatio = (double)(words.Count - longWords.Count) / words.Count;
            var syllableRatio = (double)longWords.Count(word => SyllableRegex().IsMatch(RemoveAccents(word))) / longWords.Count;
            return syllableRatio < BROKEN_SYLLABLE_RATIO && singleLetterRatio >= BROKEN_SINGLE_LETTER_RATIO;
        }

        // Chữ thường, bỏ dấu, gộp khoảng trắng, để các cách gõ của cùng một từ thành một
        public static string NormalizeKeyword(string keyword)
        {
            return RemoveAccents(CollapseSpaces(keyword)).Normalize(NormalizationForm.FormC);
        }

        public static string CollapseSpaces(string text)
        {
            return String.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        private static string RemoveAccents(string word)
        {
            var letters = word.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD)
                .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark);
            return String.Concat(letters);
        }

        [GeneratedRegex(@"\p{L}[\p{L}\p{M}]*")]
        private static partial Regex WordRegex();

        // Phụ âm đầu + vần + phụ âm cuối của một âm tiết tiếng Việt đã bỏ dấu
        [GeneratedRegex("^(ngh?|ch|gh|gi|kh|nh|ph|qu|th|tr|[bcdghklmnpqrstvx])?"
            + "(uye|uya|oai|oay|oeo|uay|uoi|uou|ieu|yeu|uyu|ai|ao|au|ay|eo|eu|ia|ie|iu|oa|oe|oi|oo|ua|ue|ui|uo|uu|uy|ye|a|e|i|o|u|y)"
            + "(ch|ng|nh|c|m|n|p|t)?$")]
        private static partial Regex SyllableRegex();
    }
}
