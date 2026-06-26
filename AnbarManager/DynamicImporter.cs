using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace AnbarManager
{
    /// <summary>
    /// خواننده اکسل جنریک — بر اساس تعریف ستون‌های TableSetting کار می‌کند.
    /// نه وابسته به نام ثابت ستون، نه وابسته به نوع جدول.
    /// </summary>
    public static class DynamicImporter
    {
        /// <summary>
        /// فایل اکسل را می‌خواند و هر ردیف را به صورت Dictionary برمی‌گرداند.
        /// کلید = DbColumn، مقدار = مقدار نرمال‌شده (string یا decimal?).
        /// </summary>
        public static List<Dictionary<string, object?>> ReadExcel(
            string filePath, List<ColumnMapping> columns)
        {
            var result = new List<Dictionary<string, object?>>();

            using var fs = new FileStream(filePath,
                FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var wb = new XLWorkbook(fs);
            var ws = wb.Worksheet(1);

            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            int lastRow = ws.LastRowUsed()?.RowNumber()    ?? 0;
            if (lastCol == 0 || lastRow < 2) return result;

            // شناسایی موقعیت ستون‌ها با هدر نرمال‌شده
            var colPos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int c = 1; c <= lastCol; c++)
            {
                string h = TextNormalizer.NormalizeHeader(ws.Cell(1, c).GetString());
                var map = columns.FirstOrDefault(m =>
                    TextNormalizer.NormalizeHeader(m.ExcelHeader) == h);
                if (map != null)
                    colPos[map.DbColumn] = c;
            }

            var keyColumns = columns.Where(c => c.IsKey).ToList();

            for (int r = 2; r <= lastRow; r++)
            {
                var row = new Dictionary<string, object?>();
                foreach (var col in columns)
                {
                    if (!colPos.TryGetValue(col.DbColumn, out int ci))
                    { row[col.DbColumn] = null; continue; }

                    string raw = ws.Cell(r, ci).GetString();
                    row[col.DbColumn] = col.DataType == "Decimal"
                        ? (object?)TextNormalizer.NormalizeDecimal(raw)
                        : TextNormalizer.NormalizeText(raw);
                }

                // ردیف‌هایی که همه کلیدهایشان خالی است رد می‌شوند
                if (keyColumns.Count > 0 && keyColumns.All(k =>
                        !row.TryGetValue(k.DbColumn, out var v) ||
                        v == null ||
                        string.IsNullOrWhiteSpace(v.ToString())))
                    continue;

                result.Add(row);
            }

            return result;
        }

        /// <summary>کلید ترکیبی یک ردیف برای تشخیص تکراری بودن</summary>
        public static string CompositeKey(
            Dictionary<string, object?> row,
            List<ColumnMapping> columns)
        {
            return string.Join("|",
                columns
                    .Where(c => c.IsKey)
                    .Select(c =>
                    {
                        if (!row.TryGetValue(c.DbColumn, out var v) || v == null) return "";
                        // decimal → فرمت F4 تا با SQL Server's CAST(DECIMAL(18,4)) یکسان باشد
                        if (v is decimal d) return d.ToString("F4");
                        return v.ToString() ?? "";
                    }));
        }
    }
}
