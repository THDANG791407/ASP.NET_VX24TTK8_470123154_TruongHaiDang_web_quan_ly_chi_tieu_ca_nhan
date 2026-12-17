using System.Globalization;
using QuanLyChiTieu.Models;

namespace QuanLyChiTieu.Helpers
{
    public static class Fmt
    {
        // 1500000 -> "1.500.000 ₫"
        public static string Money(decimal value) =>
            value.ToString("N0", CultureInfo.InvariantCulture).Replace(",", ".") + " ₫";

        public static string Date(DateTime d) =>
            d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        public static string ShortDate(DateTime d) =>
            d.ToString("dd/MM/yy", CultureInfo.InvariantCulture);

        public static string TypeName(CategoryType type) =>
            type == CategoryType.Thu ? "Thu nhập" : "Chi tiêu";

        // Đọc chuỗi "yyyy-MM" thành ngày đầu tháng; không hợp lệ thì lấy tháng hiện tại
        public static DateTime ParseMonth(string? month)
        {
            if (!string.IsNullOrWhiteSpace(month) &&
                DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d))
            {
                return new DateTime(d.Year, d.Month, 1);
            }
            var today = DateTime.Today;
            return new DateTime(today.Year, today.Month, 1);
        }

        public static string MonthValue(DateTime d) =>
            d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    }
}
