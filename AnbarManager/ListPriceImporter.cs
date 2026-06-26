using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.Data.SqlClient;

namespace AnbarManager
{
    /// <summary>
    /// خواندن فایل‌های اکسل لیست قیمت و به‌روزرسانی جدول ListPrice.
    /// هر منبع مستقلاً حذف و درج می‌شود — سایر منابع دست نمی‌خورند.
    /// </summary>
    public static class ListPriceImporter
    {
        /// <summary>
        /// ابتدا snapshot می‌گیرد، سپس ردیف‌های قبلی این منبع را حذف و ردیف‌های جدید را درج می‌کند.
        /// کلید DB = نام فایل بدون پسوند (پایدار، مستقل از DisplayName).
        /// برمی‌گرداند: تعداد ردیف‌های درج‌شده
        /// </summary>
        public static async Task<int> UpdateSourceAsync(
            PriceSource source, string excelPath, CancellationToken ct)
        {
            // کلید پایدار در DB = نام فایل اکسل بدون پسوند
            string sourceKey = Path.GetFileNameWithoutExtension(source.ExcelFile);

            var rows = ReadExcel(excelPath);
            if (rows.Count == 0) return 0;

            // snapshot از داده‌های فعلی قبل از تغییر
            string snapshotId = Guid.NewGuid().ToString();
            await DatabaseHelper.TakeSnapshotAsync(sourceKey, snapshotId, DateTime.Now, ct);

            // ساخت DataTable
            var dt = new DataTable();
            dt.Columns.Add("SourceFile", typeof(string));
            dt.Columns.Add("NamKala",    typeof(string));
            dt.Columns.Add("Price",      typeof(string));

            foreach (var (nam, price) in rows)
            {
                var dr = dt.NewRow();
                dr["SourceFile"] = sourceKey;
                dr["NamKala"]    = (object?)nam   ?? DBNull.Value;
                dr["Price"]      = (object?)price ?? DBNull.Value;
                dt.Rows.Add(dr);
            }

            using var con = new SqlConnection(DatabaseHelper.DbConn);
            await con.OpenAsync(ct);

            // حذف ردیف‌های قبلی این منبع
            using (var cmd = new SqlCommand(
                "DELETE FROM [ListPrice] WHERE [SourceFile] = @s", con))
            {
                cmd.Parameters.AddWithValue("@s", sourceKey);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // درج دسته‌ای سریع
            using var bulk = new SqlBulkCopy(con, SqlBulkCopyOptions.TableLock, null)
            {
                DestinationTableName = "[ListPrice]",
                BatchSize            = 2000,
                BulkCopyTimeout      = 120
            };
            bulk.ColumnMappings.Add("SourceFile", "SourceFile");
            bulk.ColumnMappings.Add("NamKala",    "NamKala");
            bulk.ColumnMappings.Add("Price",      "Price");
            await bulk.WriteToServerAsync(dt, ct);

            return dt.Rows.Count;
        }

        // ── خواندن اکسل ─────────────────────────────────────────

        private static List<(string? NamKala, string? Price)> ReadExcel(string path)
        {
            var result = new List<(string?, string?)>();

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var wb = new XLWorkbook(fs);
            var ws = wb.Worksheet(1);

            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            int lastRow = ws.LastRowUsed()?.RowNumber()    ?? 0;
            if (lastRow < 2) return result;

            // جستجوی ستون‌های نام و قیمت در هدر ردیف اول
            int colNam = -1, colPrice = -1;
            for (int c = 1; c <= lastCol; c++)
            {
                string h = TextNormalizer.NormalizeHeader(ws.Cell(1, c).GetString());
                if (colNam == -1 &&
                    (h.Contains("نام") || h.Contains("کالا") || h.Contains("كالا")))
                {
                    colNam = c;
                }
                else if (colPrice == -1 &&
                    (h.Contains("قیمت") || h.Contains("قيمت") ||
                     h.Contains("price", StringComparison.OrdinalIgnoreCase)))
                {
                    colPrice = c;
                }
            }
            // اگر هدر مناسب پیدا نشد، ستون اول=نام، دوم=قیمت
            if (colNam   == -1 && lastCol >= 1) colNam   = 1;
            if (colPrice == -1 && lastCol >= 2) colPrice = 2;

            for (int r = 2; r <= lastRow; r++)
            {
                string? nam = colNam > 0
                    ? TextNormalizer.NormalizeText(ws.Cell(r, colNam).GetString())
                    : null;
                string? price = colPrice > 0
                    ? ws.Cell(r, colPrice).GetString()?.Trim()
                    : null;

                if (string.IsNullOrWhiteSpace(nam) && string.IsNullOrWhiteSpace(price))
                    continue;

                result.Add((nam, price));
            }

            return result;
        }
    }
}
