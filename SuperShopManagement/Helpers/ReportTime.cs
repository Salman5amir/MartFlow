using System.Globalization;

namespace SuperShopManagement.Helpers
{
    public class ReportRange
    {
        public DateTime FromDate { get; init; }          // shop-local date, inclusive
        public DateTime ToDate { get; init; }            // shop-local date, inclusive
        public DateTime FromUtc { get; init; }
        public DateTime ToUtcExclusive { get; init; }
    }

    // Reports group sales by the SHOP's local day (Bangladesh), not by the server's clock.
    public static class ReportTime
    {
        public static readonly TimeZoneInfo Zone = FindZone();

        private static TimeZoneInfo FindZone()
        {
            foreach (var id in new[] { "Asia/Dhaka", "Bangladesh Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
            }
            return TimeZoneInfo.Local;
        }

        public static DateTime ToShopTime(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        public static DateTime StartOfDayUtc(DateTime shopDate) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(shopDate.Date, DateTimeKind.Unspecified), Zone);

        private static bool TryDate(string s, out DateTime d) =>
            DateTime.TryParseExact(s.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

        // Blank "from" = today. Blank "to" = same as "from". Maximum range: 366 days.
        public static ReportRange? ParseRange(string? from, string? to, out string? error)
        {
            error = null;
            var today = ToShopTime(DateTime.UtcNow).Date;

            var start = today;
            if (!string.IsNullOrWhiteSpace(from) && !TryDate(from, out start))
            {
                error = "The start date is not valid.";
                return null;
            }

            var end = start;
            if (!string.IsNullOrWhiteSpace(to) && !TryDate(to, out end))
            {
                error = "The end date is not valid.";
                return null;
            }

            if (end < start)
            {
                error = "The end date is before the start date.";
                return null;
            }
            if ((end - start).TotalDays > 366)
            {
                error = "Please choose a range of 366 days or less.";
                return null;
            }

            return new ReportRange
            {
                FromDate = start,
                ToDate = end,
                FromUtc = StartOfDayUtc(start),
                ToUtcExclusive = StartOfDayUtc(end.AddDays(1))
            };
        }
    }
}