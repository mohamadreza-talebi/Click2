using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnbarManager
{
    partial class MainForm
    {
        // ════════════════════════════════════════════════════════
        //  مدل نود برای درخت معین اشخاص
        // ════════════════════════════════════════════════════════
        private class LedgerNode
        {
            public string Key         = "";
            public string Description = "";
            public string DateStr     = "";  // رشته شمسی (برای مرتب‌سازی)
            public string TypeName    = "";
            public decimal Debit      = 0;   // بدهکار
            public decimal Credit     = 0;   // بستانکار
            public decimal Discount   = 0;   // تخفیف
            public decimal Balance    = 0;   // مانده (محاسبه بعدی)
            public bool IsParent      = true;
            public bool IsExpanded    = false;
            public bool    DiscIsCredit = false;// تخفیف سمت بستانکار است؟ (برای اسناد نقدی)
            public List<LedgerNode> Children = new();
        }

        // ════════════════════════════════════════════════════════
        //  فیلدهای UI صفحه معین اشخاص
        // ════════════════════════════════════════════════════════
        private bool           _moayanPageBuilt    = false;
        private SplitContainer splitMoayan = null!;
        private TextBox        txtMoayanSearch = null!;
        private ListView       lvwMoayanPersons = null!;
        private CheckBox       chkMoayanForosh = null!, chkMoayanKharid = null!;
        private CheckBox       chkMoayanBForosh = null!, chkMoayanBkharid = null!;
        private CheckBox       chkMoayanDaryafti = null!, chkMoayanPardakhti = null!;
        private TextBox        txtMoayanDateFrom = null!, txtMoayanDateTo = null!;
        private Button         btnMoayanLoad = null!;
        private ListView       lvwMoayanLedger = null!;
        // نوار نام شخص انتخاب‌شده (بالای پنل دفتر)
        private Label          lblMoayanSelectedPerson = null!;
        // برچسب‌های اطلاعات طرف حساب (پایین پنل دفتر)
        private Label          lblMoayanInfoAdres = null!;
        private Label          lblMoayanInfoMobile = null!;
        private Label          lblMoayanInfoTel = null!;
        private Label          lblMoayanInfoLastKharid = null!;
        private Label          lblMoayanInfoLastDaryaft = null!;
        private Label          lblMoayanInfoMojoKharid = null!;

        private string                   _moayanCurrentPerson = "";
        private bool                     _moayanIsCreditorAccount = false; // ماهیت حساب: بستانکار؟
        private List<LedgerNode>         _moayanParents       = new();
        private Dictionary<string, LedgerNode> _moayanNodeMap = new();
        private CancellationTokenSource  _moayanCts           = new();
        private CancellationTokenSource  _moayanSearchCts     = new();

        // ════════════════════════════════════════════════════════
        //  کمکی: رنگ بر اساس نوع تراکنش
        // ════════════════════════════════════════════════════════
        // رنگ‌ها برای پس‌زمینهٔ تیرهٔ CLICK روشن‌تر شده‌اند
        private static Color MoayanColorForType(string t) => t switch
        {
            "فروش"           => Color.FromArgb(120, 160, 255), // آبی روشن
            "خرید"           => Color.FromArgb(60,  200, 110), // سبز
            "برگشت از فروش"  => Color.FromArgb(245, 160,  70), // نارنجی
            "برگشت از خرید"  => Color.FromArgb(185, 125, 240), // بنفش
            "دریافتی"        => Color.FromArgb(255, 110, 110), // قرمز
            "پرداختی"        => Color.FromArgb(60,  200, 205), // فیروزه‌ای
            _                => Color.FromArgb(150, 160, 180)
        };

        // ════════════════════════════════════════════════════════
        //  ⚠️ این تابع فقط «ستونِ نمایش» را تعیین می‌کند — علامتِ مانده نیست!
        //    +1 ⇒ ستون «بدهکار»   |   -1 ⇒ ستون «بستانکار»
        //  مانده مستقلاً از فرمول (بستانکار − بدهکار) محاسبه می‌شود.
        //    فروش        → بدهکار   (+1)   طلب ما از طرف زیاد می‌شود
        //    خرید        → بستانکار (-1)
        //    برگشت فروش  → بستانکار (-1)   طلب ما کم می‌شود
        //    برگشت خرید  → بدهکار   (+1)
        //    دریافتی     → بستانکار (-1)   طرف حساب پول داده، بدهی‌اش کم می‌شود
        //    پرداختی     → بستانکار (-1)   «پرداختیِ طرف حساب» است (نه ما)؛ بدهی‌اش کم می‌شود
        // ════════════════════════════════════════════════════════
        private static int MoayanBalSign(string t) => t switch
        {
            "فروش"          => +1,   // فروش  → ستون بدهکار
            "خرید"          => -1,   // خرید  → ستون بستانکار
            "برگشت از فروش" => -1,   // برگشت فروش → بستانکار
            "برگشت از خرید" => +1,   // برگشت خرید → بدهکار
            "دریافتی"       => -1,   // طرف حساب پول داده → بستانکار
            "پرداختی"       => -1,   // پرداختیِ طرف حساب (نه ما) → بستانکار
            _               =>  0
        };

        // ════════════════════════════════════════════════════════
        //  ساخت صفحه (lazy — اولین بار باز می‌شود)
        // ════════════════════════════════════════════════════════
        private void InitMoayanPage()
        {
            if (_moayanPageBuilt) return;
            _moayanPageBuilt = true;

            pnlMoayan.Padding = Padding.Empty;

            // ── هدر ─────────────────────────────────────────────
            var header = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 42,
                BackColor = Color.FromArgb(26, 42, 74)
            };
            header.Controls.Add(new Label
            {
                Text      = "معین اشخاص",
                Dock      = DockStyle.Fill,
                ForeColor = Color.White,
                Font      = new Font("Tahoma", 12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            });
            pnlMoayan.Controls.Add(header);

            // ── SplitContainer: چپ (اشخاص) | راست (دفتر) ────────
            splitMoayan = new SplitContainer();
            splitMoayan.Dock        = DockStyle.Fill;
            splitMoayan.Orientation = Orientation.Vertical;
            splitMoayan.SplitterWidth = 5;
            splitMoayan.BackColor   = Color.FromArgb(180, 190, 210);
            pnlMoayan.Controls.Add(splitMoayan);
            // MinSize و SplitterDistance بعد از layout
            splitMoayan.SplitterMoved += (_, __) => { /* ذخیره اختیاری */ };
            splitMoayan.VisibleChanged += (_, __) =>
            {
                if (!splitMoayan.Visible) return;
                splitMoayan.Panel1MinSize = 150;
                splitMoayan.Panel2MinSize = 350;
                // در RTL، SplitterDistance = عرض Panel1 (راست)؛ 290 ≈ عرض مناسب لیست اشخاص
                try { if (splitMoayan.Width > 600) splitMoayan.SplitterDistance = 290; } catch { }
            };

            BuildMoayanLeftPanel(splitMoayan.Panel1);
            BuildMoayanRightPanel(splitMoayan.Panel2);
        }

        // ── پنل راست (Panel1): جستجوی اشخاص + لیست + مشخصات ──────
        private void BuildMoayanLeftPanel(SplitterPanel p)
        {
            p.BackColor = Color.WhiteSmoke;

            // ── لیست اشخاص (Fill) ──── باید اول Add بشه ──────────
            lvwMoayanPersons = new ListView
            {
                Dock        = DockStyle.Fill,
                View        = View.Details,
                FullRowSelect = true,
                GridLines   = false,
                Font        = new Font("Tahoma", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor   = Color.White,
                HeaderStyle = ColumnHeaderStyle.None,
                RightToLeft       = RightToLeft.Yes,
                RightToLeftLayout = true   // نام اشخاص راست‌چین شود
            };
            lvwMoayanPersons.Columns.Add("طرف حساب", -2);
            lvwMoayanPersons.SelectedIndexChanged += LvwMoayanPersons_SelectedIndexChanged;
            p.Controls.Add(lvwMoayanPersons);

            // ── مشخصات طرف حساب (Bottom) ── راست‌چین ──────────────
            var pnlInfo = new Panel
            {
                Dock        = DockStyle.Bottom,
                Height      = 120,
                BackColor   = Color.FromArgb(240, 245, 255),
                Padding     = new Padding(8, 4, 8, 4),
                RightToLeft = RightToLeft.Yes
            };
            lblMoayanInfoAdres       = MoayanInfoLabel();
            lblMoayanInfoMobile      = MoayanInfoLabel();
            lblMoayanInfoTel         = MoayanInfoLabel();
            lblMoayanInfoLastKharid  = MoayanInfoLabel();
            lblMoayanInfoLastDaryaft = MoayanInfoLabel();
            lblMoayanInfoMojoKharid  = MoayanInfoLabel();
            lblMoayanInfoAdres.Text       = "📍 آدرس:";
            lblMoayanInfoMobile.Text      = "📱 موبایل:";
            lblMoayanInfoTel.Text         = "📞 تلفن:";
            lblMoayanInfoLastKharid.Text  = "🛒 آخرین خرید:";
            lblMoayanInfoLastDaryaft.Text = "💳 آخرین واریزی:";
            lblMoayanInfoMojoKharid.Text  = "📊 مجموع خرید:";
            // Dock=Top ⇒ آخرین Add بالاترین؛ برعکس Add می‌کنیم تا «آدرس» در بالا بماند
            pnlInfo.Controls.Add(lblMoayanInfoMojoKharid);
            pnlInfo.Controls.Add(lblMoayanInfoLastDaryaft);
            pnlInfo.Controls.Add(lblMoayanInfoLastKharid);
            pnlInfo.Controls.Add(lblMoayanInfoTel);
            pnlInfo.Controls.Add(lblMoayanInfoMobile);
            pnlInfo.Controls.Add(lblMoayanInfoAdres);
            p.Controls.Add(pnlInfo);

            // ── سرچ (Top) ── txtSearch قبل از label Add بشه ───────
            txtMoayanSearch = new TextBox
            {
                Dock            = DockStyle.Top,
                Height          = 28,
                Font            = new Font("Tahoma", 10f),
                PlaceholderText = "     نام طرف حساب را تایپ کنید  ..."
            };
            txtMoayanSearch.TextChanged += TxtMoayanSearch_TextChanged;
            p.Controls.Add(txtMoayanSearch);

            // ── عنوان سرچ (Top) ── بالاترین Add قبل از فاصله ──
            p.Controls.Add(new Label
            {
                Text      = "🔍  جستجوی طرف حساب",
                Dock      = DockStyle.Top,
                Height    = 30,
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 8, 0),
                Font      = new Font("Tahoma", 9f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(40, 60, 110)
            });

            // ── فاصله بالای جستجو (آخرین Add → بالاترین) تا باکس پایین‌تر و کامل دیده شود ──
            p.Controls.Add(new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 14,
                BackColor = Color.WhiteSmoke
            });
        }

        // ── پنل راست: نام شخص + فیلتر + دفتر + اطلاعات طرف حساب ─
        private void BuildMoayanRightPanel(SplitterPanel p)
        {
            p.BackColor = Color.White;

            // ── نوار نام شخص انتخاب‌شده (بالا) ───────────────
            var pnlPersonHeader = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 36,
                BackColor = Color.FromArgb(218, 228, 250),
                Padding   = new Padding(10, 0, 10, 0)
            };
            lblMoayanSelectedPerson = new Label
            {
                Dock      = DockStyle.Fill,
                Text      = "— هیچ طرف حسابی انتخاب نشده —",
                TextAlign = ContentAlignment.MiddleRight,
                Font      = new Font("Tahoma", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(26, 42, 74)
            };
            pnlPersonHeader.Controls.Add(lblMoayanSelectedPerson);
            // !! پنل مشخصات در BuildMoayanLeftPanel ساخته شده، اینجا نیست !!
            // !! Add بعد از pnlFilter انجام می‌شه - ببین انتهای متد !!

            // ── دفتر کل (وسط) ────────────────────────────────
            lvwMoayanLedger = new ListView
            {
                Dock        = DockStyle.Fill,
                View        = View.Details,
                FullRowSelect = true,
                GridLines   = true,
                Font        = new Font("Tahoma", 9.5f),
                BorderStyle = BorderStyle.None
            };
            lvwMoayanLedger.Columns.Add("شرح",      350);
            lvwMoayanLedger.Columns.Add("تاریخ",     95, HorizontalAlignment.Center);
            lvwMoayanLedger.Columns.Add("بدهکار",   110, HorizontalAlignment.Right);
            lvwMoayanLedger.Columns.Add("بستانکار", 110, HorizontalAlignment.Right);
            lvwMoayanLedger.Columns.Add("تخفیف",     80, HorizontalAlignment.Right);
            lvwMoayanLedger.Columns.Add("مانده",    120, HorizontalAlignment.Right);
            lvwMoayanLedger.MouseDown += LvwMoayanLedger_MouseDown;
            p.Controls.Add(lvwMoayanLedger);

            // ── فیلتر (بالا) ──────────────────────────────────
            var pnlFilter = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 74,
                BackColor = Color.FromArgb(248, 250, 255),
                Padding   = new Padding(8, 4, 8, 4)
            };

            // ردیف اول: چک‌باکس‌ها
            var pnlChk = new FlowLayoutPanel
            {
                Dock          = DockStyle.Top,
                Height        = 34,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = false,
                Padding       = new Padding(0)
            };
            chkMoayanForosh    = MoayanChk("فروش",           true, Color.FromArgb(0,  80, 215)); // آبی
            chkMoayanKharid    = MoayanChk("خرید",           true, Color.FromArgb(0, 150,  40)); // سبز
            chkMoayanBForosh   = MoayanChk("برگشت از فروش",  true, Color.FromArgb(240,130,  0)); // نارنجی
            chkMoayanBkharid   = MoayanChk("برگشت از خرید",  true, Color.FromArgb(120, 40,170)); // بنفش
            chkMoayanDaryafti  = MoayanChk("دریافتی",        true, Color.FromArgb(210,  0,  0)); // قرمز
            chkMoayanPardakhti = MoayanChk("پرداختی",        true, Color.FromArgb(0, 105,110)); // فیروزه‌ای تیره
            pnlChk.Controls.AddRange(new Control[]
            {
                chkMoayanForosh, chkMoayanKharid,
                chkMoayanBForosh, chkMoayanBkharid,
                chkMoayanDaryafti, chkMoayanPardakhti
            });

            // ردیف دوم: بازه تاریخ + دکمه بارگذاری
            var pnlDate = new FlowLayoutPanel
            {
                Dock          = DockStyle.Top,
                Height        = 34,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = false,
                Padding       = new Padding(0, 2, 0, 0)
            };
            txtMoayanDateFrom = new TextBox
            {
                Width = 95, Font = new Font("Tahoma", 9.5f), PlaceholderText = "1403/01/01",
                Margin = new Padding(0, 3, 4, 0)
            };
            txtMoayanDateTo = new TextBox
            {
                Width = 95, Font = new Font("Tahoma", 9.5f), PlaceholderText = "1404/12/29",
                Margin = new Padding(0, 3, 4, 0)
            };
            var lblFrom = new Label { Text = "از:", AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Margin = new Padding(0, 5, 2, 0) };
            var lblTo   = new Label { Text = "تا:", AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Margin = new Padding(4, 5, 2, 0) };
            btnMoayanLoad = new Button
            {
                Text      = "بارگذاری",
                Width     = 90,
                Height    = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 42, 74),
                ForeColor = Color.White,
                Font      = new Font("Tahoma", 9.5f),
                Cursor    = Cursors.Hand,
                Margin    = new Padding(4, 1, 0, 0)
            };
            btnMoayanLoad.FlatAppearance.BorderSize = 0;
            btnMoayanLoad.Click += async (_, __) =>
            {
                if (!string.IsNullOrEmpty(_moayanCurrentPerson))
                    await LoadMoayanLedgerAsync(_moayanCurrentPerson);
            };
            pnlDate.Controls.AddRange(new Control[]
            {
                btnMoayanLoad,
                txtMoayanDateTo, lblTo,
                txtMoayanDateFrom, lblFrom
            });

            pnlFilter.Controls.Add(pnlDate);
            pnlFilter.Controls.Add(pnlChk);
            p.Controls.Add(pnlFilter);

            // آخر از همه Add می‌شه → بالاترین نقطه در Dock.Top
            p.Controls.Add(pnlPersonHeader);
        }

        private CheckBox MoayanChk(string text, bool chk, Color fore)
        {
            var c = new CheckBox
            {
                Text      = text,
                Checked   = chk,
                AutoSize  = true,
                ForeColor = fore,
                BackColor = Color.Transparent,
                Font      = new Font("Tahoma", 9f, FontStyle.Bold),
                Margin    = new Padding(0, 4, 8, 0),
                Cursor    = Cursors.Hand
            };
            // با هر تغییرِ تیک، دفتر بلافاصله دوباره فیلتر/بارگذاری شود
            c.CheckedChanged += MoayanFilterChanged;
            return c;
        }

        // تغییرِ هر فیلتر (چک‌باکس‌ها) → بارگذاری مجددِ دفترِ شخص جاری
        private async void MoayanFilterChanged(object? sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_moayanCurrentPerson))
                await LoadMoayanLedgerAsync(_moayanCurrentPerson);
        }

        private static Label MoayanInfoLabel()
        {
            return new Label
            {
                AutoSize    = false,
                Dock        = DockStyle.Top,
                Height      = 18,
                RightToLeft = RightToLeft.Yes,
                // زیر RTL، MiddleLeft به سمت راست آینه می‌شود ⇒ متن راست‌چین
                TextAlign   = ContentAlignment.MiddleLeft,
                Padding     = new Padding(4, 0, 4, 0),
                Font        = new Font("Tahoma", 8.5f),
                ForeColor   = Color.FromArgb(30, 50, 80)
            };
        }

        // ════════════════════════════════════════════════════════
        //  ناوبری
        // ════════════════════════════════════════════════════════
        private void btnNavMoayan_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlMoayan);
            SetActiveNav(btnNavMoayan);
            InitMoayanPage();
            StyleTree(pnlMoayan);
            // لیست اشخاص خالی می‌ماند تا کاربر تایپ کند
        }

        // ════════════════════════════════════════════════════════
        //  باز کردن معینِ یک شخص از بیرون (مثلاً کلیک در صفحه جستجو)
        // ════════════════════════════════════════════════════════
        internal void OpenMoayanForPerson(string person)
        {
            if (string.IsNullOrWhiteSpace(person)) return;
            person = person.Trim();

            // برو به صفحه معین
            ShowPage(pnlMoayan);
            SetActiveNav(btnNavMoayan);
            InitMoayanPage();

            // ریست تا انتخابِ بعدی حتماً رویداد بارگذاری را فعال کند
            _moayanCurrentPerson = "";

            // نام را در باکس جستجو نشان بده بدون اینکه جستجوی خودکار لیست را پاک کند
            if (txtMoayanSearch != null)
            {
                txtMoayanSearch.TextChanged -= TxtMoayanSearch_TextChanged;
                txtMoayanSearch.Text = person;
                txtMoayanSearch.TextChanged += TxtMoayanSearch_TextChanged;
            }

            // همان شخص را در لیست بگذار و انتخاب کن → دفتر و اطلاعاتش بارگذاری می‌شود
            if (lvwMoayanPersons != null)
            {
                lvwMoayanPersons.Items.Clear();
                var item = new ListViewItem(person);
                lvwMoayanPersons.Items.Add(item);
                if (lvwMoayanPersons.Columns.Count > 0)
                    lvwMoayanPersons.Columns[0].Width = -2;
                item.Selected = true;
                item.Focused  = true;
            }
        }

        // ════════════════════════════════════════════════════════
        //  جستجوی اشخاص (debounced)
        // ════════════════════════════════════════════════════════
        private async void TxtMoayanSearch_TextChanged(object? sender, EventArgs e)
        {
            _moayanSearchCts.Cancel();
            _moayanSearchCts = new CancellationTokenSource();
            var token = _moayanSearchCts.Token;

            var q = txtMoayanSearch.Text.Trim();
            if (q.Length == 0)
            {
                // جستجو پاک شد → لیست را خالی کن
                lvwMoayanPersons.Items.Clear();
                return;
            }

            try
            {
                await Task.Delay(350, token);
                await LoadMoayanPersonsAsync(q, token);
            }
            catch (OperationCanceledException) { }
        }

        private async Task LoadMoayanPersonsAsync(string query, CancellationToken ct)
        {
            var allTables = new[]
            {
                "Forosh","Kharid","BForosh","Bkharid",
                "ForoshPY","KharidPY","BForoshPY","BkharidPY",
                "Pardakhti","PardakhtiPY","Daryafti","DaryaftiPY"
            };

            // کدام جداول وجود دارند؟
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var inParams = string.Join(",", allTables.Select((t, i) => $"@t{i}"));
                var chkSql   = $"SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME IN ({inParams})";
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                using var cmd = new SqlCommand(chkSql, con);
                for (int i = 0; i < allTables.Length; i++)
                    cmd.Parameters.AddWithValue($"@t{i}", allTables[i]);
                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                    existing.Add(rdr.GetString(0));
            }
            catch { return; }

            if (existing.Count == 0) return;

            // UNION همه
            var parts = existing.Select(t =>
                $"SELECT DISTINCT NamTarafHesab FROM [{t}] WHERE NamTarafHesab IS NOT NULL AND LTRIM(RTRIM(NamTarafHesab)) <> N''");
            var sql = string.Join("\nUNION\n", parts) + "\nORDER BY NamTarafHesab";

            var persons = new List<string>();
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                using var cmd = new SqlCommand(sql, con) { CommandTimeout = 30 };
                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                {
                    if (ct.IsCancellationRequested) return;
                    var name = rdr.GetString(0).Trim();
                    if (string.IsNullOrEmpty(query) ||
                        TextNormalizer.NormalizeText(name)
                            .Contains(TextNormalizer.NormalizeText(query),
                                      StringComparison.OrdinalIgnoreCase))
                        persons.Add(name);
                }
            }
            catch { return; }

            if (ct.IsCancellationRequested) return;

            lvwMoayanPersons.BeginUpdate();
            lvwMoayanPersons.Items.Clear();
            foreach (var p in persons)
                lvwMoayanPersons.Items.Add(new ListViewItem(p));
            lvwMoayanPersons.Columns[0].Width = -2;
            lvwMoayanPersons.EndUpdate();
        }

        // ════════════════════════════════════════════════════════
        //  انتخاب شخص → بارگذاری دفتر
        // ════════════════════════════════════════════════════════
        private async void LvwMoayanPersons_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lvwMoayanPersons.SelectedItems.Count == 0) return;
            var person = lvwMoayanPersons.SelectedItems[0].Text;
            if (person == _moayanCurrentPerson) return;
            _moayanCurrentPerson = person;
            // نمایش نام در نوار بالا
            if (lblMoayanSelectedPerson != null)
                lblMoayanSelectedPerson.Text = $"معین:  {person}";
            // بارگذاری اطلاعات طرف حساب
            _ = LoadMoayanPersonInfoAsync(person);
            await LoadMoayanLedgerAsync(person);
        }

        // ════════════════════════════════════════════════════════
        //  بارگذاری دفتر کل یک شخص
        // ════════════════════════════════════════════════════════
        private async Task LoadMoayanLedgerAsync(string personName)
        {
            _moayanCts.Cancel();
            _moayanCts = new CancellationTokenSource();
            var ct = _moayanCts.Token;

            lvwMoayanLedger.Items.Clear();
            lvwMoayanLedger.Items.Add(new ListViewItem($"⏳  در حال بارگذاری «{personName}»..."));

            _moayanParents.Clear();
            _moayanNodeMap.Clear();

            try
            {
                var dateFrom = txtMoayanDateFrom?.Text.Trim() ?? "";
                var dateTo   = txtMoayanDateTo?.Text.Trim()   ?? "";

                // مانده‌ی نهاییِ معتبر از ستون «مانده» جدول طرف حساب
                // در منبع: مثبت=بدهکار، منفی=بستانکار ⇒ در معین قرینه می‌شود (بدهکار منفی)
                decimal currentBal = -(await GetMoayanCurrentBalanceAsync(personName, ct));

                // ماهیت حساب (بستانکار؟): ستون «معین بستانکاری» یا علامتِ مانده
                //   currentBal>0  ⇔  مانده‌ی منبع منفی  ⇔  حساب بستانکار
                _moayanIsCreditorAccount = (await GetMoayanIsCreditorAsync(personName, ct))
                                           || (currentBal > 0);

                // جداول فروش/خرید/برگشت — فقط دورهٔ جاری (بدون داده سال قبل / PY)
                var salesPairs = new List<(string tbl, string typ)>();
                if (chkMoayanForosh?.Checked  == true) salesPairs.Add(("Forosh",   "فروش"));
                if (chkMoayanKharid?.Checked  == true) salesPairs.Add(("Kharid",   "خرید"));
                if (chkMoayanBForosh?.Checked == true) salesPairs.Add(("BForosh",  "برگشت از فروش"));
                if (chkMoayanBkharid?.Checked == true) salesPairs.Add(("Bkharid",  "برگشت از خرید"));

                foreach (var (tbl, typ) in salesPairs)
                {
                    if (ct.IsCancellationRequested) return;
                    await ReadMoayanSalesTableAsync(tbl, typ, personName, dateFrom, dateTo, ct);
                }

                // دریافتی و پرداختی — فقط دورهٔ جاری (بدون PY)
                if (chkMoayanDaryafti?.Checked  == true)
                    await ReadMoayanPaymentTableAsync("Daryafti",   "دریافتی", personName, dateFrom, dateTo, ct);
                if (chkMoayanPardakhti?.Checked == true)
                    await ReadMoayanPaymentTableAsync("Pardakhti",   "پرداختی", personName, dateFrom, dateTo, ct);

                if (ct.IsCancellationRequested) return;

                // مرتب‌سازی صعودی بر اساس تاریخ
                _moayanParents.Sort((a, b) =>
                    string.Compare(
                        a.DateStr.Replace("/",""),
                        b.DateStr.Replace("/",""),
                        StringComparison.Ordinal));

                // محاسبهٔ برعکس: از مانده‌ی نهاییِ معتبر، روند را به سمت اول دوره عقب می‌بریم.
                // (مهرِ مانده‌ی منبع همیشه با جمعِ روبه‌جلو نمی‌خواند؛ پس مانده‌ی جاری را لنگر می‌کنیم
                //  و اختلافِ احتمالی در «مانده اول دوره» جذب می‌شود.)
                // قرارداد: بستانکار=مثبت، بدهکار=منفی ؛ اثر هر سند = (بستانکار − بدهکار)
                decimal running = currentBal;
                for (int i = _moayanParents.Count - 1; i >= 0; i--)
                {
                    var nd = _moayanParents[i];
                    nd.Balance = running;
                    // اثر سند = (بستانکار − بدهکار) + تخفیف (هم‌جهت با ستونِ همان سند)
                    decimal eff = nd.Credit - nd.Debit
                                + (nd.DiscIsCredit ? nd.Discount : -nd.Discount);
                    running -= eff;
                }
                decimal openBal = running;   // مانده‌ی ضمنیِ اول دوره

                if (ct.IsCancellationRequested) return;
                RenderMoayanLedger(openBal);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                lvwMoayanLedger.Items.Clear();
                lvwMoayanLedger.Items.Add(new ListViewItem($"خطا: {ex.Message}"));
            }
        }

        // ════════════════════════════════════════════════════════
        //  مانده‌ی جاریِ حساب از ستون «مانده» (Mande) جدول طرف حساب
        //  علامتِ منبع: مثبت = بدهکار ، منفی = بستانکار
        // ════════════════════════════════════════════════════════
        private static async Task<decimal> GetMoayanCurrentBalanceAsync(string person, CancellationToken ct)
        {
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'TarafHesab'", con);
                if (await chk.ExecuteScalarAsync(ct) == null) return 0;

                using var cmd = new SqlCommand(
                    "SELECT TOP 1 ISNULL(CAST(Mande AS NVARCHAR(60)), N'0') FROM [TarafHesab] WHERE NamTarafHesab = @p", con);
                cmd.Parameters.AddWithValue("@p", person);
                var raw = (await cmd.ExecuteScalarAsync(ct))?.ToString() ?? "0";
                // پاک‌سازیِ احتمالیِ جداکننده/برچسب؛ علامت منفی حفظ می‌شود
                raw = raw.Replace(",", "").Replace("بدهکار", "").Replace("بستانکار", "")
                         .Replace("بست", "").Replace("بد", "").Replace("بس", "").Trim();
                if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var m))
                    return m;
            }
            catch { }
            return 0;
        }

        // ════════════════════════════════════════════════════════
        //  ماهیتِ حساب: اگر ستون «معین بستانکاری» پر باشد ⇒ حساب بستانکار (تأمین‌کننده)
        // ════════════════════════════════════════════════════════
        private static async Task<bool> GetMoayanIsCreditorAsync(string person, CancellationToken ct)
        {
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'TarafHesab'", con);
                if (await chk.ExecuteScalarAsync(ct) == null) return false;

                using var cmd = new SqlCommand(
                    "SELECT TOP 1 ISNULL(CAST(MoayanBestankari AS NVARCHAR(200)), N'') FROM [TarafHesab] WHERE NamTarafHesab = @p", con);
                cmd.Parameters.AddWithValue("@p", person);
                var v = (await cmd.ExecuteScalarAsync(ct))?.ToString() ?? "";
                return !string.IsNullOrWhiteSpace(v);
            }
            catch { }
            return false;
        }

        // ════════════════════════════════════════════════════════
        //  خواندن جدول فروش / خرید / برگشت
        // ════════════════════════════════════════════════════════
        private async Task ReadMoayanSalesTableAsync(
            string tbl, string typeName, string person,
            string dateFrom, string dateTo, CancellationToken ct)
        {
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                // وجود جدول
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
                chk.Parameters.AddWithValue("@t", tbl);
                if (await chk.ExecuteScalarAsync(ct) == null) return;

                using var cmd = new SqlCommand($@"
                    SELECT ISNULL(CAST(ShomareFactur AS NVARCHAR(100)),N''),
                           ISNULL(TarikhFactor, N''),
                           ISNULL(NamKala, N''),
                           ISNULL(CAST(Meghdad    AS DECIMAL(18,4)), 0),
                           ISNULL(CAST(Fi         AS DECIMAL(18,4)), 0),
                           ISNULL(CAST(JamHarSatr AS DECIMAL(18,2)), 0)
                    FROM [{tbl}]
                    WHERE NamTarafHesab = @p
                    ORDER BY TarikhFactor, ShomareFactur", con)
                { CommandTimeout = 60 };
                cmd.Parameters.AddWithValue("@p", person);

                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                {
                    if (ct.IsCancellationRequested) return;
                    var inv   = rdr.GetString(0).Trim();
                    var dateS = rdr.GetString(1).Trim();
                    var item  = rdr.GetString(2).Trim();
                    var qty   = rdr.GetDecimal(3);
                    var fi    = rdr.GetDecimal(4);
                    var jam   = rdr.GetDecimal(5);

                    if (!MoayanPassDate(dateS, dateFrom, dateTo)) continue;

                    // کلید والد = جدول + شماره فاکتور + نوع
                    // (یک شماره فاکتور در جداول مختلف = والدهای جداگانه)
                    var parentKey = $"{tbl}|{typeName}|{inv}";
                    if (!_moayanNodeMap.TryGetValue(parentKey, out var parent))
                    {
                        parent = new LedgerNode
                        {
                            Key         = parentKey,
                            IsParent    = true,
                            DateStr     = dateS,
                            TypeName    = typeName,
                            Description = $"فاکتور {typeName}  ({inv})"
                        };
                        _moayanNodeMap[parentKey] = parent;
                        _moayanParents.Add(parent);
                    }
                    // تجمیع در ستون صحیح
                    if (MoayanBalSign(typeName) > 0) parent.Debit  += jam;
                    else                              parent.Credit += jam;

                    // فرزند
                    var child = new LedgerNode
                    {
                        IsParent    = false,
                        Key         = $"{parentKey}|{item}|{qty}|{fi}",
                        Description = $"{item}   ({qty:#,##0.##} × {fi:#,##0.##})",
                        DateStr     = dateS
                    };
                    if (MoayanBalSign(typeName) > 0) child.Debit  = jam;
                    else                              child.Credit = jam;
                    parent.Children.Add(child);
                }
            }
            catch { }
        }

        // ════════════════════════════════════════════════════════
        //  خواندن جدول دریافتی / پرداختی
        // ════════════════════════════════════════════════════════
        private async Task ReadMoayanPaymentTableAsync(
            string tbl, string typeName, string person,
            string dateFrom, string dateTo, CancellationToken ct)
        {
            bool isDaryafti = (typeName == "دریافتی");
            var amtCol  = isDaryafti ? "KhalesDaryafti" : "KhalesPardakhti";
            var dateCol = isDaryafti ? "TarikhDaryaft"  : "TarikhPardakht";
            var descCol = isDaryafti ? "SharhDaryaft"   : "SharhPardakht";

            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync(ct);
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", con);
                chk.Parameters.AddWithValue("@t", tbl);
                if (await chk.ExecuteScalarAsync(ct) == null) return;

                using var cmd = new SqlCommand($@"
                    SELECT ISNULL(CAST({dateCol}  AS NVARCHAR(20)), N''),
                           ISNULL(CAST(Takhfif    AS DECIMAL(18,2)), 0),
                           ISNULL(CAST({amtCol}   AS DECIMAL(18,2)), 0),
                           ISNULL(CAST({descCol}  AS NVARCHAR(500)), N'')
                    FROM [{tbl}]
                    WHERE NamTarafHesab = @p
                    ORDER BY {dateCol}", con)
                { CommandTimeout = 60 };
                cmd.Parameters.AddWithValue("@p", person);

                int rowIdx = 0;
                using var rdr = await cmd.ExecuteReaderAsync(ct);
                while (await rdr.ReadAsync(ct))
                {
                    if (ct.IsCancellationRequested) return;
                    var dateS  = rdr.GetString(0).Trim();
                    var disc   = rdr.GetDecimal(1);
                    var amt    = rdr.GetDecimal(2);
                    var descTx = rdr.GetString(3).Trim();
                    rowIdx++;

                    if (!MoayanPassDate(dateS, dateFrom, dateTo)) continue;

                    var defaultDesc = isDaryafti ? "دریافت وجه" : "پرداخت وجه";
                    var parentKey   = $"{tbl}|{typeName}|{rowIdx}";
                    var parent      = new LedgerNode
                    {
                        Key         = parentKey,
                        IsParent    = true,
                        DateStr     = dateS,
                        TypeName    = typeName,
                        Discount    = disc,
                        Description = string.IsNullOrEmpty(descTx) ? defaultDesc : descTx
                    };
                    // جهت سند نقدی بر اساس ماهیت حساب:
                    //   حساب بستانکار (تأمین‌کننده) → پرداختِ ما به او → بدهکار
                    //   حساب بدهکار  (مشتری)       → دریافت از او      → بستانکار
                    if (_moayanIsCreditorAccount) parent.Debit  = amt;
                    else                          parent.Credit = amt;
                    parent.DiscIsCredit = !_moayanIsCreditorAccount;

                    _moayanNodeMap[parentKey] = parent;
                    _moayanParents.Add(parent);
                }
            }
            catch { }
        }

        // ════════════════════════════════════════════════════════
        //  فیلتر تاریخ شمسی (رشته‌ای)
        // ════════════════════════════════════════════════════════
        private static bool MoayanPassDate(string d, string from, string to)
        {
            if (string.IsNullOrEmpty(from) && string.IsNullOrEmpty(to)) return true;
            var dn = d.Replace("/", "").Replace("-", "");
            if (dn.Length < 8) return true;
            if (!string.IsNullOrEmpty(from))
            {
                var fn = from.Replace("/", "").Replace("-", "");
                if (fn.Length == 8 && string.CompareOrdinal(dn, fn) < 0) return false;
            }
            if (!string.IsNullOrEmpty(to))
            {
                var tn = to.Replace("/", "").Replace("-", "");
                if (tn.Length == 8 && string.CompareOrdinal(dn, tn) > 0) return false;
            }
            return true;
        }

        // ════════════════════════════════════════════════════════
        //  رندر درخت در ListView
        // ════════════════════════════════════════════════════════
        private void RenderMoayanLedger(decimal openBalance)
        {
            lvwMoayanLedger.BeginUpdate();
            lvwMoayanLedger.Items.Clear();

            if (_moayanParents.Count == 0)
            {
                lvwMoayanLedger.Items.Add(new ListViewItem("هیچ تراکنشی یافت نشد."));
                lvwMoayanLedger.EndUpdate();
                return;
            }

            // نزولی برای نمایش (جدیدترین بالا)
            var order = _moayanParents.AsEnumerable().Reverse().ToList();
            decimal totalDebit = 0, totalCredit = 0;

            foreach (var node in order)
            {
                totalDebit  += node.Debit;
                totalCredit += node.Credit;
                AddMoayanParentRow(node);
                if (node.IsExpanded)
                    foreach (var ch in node.Children)
                        AddMoayanChildRow(ch);
            }

            // ردیف مانده نهایی
            var finalBal = _moayanParents.Last().Balance;
            var liEnd    = new ListViewItem("═══  مانده نهایی  ═══")
            {
                Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
                BackColor = _theme.CardBack,
                ForeColor = finalBal >= 0 ? _theme.Success : _theme.Error
            };
            liEnd.SubItems.Add(""); liEnd.SubItems.Add(""); liEnd.SubItems.Add(""); liEnd.SubItems.Add("");
            liEnd.SubItems.Add(finalBal.ToString("#,##0"));
            lvwMoayanLedger.Items.Add(liEnd);

            // ردیف مانده افتتاحیه
            if (openBalance != 0)
            {
                var liOB = new ListViewItem("═══  مانده افتتاحیه  ═══")
                {
                    Font      = new Font("Tahoma", 9f, FontStyle.Italic),
                    ForeColor = _theme.TextSecondary
                };
                liOB.SubItems.Add(""); liOB.SubItems.Add(""); liOB.SubItems.Add(""); liOB.SubItems.Add("");
                liOB.SubItems.Add(openBalance.ToString("#,##0"));
                lvwMoayanLedger.Items.Add(liOB);
            }

            lvwMoayanLedger.EndUpdate();

            // خلاصه مانده نهایی در نوار نام شخص
            if (lblMoayanSelectedPerson != null && !string.IsNullOrEmpty(_moayanCurrentPerson))
            {
                var balStr = finalBal.ToString("#,##0");
                lblMoayanSelectedPerson.Text = $"معین:  {_moayanCurrentPerson}  |  مانده: {balStr}";
                lblMoayanSelectedPerson.ForeColor = finalBal >= 0
                    ? _theme.Success : _theme.Error;
            }
        }

        private void AddMoayanParentRow(LedgerNode n)
        {
            var li = new ListViewItem(
                (n.Children.Count > 0 ? (n.IsExpanded ? "[-]  " : "[+]  ") : "[ ]  ") + n.Description)
            {
                Tag       = n.Key,
                Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
                ForeColor = MoayanColorForType(n.TypeName),
                BackColor = _theme.Surface2
            };
            li.SubItems.Add(n.DateStr);
            li.SubItems.Add(n.Debit   > 0 ? n.Debit.ToString("#,##0")   : "");
            li.SubItems.Add(n.Credit  > 0 ? n.Credit.ToString("#,##0")  : "");
            li.SubItems.Add(n.Discount> 0 ? n.Discount.ToString("#,##0"): "");
            li.SubItems.Add(n.Balance.ToString("#,##0"));
            lvwMoayanLedger.Items.Add(li);
        }

        private void AddMoayanChildRow(LedgerNode ch)
        {
            var li = new ListViewItem("         " + ch.Description)
            {
                ForeColor = _theme.TextSecondary
            };
            li.SubItems.Add("");
            li.SubItems.Add(ch.Debit  > 0 ? ch.Debit.ToString("#,##0")  : "");
            li.SubItems.Add(ch.Credit > 0 ? ch.Credit.ToString("#,##0") : "");
            li.SubItems.Add("");
            li.SubItems.Add("");
            lvwMoayanLedger.Items.Add(li);
        }

        // ════════════════════════════════════════════════════════
        //  بارگذاری اطلاعات طرف حساب (پانل پایین دفتر)
        // ════════════════════════════════════════════════════════
        private async Task LoadMoayanPersonInfoAsync(string person)
        {
            // پاک کردن اولیه
            ClearMoayanPersonInfo();
            try
            {
                using var con = new SqlConnection(DatabaseHelper.DbConn);
                await con.OpenAsync();

                // آیا جدول TarafHesab وجود دارد؟
                using var chk = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'TarafHesab'", con);
                bool hasTH = (await chk.ExecuteScalarAsync()) != null;

                if (hasTH)
                {
                    using var cmd = new SqlCommand(@"
                        SELECT TOP 1
                            ISNULL(Adres,                N''),
                            ISNULL(TelHamrah,            N''),
                            ISNULL(Tel,                  N''),
                            ISNULL(TarikhAkharinKharid,   N''),
                            ISNULL(TarikhAkharinPardakht, N'')   -- «واریزیِ طرف حساب» = آخرین پرداخت
                        FROM [TarafHesab]
                        WHERE NamTarafHesab = @p", con);
                    cmd.Parameters.AddWithValue("@p", person);
                    using var rdr = await cmd.ExecuteReaderAsync();
                    if (await rdr.ReadAsync())
                    {
                        UpdateMoayanInfoLabel(lblMoayanInfoAdres,     "📍 آدرس:",        rdr.GetString(0));
                        UpdateMoayanInfoLabel(lblMoayanInfoMobile,    "📱 موبایل:",      rdr.GetString(1));
                        UpdateMoayanInfoLabel(lblMoayanInfoTel,       "📞 تلفن:",        rdr.GetString(2));
                        UpdateMoayanInfoLabel(lblMoayanInfoLastKharid,  "🛒 آخرین خرید:",   rdr.GetString(3));
                        UpdateMoayanInfoLabel(lblMoayanInfoLastDaryaft, "💳 آخرین واریزی:", rdr.GetString(4));
                    }
                    rdr.Close();
                }

                // مجموع خرید از FaktorJam
                bool hasFJ;
                using (var chk2 = new SqlCommand(
                    "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=N'FaktorJam'", con))
                    hasFJ = (await chk2.ExecuteScalarAsync()) != null;

                if (hasFJ)
                {
                    using var cmdSum = new SqlCommand(@"
                        SELECT ISNULL(SUM(JamFaktor), 0)
                        FROM [FaktorJam]
                        WHERE NamTarafHesab = @p
                          AND NowType IN (N'خرید', N'خرید (سال قبل)')", con);
                    cmdSum.Parameters.AddWithValue("@p", person);
                    var raw   = await cmdSum.ExecuteScalarAsync();
                    var total = (raw == null || raw == DBNull.Value) ? 0m : Convert.ToDecimal(raw);
                    UpdateMoayanInfoLabel(lblMoayanInfoMojoKharid, "📊 مجموع خرید:", total.ToString("#,##0"));
                }
            }
            catch { }
        }

        private void ClearMoayanPersonInfo()
        {
            UpdateMoayanInfoLabel(lblMoayanInfoAdres,     "📍 آدرس:",         "");
            UpdateMoayanInfoLabel(lblMoayanInfoMobile,    "📱 موبایل:",       "");
            UpdateMoayanInfoLabel(lblMoayanInfoTel,       "📞 تلفن:",         "");
            UpdateMoayanInfoLabel(lblMoayanInfoLastKharid,  "🛒 آخرین خرید:",   "");
            UpdateMoayanInfoLabel(lblMoayanInfoLastDaryaft, "💳 آخرین واریزی:", "");
            UpdateMoayanInfoLabel(lblMoayanInfoMojoKharid,  "📊 مجموع خرید:",  "");
        }

        private void UpdateMoayanInfoLabel(Label lbl, string prefix, string value)
        {
            if (lbl == null) return;
            if (lbl.InvokeRequired)
                lbl.Invoke(() => lbl.Text = $"{prefix}  {value}");
            else
                lbl.Text = $"{prefix}  {value}";
        }

        // ════════════════════════════════════════════════════════
        //  کلیک برای باز/بستن فرزندان
        // ════════════════════════════════════════════════════════
        private void LvwMoayanLedger_MouseDown(object? sender, MouseEventArgs e)
        {
            var li = lvwMoayanLedger.GetItemAt(e.X, e.Y);
            if (li?.Tag == null) return;
            var key = li.Tag.ToString()!;
            if (!_moayanNodeMap.TryGetValue(key, out var node)) return;
            if (!node.IsParent || node.Children.Count == 0) return;

            node.IsExpanded = !node.IsExpanded;
            int pos = li.Index;

            lvwMoayanLedger.BeginUpdate();

            // حذف فرزندان قبلی (Tag == null یعنی فرزند)
            while (pos + 1 < lvwMoayanLedger.Items.Count &&
                   lvwMoayanLedger.Items[pos + 1].Tag == null)
                lvwMoayanLedger.Items.RemoveAt(pos + 1);

            // به‌روزرسانی پیشوند
            string prefix = node.IsExpanded ? "[-]  " : "[+]  ";
            li.Text = prefix + node.Description;

            // درج فرزندان (معکوس تا ترتیب درست باشد)
            if (node.IsExpanded)
                for (int i = node.Children.Count - 1; i >= 0; i--)
                {
                    var ch = node.Children[i];
                    var cli = new ListViewItem("         " + ch.Description)
                    {
                        ForeColor = _theme.TextSecondary
                    };
                    cli.SubItems.Add("");
                    cli.SubItems.Add(ch.Debit  > 0 ? ch.Debit.ToString("#,##0")  : "");
                    cli.SubItems.Add(ch.Credit > 0 ? ch.Credit.ToString("#,##0") : "");
                    cli.SubItems.Add("");
                    cli.SubItems.Add("");
                    lvwMoayanLedger.Items.Insert(pos + 1, cli);
                }

            lvwMoayanLedger.EndUpdate();
        }
    }
}
