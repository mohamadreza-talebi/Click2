using System.Collections.Generic;

namespace AnbarManager
{
    // ════════════════════════════════════════════════════════
    //  مدل‌های خروجیِ تحلیلِ «نیاز انبار»
    //  (قابل توسعه — افزودن فیلد جدید این مدل‌ها را نمی‌شکند)
    // ════════════════════════════════════════════════════════

    /// <summary>جزئیاتِ تقاضای یک مشتری برای یک کالا.</summary>
    public class CustomerDemandDetailDto
    {
        public string  CustomerName        { get; set; } = "";
        public int     BuyCount            { get; set; }          // تعداد دفعات خرید این کالا
        public string  LastBuyDate         { get; set; } = "";    // آخرین تاریخ خرید (شمسی)
        public double  AvgIntervalDays     { get; set; }          // میانگین فاصلهٔ خرید (روز)
        public double  AvgQty              { get; set; }          // میانگین تعداد در هر خرید
        public double  MonthlyConsumption  { get; set; }          // مصرف تقریبی ماهانه
        public double  DailyConsumption    { get; set; }          // مصرف تقریبی روزانه
        public decimal LastFi              { get; set; }          // آخرین فی فروش
        public decimal AvgFi               { get; set; }          // میانگین فی فروش
    }

    /// <summary>نتیجهٔ تحلیلِ نیازِ سفارش برای یک کالا.</summary>
    public class InventoryNeedResultDto
    {
        public string  KodKala            { get; set; } = "";
        public string  NamKala            { get; set; } = "";
        public string  GrohAsli           { get; set; } = "";    // گروه اصلی
        public string  GrohFari           { get; set; } = "";    // گروه فرعی

        public int     CustomerCount      { get; set; }          // تعداد کلِ مشتری‌های خریدار
        public int     ActiveCustomerCount{ get; set; }          // مشتری‌های دارای تقاضای جاری (الگودار و فعال)
        public double  TotalSalesQty      { get; set; }          // تعداد کل فروش
        public string  LastSaleDate       { get; set; } = "";    // آخرین تاریخ فروش (شمسی)
        public double  AvgSaleIntervalDays{ get; set; }          // میانگین فاصلهٔ فروش (روز)

        public double  DailyConsumption   { get; set; }          // مصرف تقریبی روزانه (مجموع مشتری‌ها)
        public double  MonthlyConsumption { get; set; }          // مصرف تقریبی ماهانه

        public decimal CurrentStock       { get; set; }          // موجودی فعلی (از جدول anbar)
        public double  DaysOfStock        { get; set; }          // چند روز دیگر موجودی کفایت می‌کند

        public double  SuggestedOrderQty  { get; set; }          // مقدار پیشنهادی سفارش
        public string  SuggestedOrderDate { get; set; } = "";    // تاریخ پیشنهادی سفارش (شمسی)
        public string  UrgencyStatus      { get; set; } = "";    // بحرانی / فوری / نیازمند سفارش / تحت نظر / فعلاً بدون نیاز
        public int     UrgencyRank        { get; set; }          // برای مرتب‌سازی/فیلتر (۰=بدون نیاز ... ۴=بحرانی)
        public double  ImportanceScore    { get; set; }          // امتیاز اهمیت (هرچه بیشتر، بالاتر)

        public decimal AvgFi              { get; set; }           // میانگین فی فروش کالا

        /// <summary>جزئیاتِ مشتری‌ها برای پنل پایین.</summary>
        public List<CustomerDemandDetailDto> CustomerDetails { get; set; } = new();
    }
}
