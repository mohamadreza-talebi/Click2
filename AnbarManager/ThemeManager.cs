using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace AnbarManager
{
    /// <summary>اطلاعات رنگ‌بندی یک تم کامل</summary>
    public class AppTheme
    {
        public string Id             { get; init; } = "";
        public string DisplayName    { get; init; } = "";
        public bool   IsDark         { get; init; }
        public Color  FormBack       { get; init; }   // پس‌زمینه فرم
        public Color  SidebarBack    { get; init; }   // پس‌زمینه سایدبار
        public Color  SidebarText    { get; init; }   // متن دکمه‌های سایدبار
        public Color  SidebarActive  { get; init; }   // دکمه فعال سایدبار
        public Color  CardBack       { get; init; }   // پس‌زمینه کارت / پنل
        public Color  TextPrimary    { get; init; }   // متن اصلی
        public Color  TextSecondary  { get; init; }   // متن فرعی
        public Color  AccentColor    { get; init; }   // رنگ تأکیدی
        public Color  BorderColor    { get; init; }   // خط جداکننده
        public Color  GridHeader     { get; init; }   // هدر DataGridView
        public Color  GridAltRow     { get; init; }   // ردیف زوج DataGridView
        public Color  InputBack      { get; init; }   // پس‌زمینه TextBox

        // ── CLICK design-system extras ──────────────────────────────
        public Color  Surface2       { get; init; } = Color.FromArgb(0x1E, 0x22, 0x2D); // raised/hover surface
        public Color  AccentHover    { get; init; } = Color.FromArgb(0x94, 0x5D, 0xCE); // primary hover
        public Color  GradientStart  { get; init; } = Color.FromArgb(0xA0, 0x57, 0xDF); // brand gradient start
        public Color  GradientEnd    { get; init; } = Color.FromArgb(0x3A, 0x1C, 0x8A); // brand gradient end
        public Color  Success        { get; init; } = Color.FromArgb(0x22, 0xC5, 0x5E);
        public Color  Warning        { get; init; } = Color.FromArgb(0xF5, 0x9E, 0x0B);
        public Color  Error          { get; init; } = Color.FromArgb(0xEF, 0x44, 0x44);
        public Color  Info           { get; init; } = Color.FromArgb(0x38, 0xBD, 0xF8);
    }

    public static class ThemeManager
    {
        // ── DWM P/Invoke (ویندوز ۱۱) ────────────────────────────
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, uint dwAttribute,
            ref int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(
            IntPtr hWnd, ref MARGINS pMarInset);

        [System.Runtime.InteropServices.StructLayout(
            System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct MARGINS { public int Left, Right, Top, Bottom; }

        private const uint DWMWA_USE_IMMERSIVE_DARK_MODE  = 20;
        private const uint DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const uint DWMWA_SYSTEMBACKDROP_TYPE      = 38;   // Win11 22H2+
        private const uint DWMWA_MICA_EFFECT              = 1029; // Win11 21H2 (undoc)
        private const int  DWMWCP_ROUND    = 2;
        private const int  BACKDROP_NONE   = 1;
        private const int  BACKDROP_MICA   = 2;
        private const int  BACKDROP_ACRYLIC = 3;

        // ── تم‌های از پیش‌تعریف‌شده ─────────────────────────────
        public static IReadOnlyDictionary<string, AppTheme> Themes { get; } =
            new Dictionary<string, AppTheme>
            {
                // CLICK / کلیک — dark-only design system (Fluent / Win11 style)
                ["dark"] = new()
                {
                    Id = "dark", DisplayName = "تاریک", IsDark = true,
                    FormBack      = Color.FromArgb(0x0C, 0x0E, 0x15), // canvas
                    SidebarBack   = Color.FromArgb(0x12, 0x14, 0x1A), // panel
                    SidebarText   = Color.FromArgb(0xA7, 0xA6, 0xB2),
                    SidebarActive = Color.FromArgb(0x2D, 0x21, 0x52), // purple selected
                    CardBack      = Color.FromArgb(0x18, 0x1B, 0x24), // surface
                    TextPrimary   = Color.FromArgb(0xF2, 0xF0, 0xF7),
                    TextSecondary = Color.FromArgb(0xA7, 0xA6, 0xB2),
                    AccentColor   = Color.FromArgb(0x6C, 0x2E, 0xD1), // primary purple
                    BorderColor   = Color.FromArgb(0x2A, 0x2D, 0x38),
                    GridHeader    = Color.FromArgb(0x12, 0x14, 0x1A),
                    GridAltRow    = Color.FromArgb(0x15, 0x18, 0x21),
                    InputBack     = Color.FromArgb(0x12, 0x14, 0x1A),
                    Surface2      = Color.FromArgb(0x1E, 0x22, 0x2D),
                    AccentHover   = Color.FromArgb(0x94, 0x5D, 0xCE),
                    GradientStart = Color.FromArgb(0xA0, 0x57, 0xDF),
                    GradientEnd   = Color.FromArgb(0x3A, 0x1C, 0x8A),
                    Success       = Color.FromArgb(0x22, 0xC5, 0x5E),
                    Warning       = Color.FromArgb(0xF5, 0x9E, 0x0B),
                    Error         = Color.FromArgb(0xEF, 0x44, 0x44),
                    Info          = Color.FromArgb(0x38, 0xBD, 0xF8),
                },
                // dark-only: «light» نیز همان پالت تاریکِ CLICK است
                ["light"] = new()
                {
                    Id = "light", DisplayName = "تاریک", IsDark = true,
                    FormBack      = Color.FromArgb(0x0C, 0x0E, 0x15),
                    SidebarBack   = Color.FromArgb(0x12, 0x14, 0x1A),
                    SidebarText   = Color.FromArgb(0xA7, 0xA6, 0xB2),
                    SidebarActive = Color.FromArgb(0x2D, 0x21, 0x52),
                    CardBack      = Color.FromArgb(0x18, 0x1B, 0x24),
                    TextPrimary   = Color.FromArgb(0xF2, 0xF0, 0xF7),
                    TextSecondary = Color.FromArgb(0xA7, 0xA6, 0xB2),
                    AccentColor   = Color.FromArgb(0x6C, 0x2E, 0xD1),
                    BorderColor   = Color.FromArgb(0x2A, 0x2D, 0x38),
                    GridHeader    = Color.FromArgb(0x12, 0x14, 0x1A),
                    GridAltRow    = Color.FromArgb(0x15, 0x18, 0x21),
                    InputBack     = Color.FromArgb(0x12, 0x14, 0x1A),
                    Surface2      = Color.FromArgb(0x1E, 0x22, 0x2D),
                    AccentHover   = Color.FromArgb(0x94, 0x5D, 0xCE),
                    GradientStart = Color.FromArgb(0xA0, 0x57, 0xDF),
                    GradientEnd   = Color.FromArgb(0x3A, 0x1C, 0x8A),
                    Success       = Color.FromArgb(0x22, 0xC5, 0x5E),
                    Warning       = Color.FromArgb(0xF5, 0x9E, 0x0B),
                    Error         = Color.FromArgb(0xEF, 0x44, 0x44),
                    Info          = Color.FromArgb(0x38, 0xBD, 0xF8),
                },
            };

        // ── ساخت تم سفارشی از رنگ‌های انتخابی کاربر ─────────────
        public static AppTheme BuildCustom(string accentHex, string sidebarHex, string formHex)
        {
            var accent  = ParseHex(accentHex,  Color.FromArgb(0, 120, 212));
            var sidebar = ParseHex(sidebarHex, Color.FromArgb(26, 42, 74));
            var form    = ParseHex(formHex,    Color.FromArgb(24, 24, 36));
            bool dark   = form.GetBrightness() < 0.5f;
            var card    = BlendColor(form, dark ? Color.White : Color.Black, dark ? 0.10f : 0.97f);

            return new AppTheme
            {
                Id            = "custom",
                DisplayName   = "تنظیم کاربر",
                IsDark        = dark,
                FormBack      = form,
                SidebarBack   = sidebar,
                SidebarText   = dark ? Color.FromArgb(195, 210, 232) : Color.FromArgb(230, 238, 252),
                SidebarActive = accent,
                CardBack      = card,
                TextPrimary   = dark ? Color.FromArgb(240, 240, 245) : Color.FromArgb(20, 20, 20),
                TextSecondary = dark ? Color.FromArgb(148, 152, 172) : Color.FromArgb(96, 100, 110),
                AccentColor   = accent,
                BorderColor   = BlendColor(form, dark ? Color.White : Color.Black, dark ? 0.20f : 0.82f),
                GridHeader    = BlendColor(sidebar, form, 0.22f),
                GridAltRow    = BlendColor(form, dark ? Color.White : Color.Black, dark ? 0.07f : 0.985f),
                InputBack     = dark ? BlendColor(form, Color.White, 0.14f) : Color.White,
            };
        }

        // ── ابزارهای رنگ ─────────────────────────────────────────
        public static Color ParseHex(string? hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex))
                try { return ColorTranslator.FromHtml(hex); } catch { }
            return fallback;
        }

        public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        /// <summary>ترکیب دو رنگ — t=0 → رنگ a، t=1 → رنگ b</summary>
        public static Color BlendColor(Color a, Color b, float t) =>
            Color.FromArgb(
                Math.Clamp((int)(a.R + (b.R - a.R) * t), 0, 255),
                Math.Clamp((int)(a.G + (b.G - a.G) * t), 0, 255),
                Math.Clamp((int)(a.B + (b.B - a.B) * t), 0, 255));

        // ── اعمال DWM: تیتل‌بار + گوشه‌های گرد + Acrylic ─────────
        /// <summary>
        /// اعمال جلوه شیشه‌ای به پنجره.
        /// فرم باید BackColor=Color.Black داشته باشد تا DWM content از زیر نمایش داده شود.
        /// </summary>
        public static void ApplyDwm(IntPtr hwnd, bool darkMode, bool glass)
        {
            try
            {
                // تیتل‌بار تیره/روشن (Windows 10 22H1+ و Windows 11)
                int dark = darkMode ? 1 : 0;
                DwmSetWindowAttribute(hwnd,
                    DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));

                // گوشه‌های گرد (Windows 11)
                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd,
                    DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

                if (glass)
                {
                    // Win11 22H2+ (build 22621+): Acrylic backdrop
                    int backdrop = BACKDROP_ACRYLIC;
                    DwmSetWindowAttribute(hwnd,
                        DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));

                    // Win11 21H2 (build 22000): attribute undocumented
                    int micaOld = 1;
                    DwmSetWindowAttribute(hwnd,
                        DWMWA_MICA_EFFECT, ref micaOld, sizeof(int));

                    // گسترش frame به کل client area — این کلید اصلی برای نمایش glass در محتوا
                    var m = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                    DwmExtendFrameIntoClientArea(hwnd, ref m);
                }
                else
                {
                    int backdrop = BACKDROP_NONE;
                    DwmSetWindowAttribute(hwnd,
                        DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                    int micaOld = 0;
                    DwmSetWindowAttribute(hwnd,
                        DWMWA_MICA_EFFECT, ref micaOld, sizeof(int));
                    // بازگرداندن frame به حالت عادی
                    var m = new MARGINS { Left = 0, Right = 0, Top = 0, Bottom = 0 };
                    DwmExtendFrameIntoClientArea(hwnd, ref m);
                }
            }
            catch { /* ویندوز قدیمی — نادیده گرفته می‌شود */ }
        }
    }
}
