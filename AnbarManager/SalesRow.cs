namespace AnbarManager
{
    /// <summary>
    /// یک ردیف از جداول فروش، خرید، برگشت از فروش، برگشت از خرید
    /// </summary>
    public class SalesRow
    {
        public string?  ShomareFactur  { get; set; }  // شماره فاكتور
        public string?  TarikhFactor   { get; set; }  // تاريخ فاكتور
        public string?  NamTarafHesab  { get; set; }  // نام طرف حساب
        public string?  GrohAsli       { get; set; }  // گروه اصلی
        public string?  GrohFari       { get; set; }  // گروه فرعی
        public string?  KodKala        { get; set; }  // کد کالا
        public string?  NamKala        { get; set; }  // نام كالا
        public decimal? Meghdad        { get; set; }  // مقدار
        public decimal? Fi             { get; set; }  // فی
        public decimal? JamHarSatr     { get; set; }  // جمع هر سطر

        /// <summary>کلید ترکیبی برای تشخیص تکراری بودن</summary>
        public string CompositeKey =>
            $"{ShomareFactur}|{KodKala}|{Meghdad}|{Fi}";
    }
}
