using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public sealed class Revenue_ctrl : AdminList
    {
        protected override IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter)
        {
            var from = Month(filter.From);
            var to = Month(filter.To);
            if (from > to) throw new ArgumentException();
            var orders = db.Orders.Where(o => o.StatusCode == "COMPLETED");
            if (from.HasValue)
            {
                var start = from.Value.AddHours(-7);
                orders = orders.Where(o => o.CreatedAtUtc >= start);
            }
            if (to.HasValue)
            {
                var end = to.Value.AddMonths(1).AddHours(-7);
                orders = orders.Where(o => o.CreatedAtUtc < end);
            }
            return from o in orders
                   let date = o.CreatedAtUtc.AddHours(7)
                   group o by new { date.Year, date.Month } into g
                   select new ManagementRow {
                       Code = g.Key.Year.ToString() + "-" + (g.Key.Month < 10 ? "0" : "") + g.Key.Month.ToString(),
                       Used = g.Count(), Amount = g.Sum(o => o.GrandTotal) ?? 0m
                   };
        }

        protected override bool Monthly => true;

        private static DateTime? Month(string input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            DateTime value;
            if (!DateTime.TryParseExact(input, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out value) || value.Year < 1754 || value.Year > 9998)
                throw new ArgumentException();
            return value;
        }
    }
}
