using kho.be.shared.Constants.Search;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace kho.be.shared.Utils
{
    public static class VietnameseTextUtils
    {
        private static readonly Regex WordRegex = new(SearchIndexConst.WORD_PATTERN, RegexOptions.Compiled);
        private static readonly Regex SyllableRegex = new(SearchIndexConst.SYLLABLE_PATTERN, RegexOptions.Compiled);

        // Lớp chữ nhận dạng sai tới mức không còn là tiếng Việt; chữ chỉ sai dấu thì không tính là hỏng
        public static bool IsBroken(string text)
        {
            var words = WordRegex.Matches(text).Select(match => match.Value).ToList();
            var longWords = words.Where(word => word.Length > 1).ToList();
            if (longWords.Count < SearchIndexConst.BROKEN_MIN_WORDS)
            {
                return false;
            }
            var singleLetterRatio = (double)(words.Count - longWords.Count) / words.Count;
            var syllableRatio = (double)longWords.Count(word => SyllableRegex.IsMatch(RemoveAccents(word))) / longWords.Count;
            return syllableRatio < SearchIndexConst.BROKEN_SYLLABLE_RATIO && singleLetterRatio >= SearchIndexConst.BROKEN_SINGLE_LETTER_RATIO;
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
    }
}
