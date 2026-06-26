using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnbarManager
{
    // ════════════════════════════════════════════════════════
    //  صفحهٔ «نیاز انبار» — تحلیل و پیشنهادِ سفارش (نه ثبتِ سفارش)
    //  منطقِ تحلیل در InventoryNeedAnalysisService است؛ این فایل فقط UI.
    // ════════════════════════════════════════════════════════
    partial class MainForm
    {
        private bool _niazPageBuilt = false;

        private DataGridView _dgvNiaz       = null!;
        private DataGridView _dgvNiazDetail = null!;
        private TextBox      _txtNiazSearch = null!;
        private ComboBox     _cmbNiazUrgency  = null!;
        private ComboBox     _cmbNiazSubGroup = null!;
        private ComboBox     _cmbNiazGroup    = null!;
        private CheckBox     _chkNiazZeroStock  = null!;
        private CheckBox     _chkNiazUrgentOnly = null!;
        private Button       _btnNiazRefresh = null!;
        private Button       _btnNiazToOrder = null!;
        private Label        _lblNiazCount   = null!;

        private List<InventoryNeedResultDto> _niazAll = new();
        private CancellationTokenSource? _niazCts;

        private string _niazSortCol = "";   // ستونِ سورتِ گرید اصلی (DataPropertyName)
        private bool   _niazSortAsc = true;
        private string _niazDetSortCol = ""; // ستونِ سورتِ گرید جزئیات
        private bool   _niazDetSortAsc = true;

        private const string NiazAllText = "همه";

        // ════════════════════════════════════════════════════
        //  ناوبری
        // ════════════════════════════════════════════════════
        private async void btnNavNiaz_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlNiazAnbar);
            SetActiveNav(btnNavNiaz);
            BuildNiazAnbarPage();
            StyleTree(pnlNiazAnbar);

            // اجرای خودکار هنگام باز شدن (فقط بار اول یا اگر خالی است)
            if (_niazAll.Count == 0)
                await RunNiazAnalysisAsync();
        }

        // ════════════════════════════════════════════════════
        //  ساختِ صفحه (lazy)
        // ════════════════════════════════════════════════════
        private void BuildNiazAnbarPage()
        {
            if (_niazPageBuilt) return;
            _niazPageBuilt = true;

            pnlNiazAnbar.Padding = Padding.Empty;
            pnlNiazAnbar.RightToLeft = RightToLeft.Yes;

            // ── هدر ─────────────────────────────────────────────
            var header = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(26, 42, 74) };
            header.Controls.Add(new Label
            {
                Text = "📦  نیاز انبار", Dock = DockStyle.Fill, ForeColor = Color.White,
                Font = new Font("Tahoma", 12f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 14, 0)
            });
            _btnNiazRefresh = new Button
            {
                Text = "🔄  به‌روزرسانی نیاز انبار", Dock = DockStyle.Left, Width = 210,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0x6C, 0x2E, 0xD1),
                ForeColor = Color.White, Font = new Font("Tahoma", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            _btnNiazRefresh.FlatAppearance.BorderSize = 0;
            _btnNiazRefresh.Click += async (_, __) => await RunNiazAnalysisAsync();
            header.Controls.Add(_btnNiazRefresh);

            // ── نوار فیلترها ─────────────────────────────────────
            var pnlFilter = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(244, 247, 255),
                FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Padding = new Padding(8, 6, 8, 4)
            };

            _txtNiazSearch = new TextBox { Width = 190, Font = new Font("Tahoma", 9.5f), PlaceholderText = "🔍 جستجوی کالا (نام/کد)", Margin = new Padding(4, 4, 4, 4) };
            _txtNiazSearch.TextChanged += (_, __) => ApplyNiazFilter();

            _cmbNiazUrgency  = NiazCombo("فوریت");
            _cmbNiazGroup    = NiazCombo("گروه اصلی");
            _cmbNiazSubGroup = NiazCombo("گروه فرعی");

            // این دو فیلتر و دکمهٔ «ارسال به سفارش خرید» فعلاً کاربردی ندارند؛
            // مخفی می‌شوند ولی در کد می‌مانند تا در مراحل بعد فعال شوند. (Visible = false)
            _chkNiazZeroStock  = new CheckBox { Text = "فقط موجودی صفر", AutoSize = true, Font = new Font("Tahoma", 9f), Margin = new Padding(8, 8, 4, 4), Visible = false };
            _chkNiazUrgentOnly = new CheckBox { Text = "فقط نیاز فوری",   AutoSize = true, Font = new Font("Tahoma", 9f), Margin = new Padding(8, 8, 4, 4), Visible = false };
            _chkNiazZeroStock.CheckedChanged  += (_, __) => ApplyNiazFilter();
            _chkNiazUrgentOnly.CheckedChanged += (_, __) => ApplyNiazFilter();

            _btnNiazToOrder = new Button
            {
                Text = "📤 ارسال به سفارش خرید", Width = 190, Height = 28,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 90, 150),
                ForeColor = Color.White, Font = new Font("Tahoma", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand, Margin = new Padding(4, 6, 4, 4), Visible = false
            };
            _btnNiazToOrder.FlatAppearance.BorderSize = 0;
            _btnNiazToOrder.Click += (_, __) =>
                MessageBox.Show("ماژول سفارش خرید در مرحله بعد متصل خواهد شد.",
                    "سفارش خرید", MessageBoxButtons.OK, MessageBoxIcon.Information);

            _lblNiazCount = new Label { Text = "", AutoSize = true, ForeColor = Color.FromArgb(0, 90, 0), Font = new Font("Tahoma", 9f, FontStyle.Bold), Margin = new Padding(8, 9, 4, 4) };

            Label Cap(string t) => new Label
            {
                Text = t + ":", AutoSize = true, Font = new Font("Tahoma", 9f),
                ForeColor = Color.FromArgb(40, 60, 100), Margin = new Padding(2, 9, 2, 4)
            };
            pnlFilter.Controls.AddRange(new Control[]
            {
                _txtNiazSearch,
                Cap("فوریت"),     _cmbNiazUrgency,
                Cap("گروه اصلی"), _cmbNiazGroup,
                Cap("گروه فرعی"), _cmbNiazSubGroup,
                _chkNiazZeroStock, _chkNiazUrgentOnly, _btnNiazToOrder, _lblNiazCount
            });
            // ── ناحیهٔ گرید‌ها (اصلی بالا / جزئیات پایین) ────────
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill, Orientation = Orientation.Horizontal,
                SplitterWidth = 6, BackColor = Color.FromArgb(200, 210, 230)
            };
            split.Panel1MinSize = 200;
            split.Panel2MinSize = 120;
            split.VisibleChanged += (_, __) =>
            { if (split.Visible) { try { split.SplitterDistance = (int)(split.Height * 0.62); } catch { } } };

            _dgvNiaz = NiazMainGrid();
            split.Panel1.Controls.Add(_dgvNiaz);

            var detHdr = new Label
            {
                Text = "جزئیاتِ مشتری‌های کالای انتخاب‌شده", Dock = DockStyle.Top, Height = 24,
                BackColor = Color.FromArgb(225, 235, 252), ForeColor = Color.FromArgb(26, 42, 74),
                Font = new Font("Tahoma", 9f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 10, 0)
            };
            _dgvNiazDetail = NiazDetailGrid();
            split.Panel2.Controls.Add(_dgvNiazDetail);
            split.Panel2.Controls.Add(detHdr);

            // ترتیب افزودن (Dock): Fill اول، سپس Topها (آخرین Add = بالاترین)
            pnlNiazAnbar.Controls.Add(split);      // Fill
            pnlNiazAnbar.Controls.Add(pnlFilter);  // Top
            pnlNiazAnbar.Controls.Add(header);     // Top — بالاترین
        }

        private static ComboBox NiazCombo(string placeholderTag)
        {
            var c = new ComboBox
            {
                Width = 150, DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Tahoma", 9f), Margin = new Padding(4, 5, 4, 4),
                Tag = placeholderTag
            };
            return c;
        }

        // ── گرید اصلی ────────────────────────────────────────
        private DataGridView NiazMainGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = true, RowHeadersWidth = 46, MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White, RightToLeft = RightToLeft.Yes,
                Font = new Font("Tahoma", 9f), AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 30
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(210, 225, 255);
            g.ColumnHeadersDefaultCellStyle.Font      = new Font("Tahoma", 9f, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Color.FromArgb(20, 40, 80);
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 255);
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

            void Col(string prop, string hdr, int w, string? fmt = null, DataGridViewContentAlignment al = DataGridViewContentAlignment.MiddleRight)
            {
                var c = new DataGridViewTextBoxColumn
                { Name = prop, DataPropertyName = prop, HeaderText = hdr, FillWeight = w, SortMode = DataGridViewColumnSortMode.Programmatic };
                if (fmt != null) c.DefaultCellStyle.Format = fmt;
                c.DefaultCellStyle.Alignment = al;
                g.Columns.Add(c);
            }

            Col("KodKala",            "کد کالا",            14, null, DataGridViewContentAlignment.MiddleCenter);
            Col("NamKala",            "نام کالا",           30, null, DataGridViewContentAlignment.MiddleRight);
            Col("CustomerCount",      "مشتری‌ها",           9,  null, DataGridViewContentAlignment.MiddleCenter);
            Col("DailyConsumption",   "مصرف روزانه",        11, "#,##0.###");
            Col("MonthlyConsumption", "مصرف ماهانه",        11, "#,##0.##");
            Col("LastSaleDate",       "آخرین فروش",         12, null, DataGridViewContentAlignment.MiddleCenter);
            Col("AvgSaleIntervalDays","میانگین فاصله",      11, "#,##0.#");
            Col("CurrentStock",       "موجودی",             10, "#,##0.##");
            Col("SuggestedOrderQty",  "پیشنهاد سفارش",      11, "#,##0.##");
            Col("SuggestedOrderDate", "تاریخ پیشنهادی",     12, null, DataGridViewContentAlignment.MiddleCenter);
            Col("UrgencyStatus",      "فوریت",              12, null, DataGridViewContentAlignment.MiddleCenter);
            Col("ImportanceScore",    "امتیاز",             9,  "#,##0.#");

            g.RowPostPaint += (s, e) =>
            {
                var grid = (DataGridView)s!;
                string n = (e.RowIndex + 1).ToString();
                var sz = e.Graphics.MeasureString(n, grid.Font);
                using var br = new SolidBrush(Color.FromArgb(90, 110, 150));
                e.Graphics.DrawString(n, grid.Font, br,
                    e.RowBounds.Left + (grid.RowHeadersWidth - sz.Width) / 2,
                    e.RowBounds.Top + (e.RowBounds.Height - sz.Height) / 2);
            };
            g.CellFormatting += NiazMain_CellFormatting;
            g.SelectionChanged += (s, e) => ShowNiazDetail();
            g.ColumnHeaderMouseClick += NiazMain_HeaderClick;
            return g;
        }

        // ── گرید جزئیات مشتری ────────────────────────────────
        private DataGridView NiazDetailGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, RowHeadersVisible = false, MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White, RightToLeft = RightToLeft.Yes,
                Font = new Font("Tahoma", 9f), AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 28
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 235, 252);
            g.ColumnHeadersDefaultCellStyle.Font      = new Font("Tahoma", 8.5f, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.ForeColor = Color.FromArgb(20, 40, 80);
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 255);
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

            void Col(string prop, string hdr, int w, string? fmt = null, DataGridViewContentAlignment al = DataGridViewContentAlignment.MiddleRight)
            {
                var c = new DataGridViewTextBoxColumn
                { Name = prop, DataPropertyName = prop, HeaderText = hdr, FillWeight = w, SortMode = DataGridViewColumnSortMode.Programmatic };
                if (fmt != null) c.DefaultCellStyle.Format = fmt;
                c.DefaultCellStyle.Alignment = al;
                g.Columns.Add(c);
            }
            Col("CustomerName",       "نام مشتری",          28, null, DataGridViewContentAlignment.MiddleRight);
            Col("BuyCount",           "دفعات خرید",         11, null, DataGridViewContentAlignment.MiddleCenter);
            Col("LastBuyDate",        "آخرین خرید",         13, null, DataGridViewContentAlignment.MiddleCenter);
            Col("AvgIntervalDays",    "میانگین فاصله",      12, "#,##0.#");
            Col("AvgQty",             "میانگین تعداد",      12, "#,##0.##");
            Col("MonthlyConsumption", "مصرف ماهانه",        12, "#,##0.##");
            Col("LastFi",             "آخرین فی",           12, "#,##0");
            Col("AvgFi",              "میانگین فی",         12, "#,##0");
            g.ColumnHeaderMouseClick += NiazDetail_HeaderClick;
            return g;
        }

        // ── رنگِ ردیف بر اساس فوریت ──────────────────────────
        private void NiazMain_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView g) return;
            if (g.Rows[e.RowIndex].DataBoundItem is not InventoryNeedResultDto d) return;
            if (e.CellStyle is null) return;
            Color fore = d.UrgencyStatus switch
            {
                "بحرانی"        => Color.FromArgb(190, 0, 0),
                "فوری"          => Color.FromArgb(210, 90, 0),
                "نیازمند سفارش" => Color.FromArgb(150, 110, 0),
                "تحت نظر"       => Color.FromArgb(0, 95, 140),
                _               => Color.FromArgb(90, 100, 120),
            };
            e.CellStyle.ForeColor = fore;
            // هنگام انتخاب (هایلایتِ آبی) متن سفید شود تا خوانا بماند
            e.CellStyle.SelectionForeColor = Color.White;
        }

        // ════════════════════════════════════════════════════
        //  اجرای تحلیل
        // ════════════════════════════════════════════════════
        private async Task RunNiazAnalysisAsync()
        {
            if (_dgvNiaz == null) return;
            _niazCts?.Cancel();
            _niazCts?.Dispose();
            _niazCts = new CancellationTokenSource();
            var ct = _niazCts.Token;

            if (_lblNiazCount != null) { _lblNiazCount.Text = "در حال تحلیل..."; _lblNiazCount.ForeColor = Color.FromArgb(0x38, 0xBD, 0xF8); }
            if (_btnNiazRefresh != null) _btnNiazRefresh.Enabled = false;

            try
            {
                // تحلیل روی ریسهٔ پس‌زمینه تا UI پاسخ‌گو بماند
                var list = await Task.Run(() => InventoryNeedAnalysisService.AnalyzeAsync(ct), ct);
                if (ct.IsCancellationRequested) return;
                _niazAll = list;
                PopulateNiazFilters();
                ApplyNiazFilter();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (_lblNiazCount != null) { _lblNiazCount.Text = "خطا در تحلیل"; _lblNiazCount.ForeColor = Color.Red; }
                MessageBox.Show("خطا در تحلیل نیاز انبار:\n" + ex.Message, "خطا",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (_btnNiazRefresh != null) _btnNiazRefresh.Enabled = true;
            }
        }

        // پر کردنِ کمبوهای فیلتر بر اساس نتایج
        private void PopulateNiazFilters()
        {
            // جدا کردنِ رویدادها تا پر کردنِ کمبوها فیلتر را بی‌جا صدا نزند
            _cmbNiazUrgency.SelectedIndexChanged  -= NiazComboChanged;
            _cmbNiazGroup.SelectedIndexChanged    -= NiazGroupChanged;

            void Fill(ComboBox cmb, IEnumerable<string> items)
            {
                var sel = cmb.SelectedItem?.ToString();
                cmb.BeginUpdate();
                cmb.Items.Clear();
                cmb.Items.Add(NiazAllText);
                foreach (var it in items) cmb.Items.Add(it);
                cmb.SelectedIndex = (sel != null && cmb.Items.Contains(sel)) ? cmb.Items.IndexOf(sel) : 0;
                cmb.EndUpdate();
            }

            Fill(_cmbNiazUrgency, new[] { "بحرانی", "فوری", "نیازمند سفارش", "تحت نظر", "فعلاً بدون نیاز" });
            Fill(_cmbNiazGroup, _niazAll.Select(r => r.GrohAsli).Where(s => !string.IsNullOrWhiteSpace(s))
                                        .Distinct().OrderBy(s => s));

            // گروهِ فرعی فقط بر اساسِ گروهِ اصلیِ انتخاب‌شده پر می‌شود (آبشاری)
            PopulateNiazSubGroups(_cmbNiazGroup.SelectedItem?.ToString());

            // اتصالِ یک‌بارهٔ رویدادِ تغییر (پس از پر شدن)
            _cmbNiazUrgency.SelectedIndexChanged  += NiazComboChanged;
            _cmbNiazGroup.SelectedIndexChanged    += NiazGroupChanged;
            // رویدادِ گروه فرعی داخلِ PopulateNiazSubGroups وصل شده است
        }

        // پر کردنِ گروهِ فرعی متناسب با گروهِ اصلیِ انتخاب‌شده
        private void PopulateNiazSubGroups(string? mainGroup)
        {
            _cmbNiazSubGroup.SelectedIndexChanged -= NiazComboChanged;

            var prev = _cmbNiazSubGroup.SelectedItem?.ToString();

            IEnumerable<InventoryNeedResultDto> src = _niazAll;
            if (!string.IsNullOrEmpty(mainGroup) && mainGroup != NiazAllText)
                src = src.Where(r => r.GrohAsli == mainGroup);

            var subs = src.Select(r => r.GrohFari)
                          .Where(s => !string.IsNullOrWhiteSpace(s))
                          .Distinct().OrderBy(s => s);

            _cmbNiazSubGroup.BeginUpdate();
            _cmbNiazSubGroup.Items.Clear();
            _cmbNiazSubGroup.Items.Add(NiazAllText);
            foreach (var s in subs) _cmbNiazSubGroup.Items.Add(s);
            // اگر انتخابِ قبلی هنوز در فهرستِ جدید هست حفظ شود، وگرنه «همه»
            _cmbNiazSubGroup.SelectedIndex =
                (prev != null && _cmbNiazSubGroup.Items.Contains(prev))
                    ? _cmbNiazSubGroup.Items.IndexOf(prev) : 0;
            _cmbNiazSubGroup.EndUpdate();

            _cmbNiazSubGroup.SelectedIndexChanged += NiazComboChanged;
        }

        private void NiazComboChanged(object? sender, EventArgs e) => ApplyNiazFilter();

        // تغییرِ گروهِ اصلی: ابتدا گروهِ فرعی را آبشاری به‌روز کن، سپس فیلتر را اعمال کن
        private void NiazGroupChanged(object? sender, EventArgs e)
        {
            PopulateNiazSubGroups(_cmbNiazGroup.SelectedItem?.ToString());
            ApplyNiazFilter();
        }

        // ════════════════════════════════════════════════════
        //  اعمالِ فیلترها روی نتایج
        // ════════════════════════════════════════════════════
        private void ApplyNiazFilter()
        {
            if (_dgvNiaz == null) return;

            string term   = _txtNiazSearch?.Text?.Trim() ?? "";
            string urg    = _cmbNiazUrgency?.SelectedItem?.ToString() ?? NiazAllText;
            string sub    = _cmbNiazSubGroup?.SelectedItem?.ToString() ?? NiazAllText;
            string grp    = _cmbNiazGroup?.SelectedItem?.ToString() ?? NiazAllText;
            bool zeroOnly = _chkNiazZeroStock?.Checked == true;
            bool urgOnly  = _chkNiazUrgentOnly?.Checked == true;

            IEnumerable<InventoryNeedResultDto> q = _niazAll;

            if (term.Length > 0)
                q = q.Where(r => (r.NamKala?.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                              || (r.KodKala?.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
            if (urg != NiazAllText)  q = q.Where(r => r.UrgencyStatus == urg);
            if (grp != NiazAllText)  q = q.Where(r => r.GrohAsli == grp);
            if (sub != NiazAllText)  q = q.Where(r => r.GrohFari == sub);
            if (zeroOnly)            q = q.Where(r => r.CurrentStock <= 0);
            if (urgOnly)             q = q.Where(r => r.UrgencyRank >= 2);

            var list = q.ToList();
            if (!string.IsNullOrEmpty(_niazSortCol))
                list = SortByProp(list, _niazSortCol, _niazSortAsc);

            _dgvNiaz.DataSource = null;
            _dgvNiaz.DataSource = new BindingList<InventoryNeedResultDto>(list);
            SetSortGlyph(_dgvNiaz, _niazSortCol, _niazSortAsc);

            if (_lblNiazCount != null)
            {
                _lblNiazCount.Text = list.Count == 0 ? "موردی یافت نشد" : $"{list.Count:N0} کالا";
                _lblNiazCount.ForeColor = list.Count > 0 ? Color.FromArgb(0x22, 0xC5, 0x5E) : Color.FromArgb(0xF5, 0x9E, 0x0B);
            }

            ShowNiazDetail();
        }

        // نمایشِ جزئیاتِ مشتری‌های کالای انتخاب‌شده
        private void ShowNiazDetail()
        {
            if (_dgvNiazDetail == null) return;
            if (_dgvNiaz?.CurrentRow?.DataBoundItem is InventoryNeedResultDto d)
            {
                var details = d.CustomerDetails ?? new();
                if (!string.IsNullOrEmpty(_niazDetSortCol))
                    details = SortByProp(details, _niazDetSortCol, _niazDetSortAsc);
                _dgvNiazDetail.DataSource = new BindingList<CustomerDemandDetailDto>(details);
                SetSortGlyph(_dgvNiazDetail, _niazDetSortCol, _niazDetSortAsc);
            }
            else
                _dgvNiazDetail.DataSource = null;
        }

        // ════════════════════════════════════════════════════
        //  سورتِ ستون‌ها (کلیک روی سرستون)
        // ════════════════════════════════════════════════════
        private void NiazMain_HeaderClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (_dgvNiaz == null || e.ColumnIndex < 0) return;
            string col = _dgvNiaz.Columns[e.ColumnIndex].Name;
            if (string.IsNullOrEmpty(col)) return;
            if (_niazSortCol == col) _niazSortAsc = !_niazSortAsc;
            else { _niazSortCol = col; _niazSortAsc = true; }
            ApplyNiazFilter();
        }

        private void NiazDetail_HeaderClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (_dgvNiazDetail == null || e.ColumnIndex < 0) return;
            string col = _dgvNiazDetail.Columns[e.ColumnIndex].Name;
            if (string.IsNullOrEmpty(col)) return;
            if (_niazDetSortCol == col) _niazDetSortAsc = !_niazDetSortAsc;
            else { _niazDetSortCol = col; _niazDetSortAsc = true; }
            ShowNiazDetail();
        }

        // مرتب‌سازیِ فهرست بر اساسِ یک پراپرتی (با Reflection؛ عددی و رشته‌ای را درست مقایسه می‌کند)
        private static List<T> SortByProp<T>(IEnumerable<T> src, string prop, bool asc)
        {
            var p = typeof(T).GetProperty(prop);
            if (p == null) return src.ToList();
            return (asc
                ? src.OrderBy(x => p.GetValue(x) ?? "", NiazValueComparer.Instance)
                : src.OrderByDescending(x => p.GetValue(x) ?? "", NiazValueComparer.Instance)).ToList();
        }

        private static void SetSortGlyph(DataGridView g, string col, bool asc)
        {
            foreach (DataGridViewColumn c in g.Columns) c.HeaderCell.SortGlyphDirection = SortOrder.None;
            if (!string.IsNullOrEmpty(col) && g.Columns.Contains(col))
                g.Columns[col].HeaderCell.SortGlyphDirection = asc ? SortOrder.Ascending : SortOrder.Descending;
        }

        private sealed class NiazValueComparer : IComparer<object>
        {
            public static readonly NiazValueComparer Instance = new();
            public int Compare(object? a, object? b)
            {
                if (a == null && b == null) return 0;
                if (a == null) return -1;
                if (b == null) return 1;
                if (a.GetType() == b.GetType() && a is IComparable ca) return ca.CompareTo(b);
                if (double.TryParse(a.ToString(), out var da) && double.TryParse(b.ToString(), out var db))
                    return da.CompareTo(db);
                return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
