using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace AnbarManager
{
    public static class DatabaseHelper
    {
        private const string MasterConn =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True;";

        public const string DbConn =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=AnbarDB;Integrated Security=True;TrustServerCertificate=True;";

        // ══════════════════════════════════════════════════════
        //  ساخت دیتابیس
        // ══════════════════════════════════════════════════════

        public static void EnsureDatabase()
        {
            using var con = new SqlConnection(MasterConn);
            con.Open();
            Exec(con, "IF NOT EXISTS (SELECT name FROM sys.databases WHERE name=N'AnbarDB')" +
                      " CREATE DATABASE AnbarDB;");
        }

        // ══════════════════════════════════════════════════════
        //  ساخت / به‌روزرسانی جداول (auto-migration)
        // ══════════════════════════════════════════════════════

        public static void EnsureAllTables(IEnumerable<TableSetting> tables)
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            foreach (var t in tables)
                EnsureTable(con, t);
        }

        private static void EnsureTable(SqlConnection con, TableSetting t)
        {
            if (t.Columns.Count == 0) return;

            // ساخت جدول اگر وجود ندارد
            var colDefs = t.Columns.Select(c =>
                $"[{c.DbColumn}] {SqlType(c.DataType)} NULL");
            Exec(con, $@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name=N'{t.TableName}')
                CREATE TABLE [{t.TableName}] (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    {string.Join(",\n                    ", colDefs)}
                );");

            // افزودن ستون‌های جدید به جدول موجود (migration ایمن)
            foreach (var c in t.Columns)
                Exec(con, $@"
                    IF NOT EXISTS (
                        SELECT * FROM sys.columns
                        WHERE object_id=OBJECT_ID(N'{t.TableName}') AND name=N'{c.DbColumn}')
                    ALTER TABLE [{t.TableName}] ADD [{c.DbColumn}] {SqlType(c.DataType)} NULL;");
        }

        // ══════════════════════════════════════════════════════
        //  Import جنریک (انبار، فروش، خرید، برگشت‌ها)
        // ══════════════════════════════════════════════════════

        public static async Task<int> ImportAsync(
            TableSetting table,
            List<Dictionary<string, object?>> rows,
            bool replaceMode,
            CancellationToken ct)
        {
            if (rows.Count == 0) return 0;

            List<Dictionary<string, object?>> toInsert;

            if (replaceMode)
            {
                // حذف همه داده‌های قبلی
                using (var con = new SqlConnection(DbConn))
                {
                    await con.OpenAsync(ct);
                    Exec(con, $"DELETE FROM [{table.TableName}];");
                }
                toInsert = rows;
            }
            else
            {
                // فیلتر ردیف‌های تکراری
                var existingKeys = await GetExistingKeysAsync(table, ct);
                toInsert = rows
                    .Where(r => !existingKeys.Contains(
                        DynamicImporter.CompositeKey(r, table.Columns)))
                    .ToList();
            }

            if (toInsert.Count == 0) return 0;

            // ساخت DataTable
            var dt = new DataTable();
            foreach (var col in table.Columns)
                dt.Columns.Add(col.DbColumn,
                    col.DataType == "Decimal" ? typeof(decimal) : typeof(string));

            foreach (var row in toInsert)
            {
                var dr = dt.NewRow();
                foreach (var col in table.Columns)
                {
                    if (row.TryGetValue(col.DbColumn, out var v) && v != null)
                        dr[col.DbColumn] = v;
                    else
                        dr[col.DbColumn] = DBNull.Value;
                }
                dt.Rows.Add(dr);
            }

            // Bulk insert سریع
            using var con2 = new SqlConnection(DbConn);
            await con2.OpenAsync(ct);
            using var bulk = new SqlBulkCopy(con2,
                SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.FireTriggers, null)
            {
                DestinationTableName = $"[{table.TableName}]",
                BatchSize            = 2000,
                BulkCopyTimeout      = 120
            };
            foreach (DataColumn col in dt.Columns)
                bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);

            await bulk.WriteToServerAsync(dt, ct);

            // محاسبه JamHarSatr = Meghdad × Fi برای جداول فروش/خرید/برگشت
            bool hasSalesCols = table.Columns.Any(c => c.DbColumn == "JamHarSatr")
                             && table.Columns.Any(c => c.DbColumn == "Meghdad")
                             && table.Columns.Any(c => c.DbColumn == "Fi");
            if (hasSalesCols)
            {
                Exec(con2, $@"UPDATE [{table.TableName}]
                              SET JamHarSatr = ISNULL(CAST(Meghdad AS DECIMAL(18,4)),0)
                                            * ISNULL(CAST(Fi       AS DECIMAL(18,4)),0)");
                // بازمحاسبه جمع فاکتور برای این جدول
                await RecalculateFaktorJamForTableAsync(con2, table.TableName, ct);
            }

            return toInsert.Count;
        }

        // ── محاسبه JamHarSatr برای تمام جداول تراکنشی (اجرا در startup) ──
        public static async Task RecalculateAllJamHarSatrAsync(CancellationToken ct = default)
        {
            var tables = new[]
            {
                "Kharid", "Forosh", "Bkharid", "BForosh",
                "KharidPY", "ForoshPY", "BkharidPY", "BForoshPY"
            };
            try
            {
                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);
                foreach (var tbl in tables)
                {
                    // فقط اگر جدول وجود دارد
                    using var chk = new SqlCommand(
                        "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
                    chk.Parameters.AddWithValue("@t", tbl);
                    if (await chk.ExecuteScalarAsync(ct) == null) continue;

                    // همه ردیف‌ها — بدون شرط — تا داده‌های قدیمی هم fix شوند
                    using var upd = new SqlCommand($@"
                        UPDATE [{tbl}]
                        SET    JamHarSatr = ISNULL(CAST(Meghdad AS DECIMAL(18,4)), 0)
                                          * ISNULL(CAST(Fi       AS DECIMAL(18,4)), 0)
                        WHERE  JamHarSatr IS NULL
                            OR CAST(JamHarSatr AS DECIMAL(18,4)) = 0", con);
                    upd.CommandTimeout = 120;
                    await upd.ExecuteNonQueryAsync(ct);
                }
                // پس از تکمیل JamHarSatr، جمع فاکتور را هم بازمحاسبه کن
                foreach (var tbl in tables)
                    await RecalculateFaktorJamForTableAsync(con, tbl, ct);
            }
            catch { }
        }

        // ── نگاشت نام جدول → نوع تراکنش (برای FaktorJam) ────
        private static readonly Dictionary<string, string> _nowTypeMap =
            new(StringComparer.OrdinalIgnoreCase)
        {
            ["Kharid"]    = "خرید",
            ["Forosh"]    = "فروش",
            ["Bkharid"]   = "برگشت از خرید",
            ["BForosh"]   = "برگشت از فروش",
            ["KharidPY"]  = "خرید (سال قبل)",
            ["ForoshPY"]  = "فروش (سال قبل)",
            ["BkharidPY"] = "برگشت از خرید (سال قبل)",
            ["BForoshPY"] = "برگشت از فروش (سال قبل)",
        };

        // ── ساخت جدول FaktorJam ──────────────────────────────
        /// <summary>
        /// جمع فاکتور = مجموع JamHarSatr به ازای (ShomareFactur + NamTarafHesab + NowType)
        /// این ترکیب سه‌گانه ضمانت می‌کند:
        ///   • شماره فاکتور یکسان برای اشخاص مختلف = ردیف جداگانه
        ///   • شماره فاکتور یکسان در فروش و برگشت‌از‌فروش = ردیف جداگانه
        /// </summary>
        public static void EnsureFaktorJamTable()
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            Exec(con, @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name=N'FaktorJam')
                CREATE TABLE [FaktorJam] (
                    Id            INT IDENTITY(1,1) PRIMARY KEY,
                    ShomareFactur NVARCHAR(100) NULL,
                    NamTarafHesab NVARCHAR(255) NULL,
                    NowType       NVARCHAR(60)  NULL,
                    JamFaktor     DECIMAL(18,4) NULL
                );");
            Exec(con, @"
                IF NOT EXISTS (
                    SELECT * FROM sys.indexes
                    WHERE name=N'IX_FaktorJam_Key'
                      AND object_id=OBJECT_ID(N'FaktorJam'))
                CREATE INDEX [IX_FaktorJam_Key]
                    ON [FaktorJam] (ShomareFactur, NamTarafHesab, NowType);");
        }

        // ── بازمحاسبه FaktorJam برای یک جدول (private) ──────
        private static async Task RecalculateFaktorJamForTableAsync(
            SqlConnection con, string tableName, CancellationToken ct)
        {
            if (!_nowTypeMap.TryGetValue(tableName, out var nowType)) return;

            // بررسی وجود جدول مبدا
            using var chk = new SqlCommand(
                "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
            chk.Parameters.AddWithValue("@t", tableName);
            if (await chk.ExecuteScalarAsync(ct) == null) return;

            // بررسی وجود جدول FaktorJam
            using var chk2 = new SqlCommand(
                "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'FaktorJam'", con);
            if (await chk2.ExecuteScalarAsync(ct) == null) return;

            // حذف داده‌های قدیمی این نوع + درج مجدد با گروه‌بندی
            using var cmd = new SqlCommand($@"
                DELETE FROM [FaktorJam] WHERE NowType = @nt;

                INSERT INTO [FaktorJam] (ShomareFactur, NamTarafHesab, NowType, JamFaktor)
                SELECT
                    CAST(ShomareFactur AS NVARCHAR(100)),
                    CAST(NamTarafHesab AS NVARCHAR(255)),
                    @nt,
                    SUM(ISNULL(CAST(JamHarSatr AS DECIMAL(18,4)), 0))
                FROM [{tableName}]
                WHERE ShomareFactur IS NOT NULL
                  AND LTRIM(RTRIM(CAST(ShomareFactur AS NVARCHAR(200)))) <> N''
                GROUP BY
                    CAST(ShomareFactur AS NVARCHAR(100)),
                    CAST(NamTarafHesab AS NVARCHAR(255));", con);
            cmd.Parameters.AddWithValue("@nt", nowType);
            cmd.CommandTimeout = 120;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // ── بازمحاسبه FaktorJam برای همه جداول (public) ──────
        public static async Task RecalculateAllFaktorJamAsync(CancellationToken ct = default)
        {
            try
            {
                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);
                foreach (var tbl in _nowTypeMap.Keys)
                    await RecalculateFaktorJamForTableAsync(con, tbl, ct);
            }
            catch { }
        }

        // ── کمکی: خواندن کلیدهای موجود در جدول ──────────────

        private static async Task<HashSet<string>> GetExistingKeysAsync(
            TableSetting table, CancellationToken ct)
        {
            var keyCols = table.Columns.Where(c => c.IsKey).ToList();
            if (keyCols.Count == 0) return new HashSet<string>();

            // decimal columns → CAST to DECIMAL(18,4) first so we get "1234.5000" matching C#'s F4
            string expr = string.Join(" + N'|' + ",
                keyCols.Select(c =>
                    c.DataType == "Decimal"
                        ? $"ISNULL(CAST(CAST([{c.DbColumn}] AS DECIMAL(18,4)) AS NVARCHAR(MAX)),N'')"
                        : $"ISNULL(CAST([{c.DbColumn}] AS NVARCHAR(MAX)),N'')"));

            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);
            using var cmd = new SqlCommand(
                $"SELECT {expr} FROM [{table.TableName}]", con);
            using var rdr = await cmd.ExecuteReaderAsync(ct);
            while (await rdr.ReadAsync(ct))
            {
                var v = rdr[0]?.ToString();
                if (!string.IsNullOrEmpty(v)) set.Add(v);
            }
            return set;
        }

        // ══════════════════════════════════════════════════════
        //  کمکی‌های خصوصی
        // ══════════════════════════════════════════════════════

        // ══════════════════════════════════════════════════════
        //  جستجوی کالا در جدول انبار
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// جستجوی چند-توکنی فقط در ستون NamKala جدول انبار.
        /// هر فاصله در ورودی یک توکن جدید می‌سازد؛ هر توکن باید به‌عنوان substring
        /// در NamKala باشد (AND). جستجو در ستون‌های پنهان (KodKala، GrohAsli و ...) انجام
        /// نمی‌شود تا نتایج نامربوط برنگردند.
        /// مثال: "6205 rs"  → نام کالاهایی که هم «6205» هم «rs» دارند.
        ///        "c3skf"   → نام کالاهایی که «c3skf» را به‌صورت پیوسته دارند
        ///                    (با "C3-SKF" که dash دارد match نمی‌کند).
        /// </summary>
        public static async Task<DataTable> SearchAnbarAsync(
            string searchTerm,
            TableSetting anbarTable,
            CancellationToken ct = default)
        {
            var dt = new DataTable();
            if (anbarTable.Columns.Count == 0) return dt;

            string selectList = string.Join(", ",
                anbarTable.Columns.Select(c => $"[{c.DbColumn}]"));

            // تقسیم فقط با فاصله — هر کلمه یک توکن مستقل است
            var tokens = (searchTerm ?? "")
                .Split(new[] { ' ', '\t', '　' },
                       StringSplitOptions.RemoveEmptyEntries)
                .Select(t => TextNormalizer.NormalizeText(t))
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string sql;
            var parameters = new List<(string Name, string Value)>();

            if (tokens.Count == 0)
            {
                sql = $"SELECT TOP 3000 {selectList} FROM [{anbarTable.TableName}]";
            }
            else
            {
                // فقط NamKala جستجو می‌شود — جستجو در KodKala و سایر ستون‌ها نتایج نامربوط می‌دهد
                var tokenConditions = new List<string>();
                for (int i = 0; i < tokens.Count; i++)
                {
                    string p = $"@t{i}";
                    parameters.Add((p, $"%{tokens[i]}%"));
                    tokenConditions.Add($"([NamKala] LIKE {p})");
                }

                string where = string.Join(" AND ", tokenConditions);
                sql = $"SELECT {selectList} FROM [{anbarTable.TableName}] WHERE {where}";
            }

            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);
            using var cmd = new SqlCommand(sql, con) { CommandTimeout = 30 };
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value);

            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>
        /// عبارت SQL برای نرمال‌سازی ستون جهت جستجوی کلمه‌ای:
        /// جداکننده‌های رایج (- / . _ , ( ) ; :) به فاصله تبدیل شده و
        /// یک فاصله در ابتدا و انتها اضافه می‌شود تا کلمه اول/آخر هم match شود.
        /// (این متد برای استفاده‌های آینده نگه‌داشته شده)
        /// </summary>
        private static string WordNormSql(string colName) =>
            $"' ' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(" +
            $"ISNULL([{colName}],'')," +
            $"'-',' '),'/',' '),'.',' '),'_',' '),'(',' '),')',' '),',',' '),';',' '),':',' ') + ' '";

        // ══════════════════════════════════════════════════════
        //  جدول لیست قیمت
        // ══════════════════════════════════════════════════════


        public static void EnsureListPriceTable()
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            // ساخت جدول (اگر وجود ندارد)
            Exec(con, @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name=N'ListPrice')
                CREATE TABLE [ListPrice] (
                    Id         INT IDENTITY(1,1) PRIMARY KEY,
                    SourceFile NVARCHAR(200) NULL,
                    NamKala    NVARCHAR(500) NULL,
                    Price      NVARCHAR(200) NULL
                );");
            // migration ایمن: افزودن ستون‌های احتمالاً جدید
            Exec(con, @"
                IF NOT EXISTS (SELECT * FROM sys.columns
                    WHERE object_id=OBJECT_ID(N'ListPrice') AND name=N'SourceFile')
                ALTER TABLE [ListPrice] ADD SourceFile NVARCHAR(200) NULL;
                IF NOT EXISTS (SELECT * FROM sys.columns
                    WHERE object_id=OBJECT_ID(N'ListPrice') AND name=N'NamKala')
                ALTER TABLE [ListPrice] ADD NamKala NVARCHAR(500) NULL;
                IF NOT EXISTS (SELECT * FROM sys.columns
                    WHERE object_id=OBJECT_ID(N'ListPrice') AND name=N'Price')
                ALTER TABLE [ListPrice] ADD Price NVARCHAR(200) NULL;");
        }

        // ══════════════════════════════════════════════════════
        //  تاریخچه لیست قیمت
        // ══════════════════════════════════════════════════════

        public static void EnsureListPriceHistoryTable()
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            Exec(con, @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name=N'ListPriceHistory')
                CREATE TABLE [ListPriceHistory] (
                    Id           INT IDENTITY(1,1) PRIMARY KEY,
                    SnapshotId   NVARCHAR(40)  NOT NULL,
                    SnapshotDate DATETIME      NOT NULL,
                    SourceKey    NVARCHAR(200) NULL,
                    NamKala      NVARCHAR(500) NULL,
                    Price        NVARCHAR(200) NULL
                );");
        }

        /// <summary>
        /// ردیف‌های فعلی یک منبع را در تاریخچه ذخیره می‌کند (قبل از بروزرسانی).
        /// اگر داده‌ای نباشد هیچ کاری نمی‌کند.
        /// </summary>
        public static async Task TakeSnapshotAsync(
            string sourceKey, string snapshotId, DateTime snapshotDate,
            CancellationToken ct)
        {
            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);

            // بررسی وجود داده
            int count;
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM [ListPrice] WHERE [SourceFile]=@s", con))
            {
                cmd.Parameters.AddWithValue("@s", sourceKey);
                count = (int)(await cmd.ExecuteScalarAsync(ct) ?? 0);
            }
            if (count == 0) return;

            // کپی به تاریخچه
            using var ins = new SqlCommand(@"
                INSERT INTO [ListPriceHistory] (SnapshotId, SnapshotDate, SourceKey, NamKala, Price)
                SELECT @sid, @dt, SourceFile, NamKala, Price
                FROM   [ListPrice]
                WHERE  [SourceFile] = @s", con);
            ins.Parameters.AddWithValue("@sid", snapshotId);
            ins.Parameters.AddWithValue("@dt",  snapshotDate);
            ins.Parameters.AddWithValue("@s",   sourceKey);
            await ins.ExecuteNonQueryAsync(ct);
        }

        /// <summary>لیست snapshot‌ها را برمی‌گرداند (برای فرم تاریخچه).</summary>
        public static async Task<DataTable> GetHistorySnapshotsAsync(
            CancellationToken ct = default)
        {
            var dt = new DataTable();
            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);
            using var cmd = new SqlCommand(@"
                SELECT SnapshotId,
                       MAX(SnapshotDate) AS SnapshotDate,
                       SourceKey,
                       COUNT(*)          AS [RowCount]
                FROM   [ListPriceHistory]
                GROUP  BY SnapshotId, SourceKey
                ORDER  BY MAX(SnapshotDate) DESC", con);
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>ردیف‌های یک snapshot را به جدول ListPrice بازمی‌گرداند.</summary>
        public static async Task RestoreSnapshotAsync(
            string snapshotId, string sourceKey, CancellationToken ct)
        {
            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);

            using (var del = new SqlCommand(
                "DELETE FROM [ListPrice] WHERE [SourceFile]=@s", con))
            {
                del.Parameters.AddWithValue("@s", sourceKey);
                await del.ExecuteNonQueryAsync(ct);
            }
            using var ins = new SqlCommand(@"
                INSERT INTO [ListPrice] (SourceFile, NamKala, Price)
                SELECT SourceKey, NamKala, Price
                FROM   [ListPriceHistory]
                WHERE  SnapshotId = @sid", con);
            ins.Parameters.AddWithValue("@sid", snapshotId);
            await ins.ExecuteNonQueryAsync(ct);
        }

        /// <summary>یک snapshot را از تاریخچه حذف می‌کند.</summary>
        public static async Task DeleteSnapshotAsync(string snapshotId, CancellationToken ct)
        {
            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);
            using var cmd = new SqlCommand(
                "DELETE FROM [ListPriceHistory] WHERE SnapshotId=@sid", con);
            cmd.Parameters.AddWithValue("@sid", snapshotId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        /// <summary>
        /// جستجوی توکنی در جدول ListPrice — ستون NamKala.
        /// هر توکن باید در NamKala باشد (AND).
        /// بدون فیلتر: حداکثر ۲۰۰۰ ردیف برمی‌گرداند.
        /// </summary>
        public static async Task<DataTable> SearchListPriceAsync(
            string searchTerm, CancellationToken ct = default)
        {
            var dt = new DataTable();

            var tokens = (searchTerm ?? "")
                .Split(new[] { ' ', '\t', '　' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => TextNormalizer.NormalizeText(t))
                .Where(t => !string.IsNullOrEmpty(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string sql;
            var parameters = new List<(string Name, string Value)>();

            if (tokens.Count == 0)
            {
                sql = @"SELECT TOP 2000 SourceFile, NamKala, Price
                        FROM   [ListPrice]
                        ORDER  BY SourceFile, NamKala";
            }
            else
            {
                var conditions = new List<string>();
                for (int i = 0; i < tokens.Count; i++)
                {
                    string p = $"@p{i}";
                    parameters.Add((p, $"%{tokens[i]}%"));
                    conditions.Add($"([NamKala] LIKE {p})");
                }
                string where = string.Join(" AND ", conditions);
                sql = $@"SELECT SourceFile, NamKala, Price
                         FROM   [ListPrice]
                         WHERE  {where}
                         ORDER  BY SourceFile, NamKala";
            }

            using var con = new SqlConnection(DbConn);
            await con.OpenAsync(ct);
            using var cmd = new SqlCommand(sql, con) { CommandTimeout = 30 };
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value);

            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        private static string SqlType(string dataType) =>
            dataType == "Decimal" ? "DECIMAL(18,4)" : "NVARCHAR(500)";

        /// <summary>
        /// تاریخچه خرید یا فروش یک کالا از جدول مشخص‌شده.
        /// نتیجه بر حسب تاریخ نزولی مرتب می‌شود.
        /// </summary>
        public static async Task<System.Data.DataTable> GetItemHistoryAsync(
            string kodKala, string namKala, string tableName, CancellationToken ct = default)
        {
            var dt = new System.Data.DataTable();
            if (string.IsNullOrEmpty(tableName)) return dt;
            if (string.IsNullOrEmpty(kodKala) && string.IsNullOrEmpty(namKala)) return dt;
            try
            {
                // جستجو با KodKala و NamKala هر دو — در صورتی که یکی مطابقت نداشت دیگری پیدا کند
                string sql = $@"SELECT [ShomareFactur],[TarikhFactor],[NamTarafHesab],[Fi],[Meghdad]
                                FROM   [{tableName}]
                                WHERE  ([KodKala] = @kod AND @kod <> N'')
                                    OR ([NamKala]  = @nam AND @nam <> N'')
                                ORDER  BY [TarikhFactor] DESC";
                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);
                using var cmd = new SqlCommand(sql, con) { CommandTimeout = 30 };
                cmd.Parameters.AddWithValue("@kod", kodKala ?? "");
                cmd.Parameters.AddWithValue("@nam", namKala ?? "");
                using var adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            catch { }
            return dt;
        }

        /// <summary>
        /// گردش کالا: همه تراکنش‌ها از ۸ جدول (خرید، فروش، برگشت‌ها — امسال و سال قبل).
        /// فقط جداولی که در DB وجود دارند UNION می‌شوند.
        /// </summary>
        public static async Task<DataTable> GetGardeshKalaAsync(
            string? term      = null,
            bool srchKala     = true,
            bool srchTaraf    = false,
            bool srchFactur   = false,
            bool srchJam      = false,
            bool srchFi       = false,
            CancellationToken ct = default)
        {
            var dt = new DataTable();
            try
            {
                var words = (term ?? "")
                    .Split(new[] { ' ', '\t', '　' }, StringSplitOptions.RemoveEmptyEntries);

                // ستون‌هایی که باید جستجو شوند
                var colExprs = new List<string>();
                if (srchKala)   colExprs.Add("NamKala");
                if (srchTaraf)  colExprs.Add("NamTarafHesab");
                if (srchFactur) colExprs.Add("CAST(ShomareFactur AS NVARCHAR(100))");
                if (srchJam)    colExprs.Add("CAST(JamHarSatr    AS NVARCHAR(50))");
                if (srchFi)     colExprs.Add("CAST(Fi            AS NVARCHAR(50))");
                // اگر هیچ‌کدام انتخاب نشده، همه را بگرد
                if (colExprs.Count == 0) colExprs.Add("NamKala");

                string wordCond = "";
                if (words.Length > 0)
                {
                    var perWord = words.Select((w, i) =>
                    {
                        string orParts = string.Join(" OR ", colExprs.Select(c => $"{c} LIKE @w{i}"));
                        return $"({orParts})";
                    });
                    wordCond = "AND " + string.Join(" AND ", perWord);
                }

                var tables = new (string Name, string NowType)[]
                {
                    ("Kharid",    "خرید"),
                    ("Forosh",    "فروش"),
                    ("Bkharid",   "برگشت خرید"),
                    ("BForosh",   "برگشت فروش"),
                    ("KharidPY",  "خرید  (سال قبل)"),
                    ("ForoshPY",  "فروش  (سال قبل)"),
                    ("BkharidPY", "برگشت خرید (سال قبل)"),
                    ("BForoshPY", "برگشت فروش (سال قبل)"),
                };

                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);

                var parts = new List<string>();
                foreach (var (name, nowType) in tables)
                {
                    using var chk = new SqlCommand(
                        "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
                    chk.Parameters.AddWithValue("@t", name);
                    bool exists = (await chk.ExecuteScalarAsync(ct)) != null;
                    if (!exists) continue;

                    parts.Add($@"
                        SELECT TarikhFactor, NamTarafHesab, NamKala,
                               Meghdad, Fi, JamHarSatr, ShomareFactur,
                               N'{nowType}' AS NowType
                        FROM   [{name}]
                        WHERE  1=1 {wordCond}");
                }

                if (parts.Count == 0) return dt;

                string sql = $@"
                    SELECT TOP 1000 * FROM (
                        {string.Join(" UNION ALL ", parts)}
                    ) sub
                    ORDER BY TarikhFactor DESC, ShomareFactur DESC";

                using var cmd = new SqlCommand(sql, con) { CommandTimeout = 60 };
                for (int i = 0; i < words.Length; i++)
                    cmd.Parameters.AddWithValue($"@w{i}", $"%{words[i]}%");
                using var adapter = new SqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            catch { }
            return dt;
        }

        /// <summary>
        /// موجودیِ فعلیِ کالاها از جدول anbar (NamKala → موجودیِ عددی).
        /// کلِ جدول anbar یک‌بار اسکن می‌شود (بدون محدودیتِ تعداد).
        /// پارامتر namKalaList فقط برای سازگاریِ امضاست؛ نگاشتِ کامل برگردانده می‌شود.
        /// </summary>
        public static async Task<Dictionary<string, decimal>> GetMojodiMapAsync(
            IEnumerable<string> namKalaList, CancellationToken ct = default)
        {
            var map = new Dictionary<string, decimal>(StringComparer.Ordinal);
            try
            {
                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'anbar'", con);
                if (await chk.ExecuteScalarAsync(ct) == null) return map;

                using var cmd = new SqlCommand(
                    "SELECT NamKala, Mojodi FROM [anbar]", con) { CommandTimeout = 60 };
                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                {
                    var nm = rdr["NamKala"]?.ToString()?.Trim() ?? "";
                    if (nm.Length == 0) continue;
                    map[nm] = ParseFlexibleDecimal(rdr["Mojodi"]?.ToString());
                }
            }
            catch { }
            return map;
        }

        /// <summary>تبدیل رشتهٔ عددی (با ارقام فارسی/عربی و جداکننده) به decimal.</summary>
        public static decimal ParseFlexibleDecimal(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0m;
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s)
            {
                if (ch >= '۰' && ch <= '۹')      sb.Append((char)('0' + (ch - '۰')));
                else if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
                else sb.Append(ch);
            }
            var ss = sb.ToString().Replace(",", "").Replace("٬", "").Trim();
            return decimal.TryParse(ss, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0m;
        }

        /// <summary>مجموع تعداد (Meghdad) و میانگین فی برای یک کالا در یک جدول.</summary>
        public static async Task<(decimal TotalQty, decimal AvgFi)> GetTableStatsAsync(
            string tableName, string kodKala, string namKala, CancellationToken ct = default)
        {
            try
            {
                string sql = $@"
                    SELECT
                        ISNULL(SUM(CAST(Meghdad AS DECIMAL(18,4))), 0) AS TotalQty,
                        ISNULL(AVG(CAST(Fi       AS DECIMAL(18,4))), 0) AS AvgFi
                    FROM [{tableName}]
                    WHERE ([KodKala] = @kod AND @kod <> N'')
                       OR ([NamKala]  = @nam AND @nam <> N'')";
                using var con = new SqlConnection(DbConn);
                await con.OpenAsync(ct);
                using var cmd = new SqlCommand(sql, con) { CommandTimeout = 30 };
                cmd.Parameters.AddWithValue("@kod", kodKala ?? "");
                cmd.Parameters.AddWithValue("@nam", namKala ?? "");
                using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                    return (reader.GetDecimal(0), reader.GetDecimal(1));
            }
            catch { }
            return (0, 0);
        }

        // ══════════════════════════════════════════════════════
        //  جدول قیمت تلفنی
        // ══════════════════════════════════════════════════════

        public static void EnsurePhonePriceTable()
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            Exec(con, @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name=N'PhonePrice')
                CREATE TABLE [PhonePrice] (
                    Id             INT IDENTITY(1,1) PRIMARY KEY,
                    Tarikh         NVARCHAR(50)  NULL,
                    NamKala        NVARCHAR(500) NULL,
                    FiKharid       NVARCHAR(200) NULL,
                    NamForoshandeh NVARCHAR(200) NULL,
                    QimatDolar     NVARCHAR(200) NULL
                );");
        }

        public static DataTable GetPhonePrices()
        {
            var dt = new DataTable();
            using var con = new SqlConnection(DbConn);
            con.Open();
            using var cmd = new SqlCommand(
                "SELECT Id, Tarikh, NamKala, FiKharid, NamForoshandeh, QimatDolar " +
                "FROM [PhonePrice] ORDER BY Tarikh DESC, Id DESC", con);
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>آخرین n ردیف از قیمت تلفنی — فقط ردیف‌هایی که نام کالا دارند.
        /// اگر term داده شود روی NamKala فیلتر LIKE می‌شود.</summary>
        public static DataTable GetRecentPhonePrices(int n = 5, string? term = null)
        {
            var dt = new DataTable();
            using var con = new SqlConnection(DbConn);
            con.Open();

            bool hasTerm = !string.IsNullOrWhiteSpace(term);
            string sql =
                "SELECT TOP (@n) Tarikh, NamKala, FiKharid, NamForoshandeh, QimatDolar " +
                "FROM [PhonePrice] " +
                "WHERE NULLIF(LTRIM(RTRIM(NamKala)), '') IS NOT NULL " +
                (hasTerm ? "AND NamKala LIKE @term " : "") +
                "ORDER BY Tarikh DESC, Id DESC";

            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@n", n);
            if (hasTerm)
                cmd.Parameters.AddWithValue("@term", "%" + term!.Trim() + "%");
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        public static void InsertPhonePriceRow(string tarikh, string namKala,
            string fiKharid, string namForoshandeh, string qimatDolar)
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            using var cmd = new SqlCommand(@"
                INSERT INTO [PhonePrice] (Tarikh, NamKala, FiKharid, NamForoshandeh, QimatDolar)
                VALUES (@t, @n, @f, @nf, @qd)", con);
            cmd.Parameters.AddWithValue("@t",  NvStr(tarikh));
            cmd.Parameters.AddWithValue("@n",  NvStr(namKala));
            cmd.Parameters.AddWithValue("@f",  NvStr(fiKharid));
            cmd.Parameters.AddWithValue("@nf", NvStr(namForoshandeh));
            cmd.Parameters.AddWithValue("@qd", NvStr(qimatDolar));
            cmd.ExecuteNonQuery();
        }

        public static void UpdatePhonePriceRow(int id, string tarikh, string namKala,
            string fiKharid, string namForoshandeh, string qimatDolar)
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            using var cmd = new SqlCommand(@"
                UPDATE [PhonePrice]
                   SET Tarikh=@t, NamKala=@n, FiKharid=@f, NamForoshandeh=@nf, QimatDolar=@qd
                 WHERE Id=@id", con);
            cmd.Parameters.AddWithValue("@t",  NvStr(tarikh));
            cmd.Parameters.AddWithValue("@n",  NvStr(namKala));
            cmd.Parameters.AddWithValue("@f",  NvStr(fiKharid));
            cmd.Parameters.AddWithValue("@nf", NvStr(namForoshandeh));
            cmd.Parameters.AddWithValue("@qd", NvStr(qimatDolar));
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        public static void DeletePhonePriceRow(int id)
        {
            using var con = new SqlConnection(DbConn);
            con.Open();
            using var cmd = new SqlCommand("DELETE FROM [PhonePrice] WHERE Id=@id", con);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        private static object NvStr(string? s) =>
            string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s!.Trim();

        private static void Exec(SqlConnection con, string sql)
        {
            using var cmd = new SqlCommand(sql, con);
            cmd.ExecuteNonQuery();
        }
    }
}
