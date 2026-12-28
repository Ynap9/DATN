using kho.be.shared.Utils;

namespace kho.be.tests.Shared
{
    public class VietnameseTextUtilsTests
    {
        [Theory]
        // Lớp chữ thật của trang quét bị nhận dạng hỏng
        [InlineData("vU TR9NG rAvr f. fiiSp tpc qu6n triQt s6u sEc, thyc hiQn nghi6m,tfc,. c6 hieu qui c6c chir truong ctraDing, Nhe nudc, nhat le c6c chi th[, nghi quy6t, k6t lufn", true)]
        // Chỉ sai dấu, vẫn tìm được bằng bản bỏ dấu
        [InlineData("Nghiêm tục thực hiện nội dung chỉ đạo của UBND tỉnh tại công văn SỐ 844 ngày 28/12/2020 về chấp hành chính sách trong thực hiện dự án nuôi cấy ngọc trai", false)]
        [InlineData("The parties agree that this contract shall remain in force until both signatures have been withdrawn by written notice", false)]
        [InlineData("x f 6 w", false)]
        [InlineData("", false)]
        public void IsBroken_OnlyMarksUnreadableText(string text, bool expected)
        {
            Assert.Equal(expected, VietnameseTextUtils.IsBroken(text));
        }

        [Theory]
        [InlineData("  Cổ   PHẦN hoá ", "co phan hoa")]
        [InlineData("Đăng ký 412/QĐ-UB", "dang ky 412/qd-ub")]
        // Chữ gõ kiểu dấu rời phải ra cùng một từ
        [InlineData("cô\u0309 phâ\u0300n", "co phan")]
        public void NormalizeKeyword_JoinsWaysOfTypingSameWord(string keyword, string expected)
        {
            Assert.Equal(expected, VietnameseTextUtils.NormalizeKeyword(keyword));
        }
    }
}
