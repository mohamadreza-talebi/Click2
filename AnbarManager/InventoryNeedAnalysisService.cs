using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace AnbarManager
{
    // ════════════════════════════════════════════════════════
    //  سرویسِ تحلیلِ «نیاز انبار»
    //  بر پایهٔ سابقهٔ فروش هر کالا و رفتارِ خریدِ مشتری‌ها، مصرفِ تقریبی،
    //  فوریت و امتیازِ اهمیت را محاسبه می‌کند. منطق کاملاً جدا از فرم است.
    //  پارامترها در بالای کلاس قابل تنظیم‌اند (بدون هاردکدِ پراکنده).
    // ════════════════════════════════════════════════════════
    public static class InventoryNeedAnalysisService
    {
        // ── پارامترهای قابل تنظیم ────────────────────────────
        public  const int    LeadDays               = 30;   // حداقل هشدارِ زودتر (روز)
        public  const double CoverDays              = 60;   // افقِ پوششِ سفارشِ پیشنهادی (روز)
        private const double WatchDays              = 60;   // مرز «تحت نظر»
        private const double UrgentDays             = 10;   // مرز «فوری»
        private const int    MinPurchasesForCadence = 2;    // برای تشخیصِ الگوی مصرف، حداقل ۲ خرید لازم است
        private const double ActiveOverdueFactor    = 2.5;  // اگر مشتری بیش از ۲٫۵ چرخه عقب باشد، غیرفعال است
        private const double ActiveMinWindowDays    = 90;   // کفِ پنجرهٔ «فعال بودن» مشتری (روز)
        private const double InactiveItemDays       = 548;  // ~۱۸ ماه: کالای راکد دیگر بحرانی/نیازمند نیست
        private const double OutlierCapFactor       = 3.0;  // محدودکردنِ سفارشِ پرت: هر خرید حداکثر «میانه × این ضریب» شمرده می‌شود

        private static readonly PersianCalendar Pc = new();

        // فقط فروشِ «N ماهِ اخیر» (پویا، از تاریخِ امروز به عقب) تحلیل می‌شود — قابل تنظیم.
        private const int RecentMonths = 6;

        // ════════════════════════════════════════════════════
        //  تحلیلِ کامل → فهرستِ مرتب‌شدهٔ کالاهای نیازمند
        // ════════════════════════════════════════════════════
        public static async Task<List<InventoryNeedResultDto>> AnalyzeAsync(CancellationToken ct = default)
        {
            var sales = await LoadSalesAsync(ct);
            if (sales.Count == 0) return new List<InventoryNeedResultDto>();

            // موجودیِ فعلیِ کالاها
            var stockMap = await DatabaseHelper.GetMojodiMapAsync(
                sales.Select(s => s.NamKala), ct);
            if (ct.IsCancellationRequested) return new List<InventoryNeedResultDto>();

            var today   = DateTime.Now.Date;
            var results = new List<InventoryNeedResultDto>();

            // طولِ پنجرهٔ تحلیل = همان ۶ ماهِ اخیر (از امروز به عقب)؛ مبنایِ محاسبهٔ مصرف.
            double windowDays = (today - today.AddMonths(-RecentMonths)).TotalDays;
            if (windowDays < 1) windowDays = 1;

            // گروه‌بندی بر اساس کالا (KodKala؛ اگر خالی بود NamKala)
            foreach (var kgrp in sales.GroupBy(s =>
                         string.IsNullOrWhiteSpace(s.KodKala) ? "NAM::" + s.NamKala : "KOD::" + s.KodKala))
            {
                var rows  = kgrp.ToList();
                var first = rows[0];
                var dto   = new InventoryNeedResultDto
                {
                    KodKala  = first.KodKala,
                    NamKala  = first.NamKala,
                    GrohAsli = first.GrohAsli,
                    GrohFari = first.GrohFari,
                };

                double  kalaDaily       = 0;   // مجموعِ مصرفِ روزانهٔ مشتری‌هایِ «فعال»
                int     activeCustomers = 0;
                double  totalQty        = 0;
                var     allDates        = new List<DateTime>();
                var     lastSaleAll     = DateTime.MinValue;
                decimal sumFi           = 0; int fiCount = 0;

                // ── تحلیل به‌ازای هر مشتری ──────────────────────
                foreach (var cgrp in rows.GroupBy(r => r.CustomerName))
                {
                    // هر «فاکتورِ متمایز» = یک رویدادِ خرید (تعدادها جمع می‌شوند)
                    var events = cgrp
                        .GroupBy(r => r.Invoice + "|" + r.DateRaw)
                        .Select(g => new
                        {
                            Date    = g.First().Date,
                            DateRaw = g.First().DateRaw,
                            Qty     = g.Sum(x => x.Qty),
                            Fi      = g.Average(x => x.Fi),
                        })
                        .Where(e => e.Date != DateTime.MinValue)
                        .OrderBy(e => e.Date)
                        .ToList();
                    if (events.Count == 0) continue;

                    int    buyCount   = events.Count;
                    double custQtySum = events.Sum(e => e.Qty);
                    double avgQty     = custQtySum / buyCount;
                    var    custLast   = events[buyCount - 1];
                    double daysSince  = (today - custLast.Date).TotalDays;

                    // میانگینِ فاصلهٔ خرید (اطلاعاتی + تعیینِ «فعال بودنِ» مشتری)
                    double avgInterval = 0;
                    {
                        double tot = 0; int n = 0;
                        for (int i = 1; i < buyCount; i++)
                        {
                            double gap = (events[i].Date - events[i - 1].Date).TotalDays;
                            if (gap > 0) { tot += gap; n++; }
                        }
                        avgInterval = n > 0 ? tot / n : 0;
                    }

                    // مصرف فقط برای مشتریِ «تکراری» (≥۲ خرید) و «فعال» محاسبه می‌شود؛
                    // تک‌خرید مصرفِ جعلی/قطعی نمی‌سازد.
                    // برای اینکه یک سفارشِ بزرگِ تک‌مرحله‌ای به «نیازِ قطعی» تبدیل نشود:
                    //   ۱) تعدادها نخست از حدِ پرت (outlier) محدود می‌شوند،
                    //   ۲) سپس بر کلِ پنجرهٔ ۶ ماهه تقسیم می‌شوند (نه بر فاصلهٔ دو خرید)
                    //      تا مصرف، واقع‌بینانه و محافظه‌کارانه بماند.
                    double cadenceDaily = 0;
                    bool   isActive     = false;
                    if (buyCount >= MinPurchasesForCadence)
                    {
                        double cappedSum = SumWithOutlierCap(events.Select(e => e.Qty));
                        cadenceDaily = cappedSum / windowDays;

                        double activeWindow = avgInterval >= 1
                            ? Math.Max(ActiveMinWindowDays, avgInterval * ActiveOverdueFactor)
                            : ActiveMinWindowDays;
                        isActive = daysSince <= activeWindow;
                    }
                    double contributedDaily = isActive ? cadenceDaily : 0;

                    if (contributedDaily > 0) { kalaDaily += contributedDaily; activeCustomers++; }
                    totalQty += custQtySum;
                    foreach (var e in events) allDates.Add(e.Date);
                    if (custLast.Date > lastSaleAll) lastSaleAll = custLast.Date;
                    sumFi += (decimal)events.Average(e => e.Fi); fiCount++;

                    dto.CustomerDetails.Add(new CustomerDemandDetailDto
                    {
                        CustomerName       = cgrp.Key,
                        BuyCount           = buyCount,
                        LastBuyDate        = custLast.DateRaw,
                        AvgIntervalDays    = Math.Round(avgInterval, 1),
                        AvgQty             = Math.Round(avgQty, 2),
                        MonthlyConsumption = Math.Round(contributedDaily * 30, 2),  // ۰ برای تک‌خرید/غیرفعال
                        DailyConsumption   = Math.Round(contributedDaily, 3),
                        LastFi             = (decimal)custLast.Fi,
                        AvgFi              = (decimal)cgrp.Average(x => x.Fi),
                    });
                }

                dto.CustomerDetails = dto.CustomerDetails
                    .OrderByDescending(c => c.MonthlyConsumption)
                    .ThenByDescending(c => c.BuyCount).ToList();

                dto.CustomerCount       = dto.CustomerDetails.Count;
                dto.ActiveCustomerCount = activeCustomers;
                dto.TotalSalesQty       = Math.Round(totalQty, 2);
                dto.DailyConsumption    = Math.Round(kalaDaily, 3);
                dto.MonthlyConsumption  = Math.Round(kalaDaily * 30, 2);
                dto.LastSaleDate        = lastSaleAll == DateTime.MinValue ? "" : ToJalali(lastSaleAll);
                dto.AvgFi               = fiCount > 0 ? sumFi / fiCount : 0;

                double daysSinceItemLast = lastSaleAll == DateTime.MinValue
                    ? double.MaxValue : (today - lastSaleAll).TotalDays;

                // میانگینِ فاصلهٔ فروشِ کلیِ کالا (اطلاعاتی)
                allDates.Sort();
                if (allDates.Count >= 2)
                {
                    double tot = 0; int n = 0;
                    for (int i = 1; i < allDates.Count; i++)
                    {
                        double d = (allDates[i] - allDates[i - 1]).TotalDays;
                        if (d > 0) { tot += d; n++; }
                    }
                    dto.AvgSaleIntervalDays = n > 0 ? Math.Round(tot / n, 1) : 0;
                }

                // موجودی فعلی
                stockMap.TryGetValue(dto.NamKala, out decimal stock);
                dto.CurrentStock = stock;
                dto.DaysOfStock  = kalaDaily > 0
                    ? Math.Round((double)stock / kalaDaily, 1)
                    : (stock > 0 ? 99999 : 0);

                // آیا تقاضای جاری وجود دارد؟ (مصرفِ تکرارشونده>۰ و کالا راکد نیست)
                bool hasDemand = kalaDaily > 0 && daysSinceItemLast <= InactiveItemDays;

                if (hasDemand)
                {
                    double suggest = kalaDaily * CoverDays - (double)stock;
                    dto.SuggestedOrderQty = suggest > 0 ? Math.Ceiling(suggest) : 0;

                    double orderInDays = dto.DaysOfStock - LeadDays;
                    if (orderInDays < 0) orderInDays = 0;
                    if (orderInDays > 3650) orderInDays = 3650;
                    dto.SuggestedOrderDate = ToJalali(today.AddDays(orderInDays));
                }
                else
                {
                    dto.SuggestedOrderQty  = 0;
                    dto.SuggestedOrderDate = "";
                }

                (dto.UrgencyStatus, dto.UrgencyRank) =
                    Urgency(kalaDaily, (double)stock, dto.DaysOfStock, daysSinceItemLast);
                dto.ImportanceScore = Math.Round(Importance(dto, today, lastSaleAll), 2);

                results.Add(dto);
            }

            // مهم‌ترین‌ها بالا: ابتدا فوریت، سپس امتیازِ اهمیت
            return results
                .OrderByDescending(r => r.UrgencyRank)
                .ThenByDescending(r => r.ImportanceScore)
                .ToList();
        }

        // ════════════════════════════════════════════════════
        //  وضعیتِ فوریت
        // ════════════════════════════════════════════════════
        private static (string Text, int Rank) Urgency(
            double daily, double stock, double daysOfStock, double daysSinceLast)
        {
            if (daily <= 0)                       return ("فعلاً بدون نیاز", 0); // تقاضای تکرارشونده ندارد
            if (daysSinceLast > InactiveItemDays) return ("فعلاً بدون نیاز", 0); // راکد (>~۱۸ ماه بی‌فروش)
            if (stock <= 0)                       return ("بحرانی", 4);
            if (daysOfStock <= UrgentDays)        return ("فوری", 3);
            if (daysOfStock <= LeadDays)          return ("نیازمند سفارش", 2);
            if (daysOfStock <= WatchDays)         return ("تحت نظر", 1);
            return ("فعلاً بدون نیاز", 0);
        }

        // ════════════════════════════════════════════════════
        //  امتیازِ اهمیت (هرچه بیشتر، کالا مهم‌تر)
        //  ترکیبِ: تعداد مشتری، مصرف ماهانه، فاصلهٔ کمتر، آخرین فروشِ نزدیک،
        //          فوریتِ موجودی، و قیمتِ فروشِ بالاتر.
        // ════════════════════════════════════════════════════
        private static double Importance(InventoryNeedResultDto d, DateTime today, DateTime lastSale)
        {
            // کالای بدونِ تقاضای جاری اصلاً امتیاز نمی‌گیرد (ته جدول می‌رود)
            if (d.UrgencyRank == 0 && d.DailyConsumption <= 0) return 0;

            double score = 0;
            score += d.ActiveCustomerCount * 12.0;                // مشتری‌های فعال (نه کلِ خریداران)
            score += d.MonthlyConsumption * 2.0;                  // مصرف ماهانه
            if (d.AvgSaleIntervalDays > 0)                        // فاصلهٔ کمتر → مهم‌تر
                score += 300.0 / d.AvgSaleIntervalDays;
            if (lastSale != DateTime.MinValue)                    // آخرین فروشِ نزدیک‌تر
            {
                double daysSince = Math.Max(0, (today - lastSale).TotalDays);
                score += Math.Max(0, 90 - daysSince) * 0.6;
            }
            score += d.UrgencyRank * 25.0;                        // موجودیِ کم/فوریت
            score += (double)d.AvgFi / 1_000_000.0 * 3.0;         // قیمتِ فروشِ بالاتر (میلیون)
            return score;
        }

        // ════════════════════════════════════════════════════
        //  جمعِ تعدادهای خرید با محدودکردنِ پرت‌ها
        //  هر خرید حداکثر تا «میانه × OutlierCapFactor» شمرده می‌شود تا یک سفارشِ
        //  بسیار بزرگ، مصرف را به‌تنهایی متورم نکند و «نیازِ قطعی» جعل نشود.
        //  (برای محاسبهٔ میانه حداقل ۳ خرید لازم است؛ کمتر از آن بدون تغییر جمع می‌شود.)
        // ════════════════════════════════════════════════════
        private static double SumWithOutlierCap(IEnumerable<double> qtys)
        {
            var arr = qtys.Where(q => q > 0).OrderBy(q => q).ToArray();
            if (arr.Length == 0) return 0;
            if (arr.Length < 3) return arr.Sum();

            double median = (arr.Length % 2 == 1)
                ? arr[arr.Length / 2]
                : (arr[arr.Length / 2 - 1] + arr[arr.Length / 2]) / 2.0;

            double cap = median * OutlierCapFactor;
            double sum = 0;
            foreach (var q in arr) sum += Math.Min(q, cap);
            return sum;
        }

        // ════════════════════════════════════════════════════
        //  بارگذاریِ سطرهای فروش از جدول Forosh (فقط ۶ ماهِ اخیر، پویا از تاریخ امروز)
        // ════════════════════════════════════════════════════
        private static async Task<List<SaleRec>> LoadSalesAsync(CancellationToken ct)
        {
            var list = new List<SaleRec>();
            var cutoff = DateTime.Now.Date.AddMonths(-RecentMonths);   // ۶ ماهِ اخیر
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);

                var parts = new List<string>();
                foreach (var tbl in new[] { "Forosh" })   // فقط دورهٔ جاری؛ سال‌های قبل (ForoshPY) لحاظ نمی‌شود
                {
                    using var chk = new SqlCommand(
                        "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
                    chk.Parameters.AddWithValue("@t", tbl);
                    if (await chk.ExecuteScalarAsync(ct) == null) continue;
                    parts.Add($@"
                        SELECT KodKala, NamKala, GrohAsli, GrohFari, NamTarafHesab,
                               ShomareFactur, TarikhFactor, Meghdad, Fi
                        FROM [{tbl}]");
                }
                if (parts.Count == 0) return list;

                string sql = string.Join("\nUNION ALL\n", parts);
                using var cmd = new SqlCommand(sql, con) { CommandTimeout = 120 };
                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                {
                    if (ct.IsCancellationRequested) break;
                    var nam = rdr["NamKala"]?.ToString()?.Trim() ?? "";
                    var cust = rdr["NamTarafHesab"]?.ToString()?.Trim() ?? "";
                    if (nam.Length == 0 || cust.Length == 0) continue;

                    var dateRaw = rdr["TarikhFactor"]?.ToString()?.Trim() ?? "";
                    var date    = ParseJalali(dateRaw);
                    // فقط ۶ ماهِ اخیر (از امروز به عقب)
                    if (date == DateTime.MinValue || date < cutoff) continue;
                    list.Add(new SaleRec
                    {
                        KodKala      = rdr["KodKala"]?.ToString()?.Trim() ?? "",
                        NamKala      = nam,
                        GrohAsli     = rdr["GrohAsli"]?.ToString()?.Trim() ?? "",
                        GrohFari     = rdr["GrohFari"]?.ToString()?.Trim() ?? "",
                        CustomerName = cust,
                        Invoice      = rdr["ShomareFactur"]?.ToString()?.Trim() ?? "",
                        DateRaw      = dateRaw,
                        Date         = date,
                        Qty          = (double)DatabaseHelper.ParseFlexibleDecimal(rdr["Meghdad"]?.ToString()),
                        Fi           = (double)DatabaseHelper.ParseFlexibleDecimal(rdr["Fi"]?.ToString()),
                    });
                }
            }
            catch { }
            return list;
        }

        // ── تاریخِ شمسی رشته‌ای → DateTime ────────────────────
        private static DateTime ParseJalali(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return DateTime.MinValue;
            var p = ToAsciiDigits(s).Replace("-", "/").Replace(".", "/").Split('/');
            if (p.Length < 3) return DateTime.MinValue;
            if (!int.TryParse(p[0], out int y) ||
                !int.TryParse(p[1], out int m) ||
                !int.TryParse(p[2], out int d)) return DateTime.MinValue;
            if (y < 1300 || y > 1500 || m < 1 || m > 12 || d < 1 || d > 31) return DateTime.MinValue;
            try { return Pc.ToDateTime(y, m, d, 0, 0, 0, 0); }
            catch { return DateTime.MinValue; }
        }

        // ── (سال، ماه، روزِ شمسی) → DateTime با محافظت در برابر خطا ──
        private static DateTime SafeJalaliToDate(int y, int m, int d)
        {
            try { return Pc.ToDateTime(y, m, d, 0, 0, 0, 0); }
            catch { return DateTime.MinValue; }
        }

        // ── DateTime → تاریخِ شمسیِ رشته‌ای ───────────────────
        public static string ToJalali(DateTime dt)
        {
            try { return $"{Pc.GetYear(dt):0000}/{Pc.GetMonth(dt):00}/{Pc.GetDayOfMonth(dt):00}"; }
            catch { return ""; }
        }

        private static string ToAsciiDigits(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (var ch in s)
            {
                if (ch >= '۰' && ch <= '۹')      sb.Append((char)('0' + (ch - '۰')));
                else if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        // رکوردِ خامِ فروش (داخلی)
        private class SaleRec
        {
            public string   KodKala      = "";
            public string   NamKala      = "";
            public string   GrohAsli     = "";
            public string   GrohFari     = "";
            public string   CustomerName = "";
            public string   Invoice      = "";
            public string   DateRaw      = "";
            public DateTime Date;
            public double   Qty;
            public double   Fi;
        }
    }
}
