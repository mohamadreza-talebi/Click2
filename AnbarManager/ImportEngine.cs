using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnbarManager
{
    public enum ImportStatus { Pending, Running, Success, FileNotFound, Error }

    public class ImportResult
    {
        public TableSetting Table     { get; }
        public ImportStatus Status    { get; set; } = ImportStatus.Pending;
        public int          TotalRead { get; set; }
        public int          Inserted  { get; set; }
        public int          Skipped   => TotalRead - Inserted;
        public string?      Error     { get; set; }

        public ImportResult(TableSetting table) => Table = table;

        public string StatusText => Status switch
        {
            ImportStatus.Pending      => "—",
            ImportStatus.Running      => "⏳ در حال پردازش...",
            ImportStatus.Success      => $"✓ {Inserted} ردیف جدید",
            ImportStatus.FileNotFound => "⚠ فایل پیدا نشد",
            ImportStatus.Error        => "✗ خطا",
            _                         => ""
        };
    }

    public static class ImportEngine
    {
        public static async Task RunAllAsync(
            string folderPath,
            IReadOnlyList<TableSetting> tables,
            bool replaceMode,
            IProgress<ImportResult> progress,
            CancellationToken ct = default)
        {
            foreach (var table in tables)
            {
                ct.ThrowIfCancellationRequested();

                var result = new ImportResult(table) { Status = ImportStatus.Running };
                progress.Report(result);

                string filePath = Path.Combine(folderPath, table.ExcelFile);
                if (!File.Exists(filePath))
                {
                    result.Status = ImportStatus.FileNotFound;
                    progress.Report(result);
                    continue;
                }

                try
                {
                    // خواندن اکسل (CPU-bound → thread pool)
                    var rows = await Task.Run(
                        () => DynamicImporter.ReadExcel(filePath, table.Columns), ct);
                    result.TotalRead = rows.Count;

                    // درج در دیتابیس (I/O-bound → async)
                    result.Inserted = await DatabaseHelper.ImportAsync(
                        table, rows, replaceMode, ct);

                    result.Status = ImportStatus.Success;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    result.Status = ImportStatus.Error;
                    result.Error  = ex.Message;
                }

                progress.Report(result);
            }
        }
    }
}
