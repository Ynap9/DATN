using kho.be.shared.Utils;

namespace kho.be.tests.Shared
{
    public class LunarCalendarUtilsTests
    {
        [Theory]
        [InlineData(1, 1, 2025, "2025-01-29")]
        [InlineData(1, 1, 2026, "2026-02-17")]
        [InlineData(1, 1, 2027, "2027-02-06")]
        [InlineData(10, 3, 2026, "2026-04-26")]
        public void LunarToSolar_ReturnsKnownHolidays(int day, int month, int year, string expected)
        {
            Assert.Equal(DateTime.Parse(expected), LunarCalendarUtils.LunarToSolar(day, month, year));
        }

        [Fact]
        public void LunarToSolar_LeapMonthOnlyInLeapYear()
        {
            Assert.Equal(new DateTime(2025, 7, 25), LunarCalendarUtils.LunarToSolar(1, 6, 2025, isLeap: true));
            Assert.Null(LunarCalendarUtils.LunarToSolar(1, 6, 2026, isLeap: true));
        }
    }
}
