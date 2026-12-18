using kho.be.shared.Constants.Category;

namespace kho.be.shared.Utils
{
    // Đổi ngày âm lịch Việt Nam sang dương lịch theo thuật toán Hồ Ngọc Đức (điểm sóc và trung khí tính theo múi giờ +7)
    public static class LunarCalendarUtils
    {
        // Ngày dương của ngày âm day/month năm âm lunarYear (năm âm bắt đầu từ Tết rơi vào năm dương cùng số); null khi ngày âm không tồn tại
        public static DateTime? LunarToSolar(int day, int month, int lunarYear, bool isLeap = false)
        {
            if (day < 1 || day > HolidayConst.LUNAR_MAX_DAY || month < 1 || month > HolidayConst.LUNAR_MONTHS_PER_YEAR)
            {
                return null;
            }
            int a11, b11;
            if (month < HolidayConst.LUNAR_MONTH_11)
            {
                a11 = GetLunarMonth11(lunarYear - 1);
                b11 = GetLunarMonth11(lunarYear);
            }
            else
            {
                a11 = GetLunarMonth11(lunarYear);
                b11 = GetLunarMonth11(lunarYear + 1);
            }
            var k = (int)Math.Floor(0.5 + (a11 - HolidayConst.LUNAR_NEW_MOON_EPOCH_JD) / HolidayConst.LUNAR_SYNODIC_MONTH);
            var offset = month - HolidayConst.LUNAR_MONTH_11;
            if (offset < 0)
            {
                offset += HolidayConst.LUNAR_MONTHS_PER_YEAR;
            }
            // Năm âm 13 tháng: tháng nhuận là tháng đầu tiên không có trung khí, các tháng từ đó trở đi lùi thêm một
            if (b11 - a11 > HolidayConst.LUNAR_LEAP_YEAR_MIN_DAYS)
            {
                var leapOffset = GetLeapMonthOffset(a11);
                var leapMonth = leapOffset - 2;
                if (leapMonth < 0)
                {
                    leapMonth += HolidayConst.LUNAR_MONTHS_PER_YEAR;
                }
                if (isLeap && month != leapMonth)
                {
                    return null;
                }
                if (isLeap || offset >= leapOffset)
                {
                    offset += 1;
                }
            }
            else if (isLeap)
            {
                return null;
            }
            var monthStart = GetNewMoonDay(k + offset);
            if (day > GetNewMoonDay(k + offset + 1) - monthStart)
            {
                return null;
            }
            return JulianDayToDate(monthStart + day - 1);
        }

        private static int DateToJulianDay(int day, int month, int year)
        {
            var a = (14 - month) / 12;
            var y = year + 4800 - a;
            var m = month + 12 * a - 3;
            return day + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - HolidayConst.JULIAN_GREGORIAN_OFFSET;
        }

        private static DateTime JulianDayToDate(int julianDay)
        {
            var a = julianDay + HolidayConst.JULIAN_GREGORIAN_OFFSET - 1;
            var b = (4 * a + 3) / 146097;
            var c = a - b * 146097 / 4;
            var d = (4 * c + 3) / 1461;
            var e = c - 1461 * d / 4;
            var m = (5 * e + 2) / 153;
            var day = e - (153 * m + 2) / 5 + 1;
            var month = m + 3 - 12 * (m / 10);
            var year = b * 100 + d - 4800 + m / 10;
            return new DateTime(year, month, day);
        }

        // Thời điểm sóc thứ k tính từ mốc 1900, theo ngày Julian giờ quốc tế (hệ số của công thức thiên văn Meeus)
        private static double NewMoon(int k)
        {
            var t = k / 1236.85;
            var t2 = t * t;
            var t3 = t2 * t;
            var dr = Math.PI / 180;
            var jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * t2 - 0.000000155 * t3;
            jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * t - 0.009173 * t2) * dr);
            var m = 359.2242 + 29.10535608 * k - 0.0000333 * t2 - 0.00000347 * t3;
            var mpr = 306.0253 + 385.81691806 * k + 0.0107306 * t2 + 0.00001236 * t3;
            var f = 21.2964 + 390.67050646 * k - 0.0016528 * t2 - 0.00000239 * t3;
            var c1 = (0.1734 - 0.000393 * t) * Math.Sin(m * dr) + 0.0021 * Math.Sin(2 * dr * m);
            c1 = c1 - 0.4068 * Math.Sin(mpr * dr) + 0.0161 * Math.Sin(dr * 2 * mpr);
            c1 = c1 - 0.0004 * Math.Sin(dr * 3 * mpr);
            c1 = c1 + 0.0104 * Math.Sin(dr * 2 * f) - 0.0051 * Math.Sin(dr * (m + mpr));
            c1 = c1 - 0.0074 * Math.Sin(dr * (m - mpr)) + 0.0004 * Math.Sin(dr * (2 * f + m));
            c1 = c1 - 0.0004 * Math.Sin(dr * (2 * f - m)) - 0.0006 * Math.Sin(dr * (2 * f + mpr));
            c1 = c1 + 0.0010 * Math.Sin(dr * (2 * f - mpr)) + 0.0005 * Math.Sin(dr * (2 * mpr + m));
            var deltaT = t < -11
                ? 0.001 + 0.000839 * t + 0.0002261 * t2 - 0.00000845 * t3 - 0.000000081 * t * t3
                : -0.000278 + 0.000265 * t + 0.000262 * t2;
            return jd1 + c1 - deltaT;
        }

        // Ngày (số Julian) chứa điểm sóc thứ k theo giờ Việt Nam
        private static int GetNewMoonDay(int k)
        {
            return (int)Math.Floor(NewMoon(k) + 0.5 + HolidayConst.LUNAR_TIME_ZONE / 24);
        }

        // Cung kinh độ mặt trời (0–11, mỗi cung 30 độ) lúc đầu ngày Julian theo giờ Việt Nam
        private static int GetSunLongitudeSector(int julianDay)
        {
            var t = (julianDay - 0.5 - HolidayConst.LUNAR_TIME_ZONE / 24 - HolidayConst.JULIAN_J2000) / HolidayConst.JULIAN_DAYS_PER_CENTURY;
            var t2 = t * t;
            var dr = Math.PI / 180;
            var m = 357.52910 + 35999.05030 * t - 0.0001559 * t2 - 0.00000048 * t * t2;
            var l0 = 280.46645 + 36000.76983 * t + 0.0003032 * t2;
            var dl = (1.914600 - 0.004817 * t - 0.000014 * t2) * Math.Sin(dr * m);
            dl += (0.019993 - 0.000101 * t) * Math.Sin(dr * 2 * m) + 0.000290 * Math.Sin(dr * 3 * m);
            var l = (l0 + dl) * dr;
            l -= Math.PI * 2 * Math.Floor(l / (Math.PI * 2));
            return (int)Math.Floor(l / Math.PI * 6);
        }

        // Ngày bắt đầu tháng 11 âm (tháng chứa Đông chí) của năm dương year
        private static int GetLunarMonth11(int year)
        {
            var offset = DateToJulianDay(31, 12, year) - HolidayConst.LUNAR_MONTH11_EPOCH_JD;
            var k = (int)Math.Floor(offset / HolidayConst.LUNAR_SYNODIC_MONTH);
            var newMoonDay = GetNewMoonDay(k);
            if (GetSunLongitudeSector(newMoonDay) >= HolidayConst.LUNAR_WINTER_SOLSTICE_SECTOR)
            {
                newMoonDay = GetNewMoonDay(k - 1);
            }
            return newMoonDay;
        }

        // Vị trí tháng nhuận tính từ tháng 11 âm a11: tháng đầu tiên mà kinh độ mặt trời không đổi cung
        private static int GetLeapMonthOffset(int a11)
        {
            var k = (int)Math.Floor((a11 - HolidayConst.LUNAR_NEW_MOON_EPOCH_JD) / HolidayConst.LUNAR_SYNODIC_MONTH + 0.5);
            var i = 1;
            var arc = GetSunLongitudeSector(GetNewMoonDay(k + i));
            int last;
            do
            {
                last = arc;
                i++;
                arc = GetSunLongitudeSector(GetNewMoonDay(k + i));
            } while (arc != last && i < HolidayConst.LUNAR_MAX_MONTHS_SCAN);
            return i - 1;
        }
    }
}
