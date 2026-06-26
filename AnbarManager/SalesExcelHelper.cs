using System;
using System.Collections.Generic;
using ClosedXML.Excel;

namespace AnbarManager
{
    public static class SalesExcelHelper
    {
        // هدرهای نرمال‌شده (بدون فاصله، کاراکتر یکسان)
        private static readonly string H_Shomare    = TextNormalizer.NormalizeHeader("شماره فاكتور");
        private static readonly string H_Tarikh     = TextNormalizer.NormalizeHeader("تاريخ فاكتور");
        private static readonly string H_NamTaraf   = TextNormalizer.NormalizeHeader("نام طرف حساب");
        private static readonly string H_GrohAsli   = TextNormalizer.NormalizeHeader("گروه اصلی");
        private static readonly string H_GrohFari   = TextNormalizer.NormalizeHeader("گروه فرعی");
        private static readonly string H_KodKala    = TextNormalizer.NormalizeHeader("کد کالا");
        private static readonly string H_NamKala    = TextNormalizer.NormalizeHeader("نام كالا");
        private static readonly string H_Meghdad    = TextNormalizer.NormalizeHeader("مقدار");
        private static readonly string H_Fi         = TextNormalizer.NormalizeHeader("فی");
        private static readonly string H_JamHarSatr = TextNormalizer.NormalizeHeader("جمع هر سطر");

        /// <summary>
        /// فایل اکسل را می‌خواند، نرمال‌سازی می‌کند و لیست ردیف‌ها را برمی‌گرداند.
        /// ستون‌های اضافی نادیده گرفته می‌شوند.
        /// </summary>
        public static List<SalesRow> ReadExcel(string filePath)
        {
            var result = new List<SalesRow>();

            using var fs = new System.IO.FileStream(filePath,
                System.IO.FileMode.Open,
                System.IO.FileAccess.Read,
                System.IO.FileShare.ReadWrite);
            using var wb = new XLWorkbook(fs);
            var ws = wb.Worksheet(1);

            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            int lastRow = ws.LastRowUsed()?.RowNumber()    ?? 0;

            if (lastCol == 0 || lastRow < 2)
                throw new Exception("فایل اکسل خالی است یا فاقد داده می‌باشد.");

            // ── شناسایی ستون‌ها بر اساس هدر نرمال‌شده ──────
            int colShomare = -1, colTarikh = -1, colNamTaraf = -1,
                colGrohAsli = -1, colGrohFari = -1,
                colKod = -1, colNam = -1,
                colMeghdad = -1, colFi = -1, colJam = -1;

            for (int c = 1; c <= lastCol; c++)
            {
                string h = TextNormalizer.NormalizeHeader(ws.Cell(1, c).GetString());

                if      (h == H_Shomare)    colShomare  = c;
                else if (h == H_Tarikh)     colTarikh   = c;
                else if (h == H_NamTaraf)   colNamTaraf = c;
                else if (h == H_GrohAsli)   colGrohAsli = c;
                else if (h == H_GrohFari)   colGrohFari = c;
                else if (h == H_KodKala)    colKod      = c;
                else if (h == H_NamKala)    colNam      = c;
                else if (h == H_Meghdad)    colMeghdad  = c;
                else if (h == H_Fi)         colFi       = c;
                else if (h == H_JamHarSatr) colJam      = c;
            }

            // شماره فاکتور اجباری نیست ولی کد کالا باید باشد
            if (colKod == -1)
                throw new Exception(
                    "ستون 'کد کالا' در فایل اکسل پیدا نشد!\n" +
                    "لطفاً مطمئن شوید هدر ستون دقیقاً همین متن است.");

            // ── خواندن ردیف‌ها ───────────────────────────────
            for (int r = 2; r <= lastRow; r++)
            {
                string kodKala = colKod > 0
                    ? TextNormalizer.NormalizeText(ws.Cell(r, colKod).GetString())
                    : "";

                if (string.IsNullOrWhiteSpace(kodKala)) continue;

                result.Add(new SalesRow
                {
                    ShomareFactur = colShomare  > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colShomare).GetString())  : null,
                    TarikhFactor  = colTarikh   > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colTarikh).GetString())   : null,
                    NamTarafHesab = colNamTaraf > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colNamTaraf).GetString()) : null,
                    GrohAsli      = colGrohAsli > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colGrohAsli).GetString()) : null,
                    GrohFari      = colGrohFari > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colGrohFari).GetString()) : null,
                    KodKala       = kodKala,
                    NamKala       = colNam      > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colNam).GetString())      : null,
                    Meghdad       = colMeghdad  > 0 ? TextNormalizer.NormalizeDecimal(ws.Cell(r, colMeghdad).GetString()) : null,
                    Fi            = colFi       > 0 ? TextNormalizer.NormalizeDecimal(ws.Cell(r, colFi).GetString())    : null,
                    JamHarSatr    = colJam      > 0 ? TextNormalizer.NormalizeDecimal(ws.Cell(r, colJam).GetString())   : null,
                });
            }

            return result;
        }
    }
}
