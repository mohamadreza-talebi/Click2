using System;
using System.Collections.Generic;
using ClosedXML.Excel;

namespace AnbarManager
{
    public static class ExcelHelper
    {
        // هدرهای نرمال‌شده جدول انبار
        private static readonly string H_GrohAsli = TextNormalizer.NormalizeHeader("گروه اصلي");
        private static readonly string H_GrohFari = TextNormalizer.NormalizeHeader("گروه فرعي");
        private static readonly string H_KodKala  = TextNormalizer.NormalizeHeader("كد كالا");
        private static readonly string H_NamKala  = TextNormalizer.NormalizeHeader("نام كالا");
        private static readonly string H_Mojodi   = TextNormalizer.NormalizeHeader("موجودي");

        public static List<AnbarRow> ReadExcel(string filePath)
        {
            var result = new List<AnbarRow>();

            using var fs = new System.IO.FileStream(filePath,
                System.IO.FileMode.Open,
                System.IO.FileAccess.Read,
                System.IO.FileShare.ReadWrite);
            using var wb = new XLWorkbook(fs);
            var ws = wb.Worksheet(1);

            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            int lastRow = ws.LastRowUsed()?.RowNumber()    ?? 0;

            if (lastCol == 0 || lastRow < 2)
                throw new Exception("فایل اکسل خالی است.");

            int colGrohAsli = -1, colGrohFari = -1, colKodKala = -1,
                colNamKala  = -1, colMojodi   = -1;

            for (int c = 1; c <= lastCol; c++)
            {
                string h = TextNormalizer.NormalizeHeader(ws.Cell(1, c).GetString());
                if      (h == H_GrohAsli) colGrohAsli = c;
                else if (h == H_GrohFari) colGrohFari = c;
                else if (h == H_KodKala)  colKodKala  = c;
                else if (h == H_NamKala)  colNamKala  = c;
                else if (h == H_Mojodi)   colMojodi   = c;
            }

            if (colKodKala == -1)
                throw new Exception("ستون 'كد كالا' در فایل اکسل پیدا نشد!");

            for (int r = 2; r <= lastRow; r++)
            {
                string kodKala = colKodKala > 0
                    ? TextNormalizer.NormalizeText(ws.Cell(r, colKodKala).GetString())
                    : "";

                if (string.IsNullOrWhiteSpace(kodKala)) continue;

                result.Add(new AnbarRow
                {
                    GrohAsli = colGrohAsli > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colGrohAsli).GetString()) : null,
                    GrohFari = colGrohFari > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colGrohFari).GetString()) : null,
                    KodKala  = kodKala,
                    NamKala  = colNamKala  > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colNamKala).GetString())  : null,
                    Mojodi   = colMojodi   > 0 ? TextNormalizer.NormalizeText(ws.Cell(r, colMojodi).GetString())   : null,
                });
            }

            return result;
        }
    }
}
