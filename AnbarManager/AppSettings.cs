using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnbarManager
{
    /// <summary>تعریف یک ستون: نام در دیتابیس، هدر اکسل، نوع داده، و آیا کلید تشخیص تکراری است</summary>
    public class ColumnMapping
    {
        public string DbColumn    { get; set; } = "";
        public string ExcelHeader { get; set; } = "";
        public string DataType    { get; set; } = "Text";   // "Text" | "Decimal"
        public bool   IsKey       { get; set; } = false;
    }

    /// <summary>یک منبع اکسل برای لیست قیمت — 16 فایل مستقل</summary>
    public class PriceSource
    {
        public string DisplayName { get; set; } = "";
        public string ExcelFile   { get; set; } = "";
    }

    public class TableSetting
    {
        public string DisplayName          { get; set; } = "";
        public string TableName            { get; set; } = "";
        public string ExcelFile            { get; set; } = "";
        public List<ColumnMapping> Columns { get; set; } = new();
    }

    public class AppSettings
    {
        public string LastFolder      { get; set; } = "";
        public string LastPriceFolder { get; set; } = "";
        public bool   ReplaceMode { get; set; } = false;

        // ── تنظیمات ظاهری ───────────────────────────────────────
        public string ThemeName     { get; set; } = "dark";
        public string CustomAccent  { get; set; } = "#0078D4";

        // ── تنظیمات فونت ────────────────────────────────────────
        public string FontFamily { get; set; } = "Tahoma";
        public float  FontSize   { get; set; } = 10f;      // ۸–۱۶
        public string FontEffect { get; set; } = "Normal"; // Normal | Bold | Italic | BoldItalic
        public string CustomSidebar { get; set; } = "#1A2A4A";
        public string CustomForm    { get; set; } = "#181824";

        public List<TableSetting> Tables         { get; set; } = BuildDefaults();
        public List<PriceSource>  PriceSources  { get; set; } = BuildPriceSourceDefaults();

        // ── جداول سال قبل ────────────────────────────────────────
        public string             LastYearFolder { get; set; } = "";
        public List<TableSetting> LastYearTables { get; set; } = BuildLastYearDefaults();

        // ── موقعیت تقسیم‌کننده‌های صفحه بروزرسانی (−1 = پیش‌فرض) ──
        public int UpdateSplitMain { get; set; } = -1;
        public int UpdateSplitSub  { get; set; } = -1;

        // ── ماشین حساب: ۴ slot ذخیره (هر slot: ۱۰ تعداد + ۱۰ فی) ──
        // CalcSlots[slot][0..9] = تعداد ردیف‌ها، CalcSlots[slot][10..19] = فی ردیف‌ها
        public decimal[][] CalcSlots { get; set; } = new decimal[][]
        {
            new decimal[20], new decimal[20], new decimal[20], new decimal[20]
        };

        // ── پیش‌فرض‌ها ──────────────────────────────────────────
        private static List<TableSetting> BuildDefaults() => new()
        {
            // ── گروه اول: جداول پرتراکنش (هر از چندگاهی آپدیت می‌شوند) ──
            new()
            {
                DisplayName = "فروش", TableName = "Forosh", ExcelFile = "فروش.xlsx",
                Columns = SalesCols()
            },
            new()
            {
                DisplayName = "خرید", TableName = "Kharid", ExcelFile = "خرید.xlsx",
                Columns = SalesCols()
            },
            new()
            {
                DisplayName = "برگشت از فروش", TableName = "BForosh", ExcelFile = "برگشت از فروش.xlsx",
                Columns = SalesCols()
            },
            new()
            {
                DisplayName = "برگشت از خرید", TableName = "Bkharid", ExcelFile = "برگشت از خرید.xlsx",
                Columns = SalesCols()
            },
            new()
            {
                DisplayName = "پرداختی ها", TableName = "Pardakhti", ExcelFile = "پرداختی ها.xlsx",
                Columns = PardakhtiCols()
            },
            new()
            {
                DisplayName = "دریافتی ها", TableName = "Daryafti", ExcelFile = "دریافتی ها.xlsx",
                Columns = DaryaftiCols()
            },
            // ── گروه دوم: جداول کمتر تغییر می‌کنند ──
            new()
            {
                DisplayName = "انبار", TableName = "anbar", ExcelFile = "موجودي.xlsx",
                Columns = new()
                {
                    new() { DbColumn="GrohAsli", ExcelHeader="گروه اصلي", DataType="Text",    IsKey=false },
                    new() { DbColumn="GrohFari", ExcelHeader="گروه فرعي", DataType="Text",    IsKey=false },
                    new() { DbColumn="KodKala",  ExcelHeader="كد كالا",   DataType="Text",    IsKey=true  },
                    new() { DbColumn="NamKala",  ExcelHeader="نام كالا",  DataType="Text",    IsKey=false },
                    new() { DbColumn="Mojodi",   ExcelHeader="موجودي",    DataType="Text",    IsKey=false },
                }
            },
            new()
            {
                DisplayName = "طرف حساب", TableName = "TarafHesab", ExcelFile = "طرف حساب.xlsx",
                Columns = TarafHesabCols()
            },
        };

        private static List<ColumnMapping> PardakhtiCols() => new()
        {
            new() { DbColumn="Radif",              ExcelHeader="رديف",               DataType="Text",    IsKey=false },
            new() { DbColumn="NamTarafHesab",      ExcelHeader="نام طرف حساب",       DataType="Text",    IsKey=true  },
            new() { DbColumn="Takhfif",            ExcelHeader="تخفيف",              DataType="Decimal", IsKey=false },
            new() { DbColumn="KhalesPardakhti",    ExcelHeader="خالص پرداختي",       DataType="Decimal", IsKey=true  },
            new() { DbColumn="TarikhPardakht",     ExcelHeader="تاريخ پرداخت",       DataType="Text",    IsKey=true  },
            new() { DbColumn="SharhPardakht",      ExcelHeader="شرح پرداخت",         DataType="Text",    IsKey=false },
        };

        private static List<ColumnMapping> DaryaftiCols() => new()
        {
            new() { DbColumn="Radif",              ExcelHeader="رديف",               DataType="Text",    IsKey=false },
            new() { DbColumn="NamTarafHesab",      ExcelHeader="نام طرف حساب",       DataType="Text",    IsKey=true  },
            new() { DbColumn="Takhfif",            ExcelHeader="تخفيف",              DataType="Decimal", IsKey=false },
            new() { DbColumn="KhalesDaryafti",     ExcelHeader="خالص دريافتي",       DataType="Decimal", IsKey=true  },
            new() { DbColumn="TarikhDaryaft",      ExcelHeader="تاريخ دريافت",       DataType="Text",    IsKey=true  },
            new() { DbColumn="SharhDaryaft",       ExcelHeader="شرح دريافت",         DataType="Text",    IsKey=false },
        };

        private static List<ColumnMapping> TarafHesabCols() => new()
        {
            new() { DbColumn="Radif",                      ExcelHeader="رديف",                          DataType="Text",    IsKey=false },
            new() { DbColumn="NamTarafHesab",              ExcelHeader="نام طرف حساب",                  DataType="Text",    IsKey=true  },
            new() { DbColumn="Tel",                        ExcelHeader="تلفن",                          DataType="Text",    IsKey=false },
            new() { DbColumn="Adres",                      ExcelHeader="آدرس",                          DataType="Text",    IsKey=false },
            new() { DbColumn="TelHamrah",                  ExcelHeader="تلفن همراه",                    DataType="Text",    IsKey=false },
            new() { DbColumn="Mande",                      ExcelHeader="مانده",                         DataType="Decimal", IsKey=false },
            new() { DbColumn="TarazBedahkarAval",          ExcelHeader="تراز نسيه بدهکار اول دوره",    DataType="Decimal", IsKey=false },
            new() { DbColumn="TarazBestankarAval",         ExcelHeader="تراز نسيه بستانکار اول دوره",  DataType="Decimal", IsKey=false },
            new() { DbColumn="MablaghAkharinPardakhti",    ExcelHeader="مبلغ آخرين پرداختي",           DataType="Decimal", IsKey=false },
            new() { DbColumn="TarikhAkharinPardakht",      ExcelHeader="تاريخ آخرين پرداخت",           DataType="Text",    IsKey=false },
            new() { DbColumn="MablaghAkharinDaryafti",     ExcelHeader="مبلغ آخرين دريافتي",           DataType="Decimal", IsKey=false },
            new() { DbColumn="TarikhAkharinDaryaft",       ExcelHeader="تاريخ آخرين دريافت",           DataType="Text",    IsKey=false },
            new() { DbColumn="TarikhAkharinForosh",        ExcelHeader="تاريخ  آخرين فروش",            DataType="Text",    IsKey=false },
            new() { DbColumn="TarikhAkharinKharid",        ExcelHeader="تاريخ  آخرين خريد",            DataType="Text",    IsKey=false },
            new() { DbColumn="MoayanBedahkari",            ExcelHeader="معين بدهكاري",                  DataType="Decimal", IsKey=false },
            new() { DbColumn="MoayanBestankari",           ExcelHeader="معين بستانكاري",                DataType="Decimal", IsKey=false },
        };

        private static List<ColumnMapping> SalesCols() => new()
        {
            new() { DbColumn="ShomareFactur",  ExcelHeader="شماره فاكتور",  DataType="Text",    IsKey=true  },
            new() { DbColumn="TarikhFactor",   ExcelHeader="تاريخ فاكتور",  DataType="Text",    IsKey=false },
            new() { DbColumn="NamTarafHesab",  ExcelHeader="نام طرف حساب",  DataType="Text",    IsKey=false },
            new() { DbColumn="GrohAsli",       ExcelHeader="گروه اصلی",     DataType="Text",    IsKey=false },
            new() { DbColumn="GrohFari",       ExcelHeader="گروه فرعی",     DataType="Text",    IsKey=false },
            new() { DbColumn="KodKala",        ExcelHeader="کد کالا",       DataType="Text",    IsKey=true  },
            new() { DbColumn="NamKala",        ExcelHeader="نام كالا",      DataType="Text",    IsKey=false },
            new() { DbColumn="Meghdad",        ExcelHeader="مقدار",         DataType="Decimal", IsKey=true  },
            new() { DbColumn="Fi",             ExcelHeader="فی",            DataType="Decimal", IsKey=true  },
            new() { DbColumn="JamHarSatr",     ExcelHeader="جمع هر سطر",    DataType="Decimal", IsKey=false },
        };

        private static List<TableSetting> BuildLastYearDefaults() => new()
        {
            new() { DisplayName="خرید سال قبل",            TableName="KharidPY",    ExcelFile="خرید سال قبل.xlsx",             Columns=SalesCols()   },
            new() { DisplayName="فروش سال قبل",             TableName="ForoshPY",    ExcelFile="فروش سال قبل.xlsx",              Columns=SalesCols()   },
            new() { DisplayName="برگشت از خرید سال قبل",   TableName="BkharidPY",   ExcelFile="برگشت از خرید سال قبل.xlsx",    Columns=SalesCols()   },
            new() { DisplayName="برگشت از فروش سال قبل",   TableName="BForoshPY",   ExcelFile="برگشت از فروش سال قبل.xlsx",    Columns=SalesCols()   },
            new() { DisplayName="پرداختی 1403",             TableName="PardakhtiPY",  ExcelFile="پرداختی 1403.xlsx",              Columns=PardakhtiCols()   },
            new() { DisplayName="دریافتی 1403",             TableName="DaryaftiPY",   ExcelFile="دریافتی 1403.xlsx",              Columns=DaryaftiCols()    },
            new() { DisplayName="طرف حساب 1403",            TableName="TarafHesabPY", ExcelFile="طرف حساب 1403.xlsx",             Columns=TarafHesabCols()  },
        };

        private static List<PriceSource> BuildPriceSourceDefaults() => new()
        {
            new() { DisplayName = "SKF",               ExcelFile = "SKF.xlsx"               },
            new() { DisplayName = "SN",                ExcelFile = "SN.xlsx"                },
            new() { DisplayName = "بال بوشینگ",        ExcelFile = "بال بوشینگ.xlsx"        },
            new() { DisplayName = "بلبرینگ",           ExcelFile = "بلبرینگ.xlsx"           },
            new() { DisplayName = "بوش آداپتور",       ExcelFile = "بوش آداپتور.xlsx"       },
            new() { DisplayName = "بوش بلبرینگ",       ExcelFile = "بوش بلبرینگ.xlsx"       },
            new() { DisplayName = "خار",               ExcelFile = "خار.xlsx"               },
            new() { DisplayName = "دنده",              ExcelFile = "دنده.xlsx"              },
            new() { DisplayName = "ریل واگن",          ExcelFile = "ریل واگن.xlsx"          },
            new() { DisplayName = "زنجیر",             ExcelFile = "زنجیر.xlsx"             },
            new() { DisplayName = "ساچمه",             ExcelFile = "ساچمه.xlsx"             },
            new() { DisplayName = "سیبک",              ExcelFile = "سیبک.xlsx"              },
            new() { DisplayName = "کاسه نمد گرد گیر",  ExcelFile = "کاسه نمد گرد گیر.xlsx"  },
            new() { DisplayName = "مهره بال اسکرو",    ExcelFile = "مهره بال اسکرو.xlsx"    },
            new() { DisplayName = "یاتاقان",           ExcelFile = "یاتاقان.xlsx"           },
            new() { DisplayName = "kopling",           ExcelFile = "kopling.xlsx"           },
        };

        // ── ذخیره / بارگذاری ────────────────────────────────────
        private static readonly string Path_ = System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(Path_))
                {
                    var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path_));
                    if (s != null)
                    {
                        // اگر جدولی ستون ندارد (نسخه قدیمی) پیش‌فرض بگذار
                        var defaults = BuildDefaults();
                        foreach (var t in s.Tables)
                        {
                            if (t.Columns.Count == 0)
                            {
                                var def = defaults.Find(d => d.TableName == t.TableName);
                                if (def != null) t.Columns = def.Columns;
                            }
                        }
                        // اگر منابع لیست قیمت ندارد (نسخه قدیمی) پیش‌فرض بگذار
                        if (s.PriceSources.Count == 0)
                            s.PriceSources = BuildPriceSourceDefaults();
                        if (s.LastYearTables == null || s.LastYearTables.Count == 0)
                            s.LastYearTables = BuildLastYearDefaults();
                        // migration: اگر CalcSlots null یا ناقص است
                        if (s.CalcSlots == null || s.CalcSlots.Length < 4)
                            s.CalcSlots = new decimal[][] { new decimal[20], new decimal[20], new decimal[20], new decimal[20] };
                        for (int ci = 0; ci < 4; ci++)
                            if (s.CalcSlots[ci] == null || s.CalcSlots[ci].Length < 20)
                                s.CalcSlots[ci] = new decimal[20];
                        // migration: ریست موقعیت splitter اگر جداول جدیدی اضافه شدند
                        bool newTablesAdded = false;

                        // migration: افزودن جداول جدید اگر در نسخه قدیمی وجود ندارند
                        var knownMainTables = new System.Collections.Generic.HashSet<string>(
                            System.StringComparer.OrdinalIgnoreCase);
                        foreach (var t in s.Tables) knownMainTables.Add(t.TableName);
                        var defaultMain = BuildDefaults();
                        foreach (var def in defaultMain)
                            if (!knownMainTables.Contains(def.TableName))
                            { s.Tables.Add(def); newTablesAdded = true; }

                        var knownLYTables = new System.Collections.Generic.HashSet<string>(
                            System.StringComparer.OrdinalIgnoreCase);
                        foreach (var t in s.LastYearTables) knownLYTables.Add(t.TableName);
                        var defaultLY = BuildLastYearDefaults();
                        foreach (var def in defaultLY)
                            if (!knownLYTables.Contains(def.TableName))
                            { s.LastYearTables.Add(def); newTablesAdded = true; }

                        // migration: ستون‌های اشتباه پرداختی/دریافتی/طرف‌حساب را با تعریف صحیح جایگزین کن
                        // (نسخه قدیمی این جداول با PaymentCols/TarafHesabCols قدیمی ساخته شده بودند)
                        var colFix = new System.Collections.Generic.Dictionary<string,
                            System.Func<System.Collections.Generic.List<ColumnMapping>>>(
                            System.StringComparer.OrdinalIgnoreCase)
                        {
                            ["Pardakhti"]    = PardakhtiCols,
                            ["PardakhtiPY"]  = PardakhtiCols,
                            ["Daryafti"]     = DaryaftiCols,
                            ["DaryaftiPY"]   = DaryaftiCols,
                            ["TarafHesab"]   = TarafHesabCols,
                            ["TarafHesabPY"] = TarafHesabCols,
                        };
                        var allTables = new System.Collections.Generic.List<TableSetting>(s.Tables);
                        allTables.AddRange(s.LastYearTables);
                        foreach (var t in allTables)
                        {
                            if (!colFix.TryGetValue(t.TableName, out var correctCols)) continue;
                            // اگر ستون‌های ذخیره‌شده با ستون‌های صحیح تطابق ندارند، جایگزین کن
                            var correct = correctCols();
                            bool mismatch = t.Columns.Count != correct.Count
                                || t.Columns.Any(c => c.DbColumn == "ShomareFactur"
                                                   || c.DbColumn == "KodTaraf"
                                                   || c.DbColumn == "TarikhFactor");
                            if (mismatch)
                            { t.Columns = correct; newTablesAdded = true; }
                        }

                        // اگر جداول جدید اضافه شدند یا ستون‌ها اصلاح شدند، splitter ریست شود
                        if (newTablesAdded)
                        {
                            s.UpdateSplitMain = -1;
                            s.UpdateSplitSub  = -1;
                        }

                        // migration: نام‌های قدیمی (۱۴۰۳) → نام‌های جدید (سال قبل)
                        var lyNameFix = new System.Collections.Generic.Dictionary<string,string>
                        {
                            ["خرید ۱۴۰۳.xlsx"]                    = "خرید سال قبل.xlsx",
                            ["فروش ۱۴۰۳.xlsx"]                     = "فروش سال قبل.xlsx",
                            ["برگشت از خرید ۱۴۰۳.xlsx"]           = "برگشت از خرید سال قبل.xlsx",
                            ["برگشت از فروش ۱۴۰۳.xlsx"]           = "برگشت از فروش سال قبل.xlsx",
                            // نسخه‌هایی که با بازگشت (اشتباه) ذخیره شده‌اند ← برگشت (صحیح)
                            ["بازگشت از خرید سال قبل.xlsx"]        = "برگشت از خرید سال قبل.xlsx",
                            ["بازگشت از فروش سال قبل.xlsx"]        = "برگشت از فروش سال قبل.xlsx",
                        };
                        foreach (var ly in s.LastYearTables)
                            if (lyNameFix.TryGetValue(ly.ExcelFile, out var fix))
                                ly.ExcelFile = fix;
                        return s;
                    }
                }
            }
            catch { }
            return new AppSettings();
        }

        public void Save() => File.WriteAllText(Path_, JsonSerializer.Serialize(this, Opts));
    }
}
