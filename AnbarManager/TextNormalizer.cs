using System;
using System.Text;
using System.Text.RegularExpressions;

namespace AnbarManager
{
    /// <summary>
    /// نرمال‌سازی متن فارسی/عربی قبل از ذخیره در دیتابیس یا مقایسه هدرها
    /// </summary>
    public static class TextNormalizer
    {
        /// <summary>نرمال‌سازی کامل یک رشته متنی</summary>
        public static string NormalizeText(string? input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            var sb = new StringBuilder(input.Length);

            foreach (char c in input)
            {
                // اعداد عربی-هندی (٠-٩) → ASCII
                if (c >= '٠' && c <= '٩') { sb.Append((char)('0' + (c - '٠'))); continue; }
                // اعداد فارسی/گسترش‌یافته (۰-۹) → ASCII
                if (c >= '۰' && c <= '۹') { sb.Append((char)('0' + (c - '۰'))); continue; }

                switch (c)
                {
                    // ── کاراکترهای عربی → فارسی ─────────────────
                    case 'ك': sb.Append('ک'); break;   // کاف عربی → فارسی
                    case 'ي': sb.Append('ی'); break;   // یاء عربی → فارسی
                    case 'ى': sb.Append('ی'); break;   // الف مقصوره → ی
                    case 'ة': sb.Append('ه'); break;   // تاء مربوطه → ه
                    case 'ؤ': sb.Append('و'); break;   // واو با همزه → و
                    case 'إ': sb.Append('ا'); break;   // الف با همزه زیر → ا
                    case 'أ': sb.Append('ا'); break;   // الف با همزه بالا → ا

                    // ── کاراکترهای نامرئی: حذف ───────────────────
                    case '‌':  // نیم‌فاصله (ZWNJ)
                    case '​':  // فاصله صفر (Zero-width space)
                    case '‎':  // نشانه چپ‌به‌راست
                    case '‏':  // نشانه راست‌به‌چپ
                    case '﻿':  // BOM
                        break;      // حذف (continue بدون append)

                    default:
                        sb.Append(c);
                        break;
                }
            }

            // چند فاصله پشت سر هم → یک فاصله
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        /// <summary>
        /// نرمال‌سازی هدر ستون برای مقایسه — فاصله‌ها حذف می‌شوند تا
        /// "گروه اصلی" و "گروهاصلی" یکی حساب شوند
        /// </summary>
        public static string NormalizeHeader(string? input)
        {
            string normalized = NormalizeText(input);
            return Regex.Replace(normalized, @"\s", ""); // حذف همه فاصله‌ها
        }

        /// <summary>
        /// تبدیل رشته به عدد اعشاری — از اعداد فارسی، جداکننده هزار، پرانتز منفی پشتیبانی می‌کند
        /// </summary>
        public static decimal? NormalizeDecimal(string? input)
        {
            string text = NormalizeText(input)
                .Replace(",", "")    // جداکننده هزار انگلیسی
                .Replace("،", "")   // جداکننده هزار فارسی
                .Replace(" ", "")
                .Trim();

            if (string.IsNullOrEmpty(text)) return null;

            // (۱۲۳۴) → -1234
            if (text.StartsWith('(') && text.EndsWith(')'))
                text = "-" + text[1..^1];

            return decimal.TryParse(text,
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out decimal val) ? val : null;
        }
    }
}
