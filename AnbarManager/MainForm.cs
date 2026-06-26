using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnbarManager
{
    public partial class MainForm : Form
    {
        private AppSettings _settings = AppSettings.Load();
        private CancellationTokenSource? _cts;

        // ── تم ────────────────────────────────────────────────
        private AppTheme _theme       = ThemeManager.Themes["dark"];
        private Button?  _activeNavBtn;
        private bool     _settingsBuilt = false;

        // ── جستجو ─────────────────────────────────────────────
        private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 300 };
        private readonly BindingSource              _searchSource      = new();
        private readonly BindingSource              _priceSearchSource = new();
        private CancellationTokenSource?            _searchCts;
        private bool                                _searchGridBuilt = false;

        // ── تاریخچه کالا — مستقیم به DataTable وصل می‌شود (بدون BindingSource) ──
        private DataGridView? _dgvKharid, _dgvForosh, _dgvKharidPY, _dgvForoshPY;
        private CancellationTokenSource? _historyCts;
        private Label? _lblCountKharid, _lblCountForosh, _lblCountKharidPY, _lblCountForoshPY;

        // ── ساید بار ──────────────────────────────────────────
        private bool _sidebarExpanded = true;

        // ── قیمت تلفنی ────────────────────────────────────────
        private System.Data.DataTable? _phonePriceData = null;
        private DataGridView? _dgvPhonePrice        = null;
        private Label?        _lblPhonePriceMode    = null;
        private Button?       _btnPhonePriceSubmit  = null;
        private Button?       _btnPhonePriceEdit    = null;
        private Button?       _btnPhonePriceSave    = null;
        private Button?       _btnPhonePriceCancel  = null;
        private Button?       _btnPhonePriceExcel   = null;
        private bool          _formattingMoney      = false;

        // ── پنل قیمت تلفنی در صفحه جستجو ─────────────────────────
        private DataGridView? _dgvRecentPhonePrice  = null;

        // ── گردش کالا ───────────────────────────────────────────────
        private bool          _gardeshPageBuilt = false;
        private DataGridView? _dgvGardesh       = null;
        private Label?        _lblGardeshCount  = null;
        private CancellationTokenSource? _gardeshCts = null;
        private DataTable?    _gardeshFullData  = null;   // داده کامل برای فیلتر چک‌باکس
        private CheckBox?     _chkGKharid      = null;
        private CheckBox?     _chkGForosh      = null;
        private CheckBox?     _chkGBKharid     = null;
        private CheckBox?     _chkGBForosh     = null;
        // محدوده جستجو
        private CheckBox?     _chkGSrchKala    = null;
        private CheckBox?     _chkGSrchTaraf   = null;
        private CheckBox?     _chkGSrchFactur  = null;
        private CheckBox?     _chkGSrchJam     = null;
        private CheckBox?     _chkGSrchFi      = null;
        // فیلتر ستونی و سورت
        private TextBox?  _txtGardeshSearch = null;   // برای ناوبری از صفحه جستجو
        private readonly Dictionary<string, string> _gardeshColFilters = new(StringComparer.Ordinal);
        private string        _gardeshSortCol  = "";
        private System.ComponentModel.ListSortDirection _gardeshSortDir =
            System.ComponentModel.ListSortDirection.Ascending;
        private Label?        _lblGardeshActiveFilters = null;

        // ── ماشین حساب ──────────────────────────────────────────────
        private bool     _calcPageBuilt = false;
        private bool     _calcBusy      = false;   // جلوگیری از recursion در TextChanged
        private TextBox[] _calcQty   = Array.Empty<TextBox>();
        private TextBox[] _calcFi    = Array.Empty<TextBox>();
        private TextBox[] _calcTotal = Array.Empty<TextBox>();
        private Label?   _lblCalcGrand = null;
        // ۴ slot ذخیره: هر slot شامل ۲۰ مقدار (۱۰ تعداد + ۱۰ فی) — از settings بارگذاری می‌شود
        private decimal[,] _calcSlots = new decimal[4, 20];

        // ── پنل آمار کالا (کنار لیست قیمت) ────────────────────────
        private Panel?  _pnlProductStats  = null;
        private Label?  _lblStatsTitle    = null;
        private Label?  _lblStatKQty      = null;   // تعداد خرید امسال
        private Label?  _lblStatFQty      = null;   // تعداد فروش امسال
        private Label?  _lblStatKFi       = null;   // میانگین فی خرید امسال
        private Label?  _lblStatFFi       = null;   // میانگین فی فروش امسال
        private Label?  _lblStatKQtyPY    = null;   // تعداد خرید سال قبل
        private Label?  _lblStatFQtyPY    = null;   // تعداد فروش سال قبل
        private Label?  _lblStatKFiPY     = null;   // میانگین فی خرید سال قبل
        private Label?  _lblStatFFiPY     = null;   // میانگین فی فروش سال قبل

        public MainForm() => InitializeComponent();

        // ══════════════════════════════════════════════════════
        //  راه‌اندازی
        // ══════════════════════════════════════════════════════
        private void MainForm_Load(object? sender, EventArgs e)
        {
            // آیکون برنامه
            try
            {
                var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "Click.ico");
                if (File.Exists(iconPath))
                    this.Icon = new System.Drawing.Icon(iconPath);
            }
            catch { }

            try
            {
                DatabaseHelper.EnsureDatabase();
                DatabaseHelper.EnsureAllTables(_settings.Tables);
                DatabaseHelper.EnsureAllTables(_settings.LastYearTables);
                DatabaseHelper.EnsureListPriceTable();
                DatabaseHelper.EnsureListPriceHistoryTable();
                DatabaseHelper.EnsurePhonePriceTable();
                DatabaseHelper.EnsureFaktorJamTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در اتصال به پایگاه داده:\n\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // محاسبه JamHarSatr برای داده‌های قدیمی — در پس‌زمینه، بدون block کردن UI
            _ = DatabaseHelper.RecalculateAllJamHarSatrAsync();

            // بارگذاری آخرین پوشه‌ها
            if (!string.IsNullOrEmpty(_settings.LastFolder) &&
                Directory.Exists(_settings.LastFolder))
            {
                txtFolder.Text         = _settings.LastFolder;
                btnStartImport.Enabled = true;
            }
            if (!string.IsNullOrEmpty(_settings.LastPriceFolder) &&
                Directory.Exists(_settings.LastPriceFolder))
                txtPriceFolder.Text = _settings.LastPriceFolder;

            if (!string.IsNullOrEmpty(_settings.LastYearFolder) &&
                Directory.Exists(_settings.LastYearFolder))
            {
                txtLastYearFolder.Text    = _settings.LastYearFolder;
                btnUpdateLastYear.Enabled = true;
            }
            BuildLastYearStatusRows();

            // پر کردن ComboBox جداول (امسال + سال قبل)
            cmbTable.Items.Clear();
            foreach (var t in _settings.Tables)
                cmbTable.Items.Add(t.DisplayName);
            foreach (var t in _settings.LastYearTables)
                cmbTable.Items.Add("↩ " + t.DisplayName);
            if (cmbTable.Items.Count > 0)
                cmbTable.SelectedIndex = 0;

            // ساخت سطرهای وضعیت
            BuildStatusRows();
            BuildPriceSourceRows();

            // راه‌اندازی تایمر جستجو
            _searchTimer.Tick += SearchTimer_Tick;

            // بارگذاری تم — برنامه «فقط تاریک» (پالت CLICK) است
            _theme = ThemeManager.Themes["dark"];
            ApplyTheme(_theme, applyDwm: false);   // Handle هنوز نساخته — DWM در Shown
            ApplyFont(_settings.FontFamily, _settings.FontSize,
                       ParseFontEffect(_settings.FontEffect));

            // DWM بعد از اینکه پنجره نمایش داده شد (Handle آماده است)
            this.Shown += (s, e) =>
            {
                ThemeManager.ApplyDwm(this.Handle, _theme.IsDark, false);

                // تنظیم اندازه بخش‌های صفحه بروزرسانی — auto-fit به تعداد ردیف‌ها
                const int rowPx = 22;   // ارتفاع هر ردیف ListView
                const int hdrPx = 23;   // ارتفاع هدر ListView

                int lvwMainH = hdrPx + _settings.Tables.Count         * rowPx + 4;
                int lvwLYH   = hdrPx + _settings.LastYearTables.Count * rowPx + 4;

                // پنل سال قبل = هدر(28) + پوشه(34) + دکمه(38) + ListView
                int lyPanelH = 28 + 34 + 38 + lvwLYH;

                // حداقل ارتفاع مورد نیاز برای splitUpdateSub
                int minSubH = splitUpdateSub.Panel1MinSize
                            + splitUpdateSub.SplitterWidth
                            + splitUpdateSub.Panel2MinSize;   // = 165

                int h = splitUpdateMain.Height;
                int minMainTotal = Math.Max(splitUpdateMain.Panel1MinSize, minSubH + 30)
                                 + splitUpdateMain.SplitterWidth
                                 + splitUpdateMain.Panel2MinSize;

                if (h > minMainTotal)
                {
                    if (_settings.UpdateSplitMain > 0 && _settings.UpdateSplitMain != -1)
                    {
                        splitUpdateMain.SplitterDistance = Math.Min(_settings.UpdateSplitMain,
                            h - splitUpdateMain.Panel2MinSize - splitUpdateMain.SplitterWidth);
                    }
                    else
                    {
                        // Panel2 = پنل سال قبل، اما Panel1 باید حداقل (minSubH + 30) باشد
                        int minP1 = Math.Max(splitUpdateMain.Panel1MinSize, minSubH + 30);
                        int p2 = Math.Max(splitUpdateMain.Panel2MinSize,
                                  Math.Min(lyPanelH, h - minP1 - splitUpdateMain.SplitterWidth));
                        splitUpdateMain.SplitterDistance = h - p2 - splitUpdateMain.SplitterWidth;
                    }

                    int h2 = splitUpdateSub.Height;
                    if (h2 > minSubH + 10)
                    {
                        if (_settings.UpdateSplitSub > 0 && _settings.UpdateSplitSub != -1)
                        {
                            splitUpdateSub.SplitterDistance = Math.Min(_settings.UpdateSplitSub,
                                h2 - splitUpdateSub.Panel2MinSize - splitUpdateSub.SplitterWidth);
                        }
                        else
                        {
                            splitUpdateSub.SplitterDistance = Math.Max(splitUpdateSub.Panel1MinSize,
                                Math.Min(lvwMainH,
                                    h2 - splitUpdateSub.Panel2MinSize - splitUpdateSub.SplitterWidth));
                        }
                    }
                }
            };

            // ذخیره موقعیت تقسیم‌کننده‌ها هنگام تغییر
            splitUpdateMain.SplitterMoved += (s, e) =>
            {
                _settings.UpdateSplitMain = splitUpdateMain.SplitterDistance;
                _settings.Save();
            };
            splitUpdateSub.SplitterMoved += (s, e) =>
            {
                _settings.UpdateSplitSub = splitUpdateSub.SplitterDistance;
                _settings.Save();
            };

            // پیش‌فرض: صفحه به‌روزرسانی
            ShowPage(pnlUpdate);
            SetActiveNav(btnNavUpdate);
        }

        // ══════════════════════════════════════════════════════
        //  ناوبری
        // ══════════════════════════════════════════════════════
        private void btnNavHome_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlHome); SetActiveNav(btnNavHome);
        }
        private void btnNavSearch_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlSearch); SetActiveNav(btnNavSearch);

            // تقسیم 50/50 هنگام اولین باز شدن (فقط اگر عرض کافی باشد)
            int minNeeded = splitSearch.Panel1MinSize + splitSearch.Panel2MinSize + splitSearch.SplitterWidth;
            if (splitSearch.Width > minNeeded)
                splitSearch.SplitterDistance = splitSearch.Width / 2;

            // اولین بار که صفحه جستجو باز می‌شه گریدها رو می‌سازیم
            if (!_searchGridBuilt) BuildSearchGrid();
            RefreshRecentPhonePricePanel();
            StyleTree(pnlSearch);
        }
        private void btnNavUpdate_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlUpdate); SetActiveNav(btnNavUpdate);
        }
        private void btnNavSettings_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlSettings); SetActiveNav(btnNavSettings);
            BuildSettingsPage();   // همیشه بازسازی می‌شود تا تم جدید منعکس شود
            StyleTree(pnlSettings);
        }

        private void btnNavPhonePrice_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlPhonePrice); SetActiveNav(btnNavPhonePrice);
            BuildPhonePricePage();
            StyleTree(pnlPhonePrice);
        }

        private void btnNavCalc_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlCalc); SetActiveNav(btnNavCalc);
            if (!_calcPageBuilt) BuildCalcPage();
            StyleTree(pnlCalc);
        }

        private void btnNavGardesh_Click(object? sender, EventArgs e)
        {
            ShowPage(pnlGardesh); SetActiveNav(btnNavGardesh);
            if (!_gardeshPageBuilt) BuildGardeshPage();
            StyleTree(pnlGardesh);
        }

        private void ShowPage(Panel page)
        {
            pnlHome.Visible       = false;
            pnlSearch.Visible     = false;
            pnlUpdate.Visible     = false;
            pnlSettings.Visible   = false;
            pnlPhonePrice.Visible = false;
            pnlCalc.Visible       = false;
            pnlGardesh.Visible    = false;
            pnlMoayan.Visible     = false;
            pnlNiazAnbar.Visible  = false;
            page.Visible          = true;
        }

        private void SetActiveNav(Button active)
        {
            _activeNavBtn = active;
            foreach (Control c in pnlSidebar.Controls)
                if (c is Button b)
                {
                    b.BackColor = _theme.SidebarBack;
                    b.ForeColor = _theme.SidebarText;
                }
            active.BackColor = _theme.SidebarActive;
            active.ForeColor = System.Drawing.Color.White;
        }

        // ══════════════════════════════════════════════════════
        //  انتخاب پوشه
        // ══════════════════════════════════════════════════════
        private void btnSelectFolder_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog();
            dlg.Description  = "پوشه‌ای که فایل‌های اکسل جداول اصلی در آن هستند را انتخاب کنید";
            dlg.SelectedPath = txtFolder.Text;

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtFolder.Text         = dlg.SelectedPath;
                _settings.LastFolder   = dlg.SelectedPath;
                _settings.Save();
                btnStartImport.Enabled = true;
                ResetStatusRows();
            }
        }

        private void btnSelectPriceFolder_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog();
            dlg.Description  = "پوشه‌ای که فایل‌های اکسل لیست قیمت در آن هستند را انتخاب کنید";
            dlg.SelectedPath = !string.IsNullOrEmpty(txtPriceFolder.Text)
                ? txtPriceFolder.Text
                : txtFolder.Text;   // پیشنهاد: همان پوشه اصلی

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtPriceFolder.Text        = dlg.SelectedPath;
                _settings.LastPriceFolder  = dlg.SelectedPath;
                _settings.Save();
                // ریست وضعیت منابع لیست قیمت
                foreach (ListViewItem item in lvwPriceSources.Items)
                {
                    item.SubItems[1].Text = "—";
                    item.ForeColor        = SystemColors.WindowText;
                    item.ToolTipText      = "";
                }
            }
        }

        // ── بروزرسانی داده‌های سال قبل ──────────────────────────
        private void btnSelectLastYearFolder_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog();
            dlg.Description  = "پوشه فایل‌های اکسل سال قبل (خرید/فروش ۱۴۰۳ و ...)";
            dlg.SelectedPath = !string.IsNullOrEmpty(txtLastYearFolder.Text)
                ? txtLastYearFolder.Text
                : txtFolder.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtLastYearFolder.Text    = dlg.SelectedPath;
                _settings.LastYearFolder  = dlg.SelectedPath;
                _settings.Save();
                btnUpdateLastYear.Enabled = true;
                foreach (ListViewItem item in lvwLastYearStatus.Items)
                    item.SubItems[1].Text = "—";
            }
        }

        private async void btnUpdateLastYear_Click(object? sender, EventArgs e)
        {
            string folder = txtLastYearFolder.Text.Trim();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show("لطفاً ابتدا یک پوشه معتبر انتخاب کنید.",
                    "توجه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnUpdateLastYear.Enabled = false;
            btnStartImport.Enabled    = false;
            btnCancel.Visible         = true;
            btnCancel.Enabled         = true;

            foreach (ListViewItem item in lvwLastYearStatus.Items)
                item.SubItems[1].Text = "—";

            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            var progress = new Progress<ImportResult>(r =>
            {
                foreach (ListViewItem item in lvwLastYearStatus.Items)
                {
                    if (item.Tag is TableSetting ts && ts.TableName == r.Table.TableName)
                    {
                        bool ok = r.Status == ImportStatus.Success;
                        item.SubItems[1].Text = ok ? "✓" : (r.Status == ImportStatus.FileNotFound ? "⚠ فایل نیست" : "✗ " + r.Error);
                        item.SubItems[2].Text = r.TotalRead.ToString("N0");
                        item.SubItems[3].Text = r.Inserted.ToString("N0");
                        item.SubItems[4].Text = r.Skipped.ToString("N0");
                        item.ForeColor        = ok ? Color.DarkGreen : Color.OrangeRed;
                        break;
                    }
                }
            });

            try
            {
                await ImportEngine.RunAllAsync(folder, _settings.LastYearTables, false, progress, ct);
                lblGlobalStatus.Text      = "✓  داده‌های سال قبل بروزرسانی شدند.";
                lblGlobalStatus.ForeColor = Color.DarkGreen;
            }
            catch (OperationCanceledException)
            {
                lblGlobalStatus.Text      = "⚠  لغو شد.";
                lblGlobalStatus.ForeColor = Color.OrangeRed;
            }
            catch (Exception ex)
            {
                lblGlobalStatus.Text      = "✗  خطا: " + ex.Message;
                lblGlobalStatus.ForeColor = Color.Red;
            }
            finally
            {
                _cts?.Dispose(); _cts = null;
                btnUpdateLastYear.Enabled = true;
                btnStartImport.Enabled    = true;
                btnCancel.Visible         = false;
            }
        }

        private void BuildLastYearStatusRows()
        {
            lvwLastYearStatus.Items.Clear();
            foreach (var t in _settings.LastYearTables)
            {
                var item = new ListViewItem(t.DisplayName) { Tag = t };
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                lvwLastYearStatus.Items.Add(item);
            }
        }

        // ══════════════════════════════════════════════════════
        //  شروع / لغو Import
        // ══════════════════════════════════════════════════════
        private async void btnStartImport_Click(object? sender, EventArgs e)
        {
            string folder = txtFolder.Text.Trim();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show("لطفاً ابتدا یک پوشه معتبر انتخاب کنید.",
                    "توجه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // UI — شروع
            btnStartImport.Enabled  = false;
            btnUpdatePrices.Enabled = false;
            btnCancel.Visible       = true;
            btnCancel.Enabled       = true;
            btnSelectFolder.Enabled = false;
            ResetStatusRows();

            _cts = new CancellationTokenSource();
            var ct       = _cts.Token;
            var progress = new Progress<ImportResult>(OnProgress);

            try
            {
                await ImportEngine.RunAllAsync(folder, _settings.Tables, false, progress, ct);

                lblGlobalStatus.Text      = "✓  به‌روزرسانی کامل شد.";
                lblGlobalStatus.ForeColor = Color.DarkGreen;
            }
            catch (OperationCanceledException)
            {
                lblGlobalStatus.Text      = "⚠  عملیات لغو شد.";
                lblGlobalStatus.ForeColor = Color.OrangeRed;
            }
            catch (Exception ex)
            {
                lblGlobalStatus.Text      = "✗  خطای کلی: " + ex.Message;
                lblGlobalStatus.ForeColor = Color.Red;
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                btnStartImport.Enabled  = true;
                btnUpdatePrices.Enabled = true;
                btnCancel.Visible       = false;
                btnSelectFolder.Enabled = true;
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            _cts?.Cancel();
            btnCancel.Enabled = false;
        }

        // ── به‌روزرسانی ListView وضعیت ───────────────────────
        private void OnProgress(ImportResult result)
        {
            foreach (ListViewItem item in lvwStatus.Items)
            {
                if (item.Tag is TableSetting ts &&
                    ts.TableName == result.Table.TableName)
                {
                    item.SubItems[1].Text = result.StatusText;
                    item.SubItems[2].Text = result.TotalRead > 0 ? result.TotalRead.ToString("N0") : "—";
                    item.SubItems[3].Text = result.Inserted  > 0 ? result.Inserted.ToString("N0")  : "—";
                    item.SubItems[4].Text = result.Skipped   > 0 ? result.Skipped.ToString("N0")   : "—";

                    item.ForeColor = result.Status switch
                    {
                        ImportStatus.Running      => Color.DarkBlue,
                        ImportStatus.Success      => Color.DarkGreen,
                        ImportStatus.FileNotFound => Color.OrangeRed,
                        ImportStatus.Error        => Color.Red,
                        _                         => SystemColors.WindowText
                    };

                    if (result.Status == ImportStatus.Error && result.Error != null)
                        item.ToolTipText = result.Error;

                    lblGlobalStatus.Text      = $"در حال پردازش: {result.Table.DisplayName}";
                    lblGlobalStatus.ForeColor = Color.DarkBlue;
                    break;
                }
            }

        }

        private void BuildStatusRows()
        {
            lvwStatus.Items.Clear();
            foreach (var t in _settings.Tables)
            {
                var item = new ListViewItem(t.DisplayName) { Tag = t };
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                item.SubItems.Add("—");
                lvwStatus.Items.Add(item);
            }
        }

        private void ResetStatusRows()
        {
            lblGlobalStatus.Text      = "";
            lblGlobalStatus.ForeColor = SystemColors.WindowText;
            foreach (ListViewItem item in lvwStatus.Items)
            {
                item.SubItems[1].Text = "—";
                item.SubItems[2].Text = "—";
                item.SubItems[3].Text = "—";
                item.SubItems[4].Text = "—";
                item.ForeColor        = SystemColors.WindowText;
                item.ToolTipText      = "";
            }
            // ریست وضعیت منابع لیست قیمت (تیک‌ها حفظ می‌شوند)
            foreach (ListViewItem item in lvwPriceSources.Items)
            {
                item.SubItems[1].Text = "—";
                item.ForeColor        = SystemColors.WindowText;
                item.ToolTipText      = "";
            }
        }

        // ══════════════════════════════════════════════════════
        //  تنظیمات — ComboBox انتخاب جدول
        // ══════════════════════════════════════════════════════
        private void cmbTable_SelectedIndexChanged(object? sender, EventArgs e)
        {
            LoadColumnGrid();
        }

        private TableSetting? GetSelectedTable()
        {
            int idx = cmbTable.SelectedIndex;
            if (idx < 0) return null;
            if (idx < _settings.Tables.Count)
                return _settings.Tables[idx];
            int lyIdx = idx - _settings.Tables.Count;
            return lyIdx < _settings.LastYearTables.Count ? _settings.LastYearTables[lyIdx] : null;
        }

        private void LoadColumnGrid()
        {
            var table = GetSelectedTable();
            if (table == null) return;
            txtExcelFile.Text = table.ExcelFile;

            dgvColumns.Rows.Clear();
            foreach (var col in table.Columns)
            {
                int rowIdx = dgvColumns.Rows.Add();
                var row    = dgvColumns.Rows[rowIdx];
                row.Cells[0].Value = col.DbColumn;
                row.Cells[1].Value = col.ExcelHeader;
                row.Cells[2].Value = col.DataType;
                row.Cells[3].Value = col.IsKey;
            }
        }

        // ══════════════════════════════════════════════════════
        //  تنظیمات — افزودن / حذف ستون
        // ══════════════════════════════════════════════════════
        private void btnAddColumn_Click(object? sender, EventArgs e)
        {
            int rowIdx = dgvColumns.Rows.Add();
            var row    = dgvColumns.Rows[rowIdx];
            row.Cells[2].Value = "Text";
            row.Cells[3].Value = false;
            dgvColumns.ClearSelection();
            row.Selected = true;
            dgvColumns.CurrentCell = row.Cells[0];
            dgvColumns.BeginEdit(true);
        }

        private void btnRemoveColumn_Click(object? sender, EventArgs e)
        {
            // حذف سطرهای انتخاب‌شده (به صورت معکوس برای جلوگیری از تغییر ایندکس)
            var toRemove = new System.Collections.Generic.List<DataGridViewRow>();
            foreach (DataGridViewRow row in dgvColumns.SelectedRows)
                if (!row.IsNewRow) toRemove.Add(row);

            foreach (var row in toRemove)
                dgvColumns.Rows.Remove(row);
        }

        // ══════════════════════════════════════════════════════
        //  تنظیمات — ذخیره
        // ══════════════════════════════════════════════════════
        // ══════════════════════════════════════════════════════
        //  جستجوی کالا
        // ══════════════════════════════════════════════════════

        /// <summary>ساخت هر دو گرید جستجو — یک بار فراخوانی می‌شود</summary>
        private void BuildSearchGrid()
        {
            var anbarTable = _settings.Tables.FirstOrDefault(t => t.TableName == "anbar");
            if (anbarTable == null || anbarTable.Columns.Count == 0) return;

            // ── گرید موجودی انبار ─────────────────────────────
            dgvSearch.Columns.Clear();
            foreach (var col in anbarTable.Columns)
            {
                dgvSearch.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = col.DbColumn,
                    HeaderText       = col.ExcelHeader,
                    Name             = col.DbColumn,
                    SortMode         = DataGridViewColumnSortMode.Programmatic,
                    Visible          = col.DbColumn is "NamKala" or "Mojodi",
                    MinimumWidth     = 60
                });
            }
            if (dgvSearch.Columns.Contains("NamKala"))
                dgvSearch.Columns["NamKala"].FillWeight = 65;
            if (dgvSearch.Columns.Contains("Mojodi"))
                dgvSearch.Columns["Mojodi"].FillWeight = 35;
            // ترتیب نمایش: موجودی اول، نام کالا دوم
            if (dgvSearch.Columns.Contains("Mojodi"))
                dgvSearch.Columns["Mojodi"].DisplayIndex = 0;
            if (dgvSearch.Columns.Contains("NamKala"))
                dgvSearch.Columns["NamKala"].DisplayIndex = 1;
            dgvSearch.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _searchSource.DataSource = null;
            dgvSearch.DataSource     = _searchSource;
            // Mojodi ستون متنی است → برای سورت عددی به _MojodiNum نگاشت می‌شود
            AttachSortHandler(dgvSearch, _searchSource,
                new System.Collections.Generic.Dictionary<string,string> { ["Mojodi"] = "_MojodiNum" });
            BuildSearchContextMenu(anbarTable);

            // ── گرید لیست قیمت — ترتیب: قیمت | نام کالا | منبع ──
            dgvPriceSearch.Columns.Clear();
            dgvPriceSearch.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Price", HeaderText = "قیمت",
                Name = "Price", SortMode = DataGridViewColumnSortMode.Programmatic,
                FillWeight = 35, MinimumWidth = 80
            });
            dgvPriceSearch.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "NamKala", HeaderText = "نام کالا",
                Name = "NamKala", SortMode = DataGridViewColumnSortMode.Programmatic,
                FillWeight = 65, MinimumWidth = 80
            });
            dgvPriceSearch.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "SourceFile", HeaderText = "منبع",
                Name = "SourceFile", SortMode = DataGridViewColumnSortMode.Programmatic,
                FillWeight = 22, MinimumWidth = 55,
                Visible = false
            });
            dgvPriceSearch.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _priceSearchSource.DataSource = null;
            dgvPriceSearch.DataSource     = _priceSearchSource;
            dgvPriceSearch.CellFormatting += DgvPriceSearch_CellFormatting;
            AttachSortHandler(dgvPriceSearch, _priceSearchSource);

            _searchGridBuilt = true;

            // ── پنل قیمت‌های تلفنی اخیر ─────────────────────────────
            BuildRecentPhonePricePanel();

            // ── پنل آمار کالا (کنار لیست قیمت در Panel2) ────────────
            BuildProductStatsPanel();

            // سیم‌کشی SelectionChanged برای بارگذاری تاریخچه
            dgvSearch.SelectionChanged += DgvSearch_SelectionChanged;

            // دابل‌کلیک → نمایش گردش کالا
            dgvSearch.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (dgvSearch.Rows[e.RowIndex].DataBoundItem is not System.Data.DataRowView drv) return;
                string namKala = drv["NamKala"]?.ToString()?.Trim() ?? "";
                if (namKala.Length > 0) NavigateToGardesh(namKala);
            };

            BuildHistoryPanels();

            // نمایش اولیه
            _ = RunSearchAsync();
        }

        // ══════════════════════════════════════════════════════
        //  پنل آخرین قیمت‌های تلفنی (در صفحه جستجو)
        // ══════════════════════════════════════════════════════

        private void BuildRecentPhonePricePanel()
        {
            var t = _theme;

            // ── پنل بیرونی ──────────────────────────────────────────
            var pnlOuter = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 168,
                BackColor = Color.FromArgb(240, 244, 252),
                Padding   = new Padding(6, 4, 6, 4)
            };

            // ── هدر ─────────────────────────────────────────────────
            var pnlHdr = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 30,
                BackColor = Color.FromArgb(210, 225, 255)
            };
            var lblHdr = new Label
            {
                Text      = "📞  آخرین قیمت‌های تلفنی",
                Dock      = DockStyle.Fill,
                Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 50, 120),
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 8, 0)
            };
            pnlHdr.Controls.Add(lblHdr);

            // ── DataGridView فشرده ───────────────────────────────────
            _dgvRecentPhonePrice = new DataGridView
            {
                Dock                  = DockStyle.Fill,
                AllowUserToAddRows    = false,
                AllowUserToDeleteRows = false,
                ReadOnly              = true,
                RowHeadersVisible     = false,
                SelectionMode         = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns   = false,
                Font                  = new Font("Tahoma", 9.5f),
                ColumnHeadersHeight   = 28,
                RightToLeft           = RightToLeft.Yes,
                BackgroundColor       = Color.White,
                BorderStyle           = BorderStyle.None,
                GridColor             = Color.FromArgb(210, 218, 235),
                MultiSelect           = false,
                ShowCellToolTips      = true
            };
            _dgvRecentPhonePrice.RowTemplate.Height = 26;
            _dgvRecentPhonePrice.DefaultCellStyle.BackColor         = Color.White;
            _dgvRecentPhonePrice.DefaultCellStyle.ForeColor         = Color.FromArgb(20, 40, 80);
            _dgvRecentPhonePrice.DefaultCellStyle.Alignment         = DataGridViewContentAlignment.MiddleRight;
            _dgvRecentPhonePrice.DefaultCellStyle.SelectionBackColor = Color.FromArgb(180, 210, 250);
            _dgvRecentPhonePrice.DefaultCellStyle.SelectionForeColor = Color.Black;
            _dgvRecentPhonePrice.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(234, 239, 255);
            _dgvRecentPhonePrice.AlternatingRowsDefaultCellStyle.ForeColor = Color.FromArgb(20, 40, 80);
            _dgvRecentPhonePrice.ColumnHeadersDefaultCellStyle.Font        = new Font("Tahoma", 9f, FontStyle.Bold);
            _dgvRecentPhonePrice.ColumnHeadersDefaultCellStyle.BackColor   = Color.FromArgb(210, 225, 255);
            _dgvRecentPhonePrice.ColumnHeadersDefaultCellStyle.Alignment   = DataGridViewContentAlignment.MiddleRight;
            _dgvRecentPhonePrice.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            _dgvRecentPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Tarikh",         HeaderText="تاریخ",       DataPropertyName="Tarikh",         FillWeight=18, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvRecentPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamKala",        HeaderText="نام کالا",    DataPropertyName="NamKala",        FillWeight=30, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvRecentPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="FiKharid",       HeaderText="فی خرید",     DataPropertyName="FiKharid",       FillWeight=18, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvRecentPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamForoshandeh", HeaderText="فروشنده",     DataPropertyName="NamForoshandeh", FillWeight=22, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvRecentPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="QimatDolar",     HeaderText="دلار",        DataPropertyName="QimatDolar",     FillWeight=12, SortMode=DataGridViewColumnSortMode.NotSortable });

            _dgvRecentPhonePrice.CellFormatting += PhonePriceMoney_CellFormatting;

            pnlOuter.Controls.Add(_dgvRecentPhonePrice);   // Fill — اول
            pnlOuter.Controls.Add(pnlHdr);                  // Top — بالاترین

            // بعد از pnlHistoryArea (Bottom) اضافه می‌شود تا زیر آن قرار گیرد
            pnlSearch.Controls.Add(pnlOuter);
        }

        private void RefreshRecentPhonePricePanel(string? term = null)
        {
            if (_dgvRecentPhonePrice == null) return;
            try
            {
                var dt = DatabaseHelper.GetRecentPhonePrices(5, term);
                _dgvRecentPhonePrice.DataSource = null;
                _dgvRecentPhonePrice.DataSource = dt;

                var pnlOuter = _dgvRecentPhonePrice.Parent as Panel;
                if (pnlOuter == null) return;

                if (dt.Rows.Count > 0)
                {
                    var lbl = pnlOuter.Controls.OfType<Panel>().FirstOrDefault()
                                     ?.Controls.OfType<Label>().FirstOrDefault();
                    if (lbl != null)
                        lbl.Text = string.IsNullOrWhiteSpace(term)
                            ? "📞  آخرین قیمت‌های تلفنی"
                            : $"📞  قیمت تلفنی — «{term.Trim()}»";
                    pnlOuter.Visible = true;
                }
                else
                {
                    pnlOuter.Visible = false;
                }
            }
            catch { /* جدول هنوز نساخته شده — نادیده بگیر */ }
        }

        // ══════════════════════════════════════════════════════
        //  پنل آمار کالا (Panel2 — بالای لیست قیمت)
        // ══════════════════════════════════════════════════════

        private void BuildProductStatsPanel()
        {
            // ── پنل بیرونی ──────────────────────────────────────────
            _pnlProductStats = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 152,
                BackColor = Color.FromArgb(245, 248, 255),
                Padding   = new Padding(0),
                Visible   = false
            };

            // ── هدر ─────────────────────────────────────────────────
            _lblStatsTitle = new Label
            {
                Dock      = DockStyle.Top,
                Height    = 26,
                Text      = "📊 آمار کالا",
                Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(210, 225, 255),
                ForeColor = Color.FromArgb(30, 50, 120),
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 8, 0)
            };

            // ── TableLayoutPanel: ۳ ستون × ۵ ردیف ──────────────────
            var tlp = new TableLayoutPanel
            {
                Dock            = DockStyle.Fill,
                ColumnCount     = 3,
                RowCount        = 5,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                RightToLeft     = RightToLeft.Yes
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));  // برچسب ردیف
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));  // امسال
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));  // سال قبل
            for (int i = 0; i < 5; i++)
                tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

            // ردیف هدر
            tlp.Controls.Add(MakeStatHdr(""),        0, 0);
            tlp.Controls.Add(MakeStatHdr("امسال"),   1, 0);
            tlp.Controls.Add(MakeStatHdr("سال قبل"), 2, 0);

            // مقادیر
            _lblStatKQty   = MakeStatVal("—");
            _lblStatFQty   = MakeStatVal("—");
            _lblStatKFi    = MakeStatVal("—");
            _lblStatFFi    = MakeStatVal("—");
            _lblStatKQtyPY = MakeStatVal("—");
            _lblStatFQtyPY = MakeStatVal("—");
            _lblStatKFiPY  = MakeStatVal("—");
            _lblStatFFiPY  = MakeStatVal("—");

            // ردیف ۱: تعداد خرید
            tlp.Controls.Add(MakeStatRowLbl("تعداد خرید"),    0, 1);
            tlp.Controls.Add(_lblStatKQty,                     1, 1);
            tlp.Controls.Add(_lblStatKQtyPY,                   2, 1);
            // ردیف ۲: تعداد فروش
            tlp.Controls.Add(MakeStatRowLbl("تعداد فروش"),    0, 2);
            tlp.Controls.Add(_lblStatFQty,                     1, 2);
            tlp.Controls.Add(_lblStatFQtyPY,                   2, 2);
            // ردیف ۳: میانگین فی خرید
            tlp.Controls.Add(MakeStatRowLbl("میانگین فی خ"),  0, 3);
            tlp.Controls.Add(_lblStatKFi,                      1, 3);
            tlp.Controls.Add(_lblStatKFiPY,                    2, 3);
            // ردیف ۴: میانگین فی فروش
            tlp.Controls.Add(MakeStatRowLbl("میانگین فی ف"),  0, 4);
            tlp.Controls.Add(_lblStatFFi,                      1, 4);
            tlp.Controls.Add(_lblStatFFiPY,                    2, 4);

            _pnlProductStats.Controls.Add(tlp);            // Fill — اول
            _pnlProductStats.Controls.Add(_lblStatsTitle); // Top — بالاترین

            // ── قرار دادن در Panel2 زیر lblPriceCount ───────────────
            // ترتیب فعلی: [0:dgvPriceSearch(Fill)] [1:lblPriceCount(Top)] [2:lblPriceHdr(Top)]
            // بعد از Add: index=3 (بالاترین = بالای header) → با SetChildIndex به 1 بریم
            // نتیجه نهایی: lblPriceHdr(2) → lblPriceCount(1+1=2→3-1=2?) ...
            // ترتیب: [0:dgvPriceSearch] [1:pnlProductStats] [2:lblPriceCount] [3:lblPriceHdr]
            // نمایش (Top از بالاترین Index): lblPriceHdr → lblPriceCount → pnlProductStats → dgvPriceSearch
            splitSearch.Panel2.Controls.Add(_pnlProductStats);
            splitSearch.Panel2.Controls.SetChildIndex(_pnlProductStats, 1);
        }

        private static Label MakeStatHdr(string text) => new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Tahoma", 9f, FontStyle.Bold),
            BackColor = Color.FromArgb(210, 225, 255),
            ForeColor = Color.FromArgb(30, 50, 120),
            TextAlign = ContentAlignment.MiddleCenter
        };

        private static Label MakeStatRowLbl(string text) => new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Tahoma", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(230, 235, 252),
            ForeColor = Color.FromArgb(40, 60, 100),
            TextAlign = ContentAlignment.MiddleRight,
            Padding   = new Padding(0, 0, 4, 0)
        };

        private static Label MakeStatVal(string text) => new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Tahoma", 9.5f),
            ForeColor = Color.FromArgb(20, 40, 80),
            TextAlign = ContentAlignment.MiddleCenter
        };

        private void UpdateProductStats(
            string namKala,
            (decimal TotalQty, decimal AvgFi) kharid,
            (decimal TotalQty, decimal AvgFi) forosh,
            (decimal TotalQty, decimal AvgFi) kharidPY,
            (decimal TotalQty, decimal AvgFi) foroshPY)
        {
            if (_pnlProductStats == null) return;

            if (_lblStatsTitle != null)
                _lblStatsTitle.Text = $"📊  {namKala}";

            static string Fmt0(decimal v) => v == 0 ? "—" : v.ToString("N0");

            if (_lblStatKQty   != null) _lblStatKQty.Text   = Fmt0(kharid.TotalQty);
            if (_lblStatFQty   != null) _lblStatFQty.Text   = Fmt0(forosh.TotalQty);
            if (_lblStatKFi    != null) _lblStatKFi.Text    = Fmt0(kharid.AvgFi);
            if (_lblStatFFi    != null) _lblStatFFi.Text    = Fmt0(forosh.AvgFi);
            if (_lblStatKQtyPY != null) _lblStatKQtyPY.Text = Fmt0(kharidPY.TotalQty);
            if (_lblStatFQtyPY != null) _lblStatFQtyPY.Text = Fmt0(foroshPY.TotalQty);
            if (_lblStatKFiPY  != null) _lblStatKFiPY.Text  = Fmt0(kharidPY.AvgFi);
            if (_lblStatFFiPY  != null) _lblStatFFiPY.Text  = Fmt0(foroshPY.AvgFi);

            _pnlProductStats.Visible = true;
        }

        // ══════════════════════════════════════════════════════
        //  پنل‌های تاریخچه کالا
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// ساخت ۴ DataGridView تاریخچه در pnlHistoryArea (۲ستون × ۲ردیف).
        /// فروش | خرید (ردیف بالا)
        /// فروش سال قبل | خرید سال قبل (ردیف پایین)
        /// </summary>
        private void BuildHistoryPanels()
        {
            pnlHistoryArea.Controls.Clear();

            var tlp = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 2,
                RowCount    = 2,
                Padding     = new Padding(4, 0, 4, 4),
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            // چیدمان: خرید (ردیف بالا) | فروش (ردیف پایین) — هر ستون یک سال
            tlp.Controls.Add(MakeHistoryPanel("📥  خرید امسال",    false, Color.FromArgb(200, 220, 245), out var lk,   out _dgvKharid),   0, 0);
            tlp.Controls.Add(MakeHistoryPanel("📥  خرید سال قبل",  false, Color.FromArgb(220, 230, 245), out var lkpy, out _dgvKharidPY), 1, 0);
            tlp.Controls.Add(MakeHistoryPanel("📤  فروش امسال",    true,  Color.FromArgb(200, 240, 215), out var lf,   out _dgvForosh),   0, 1);
            tlp.Controls.Add(MakeHistoryPanel("📤  فروش سال قبل",  true,  Color.FromArgb(220, 240, 220), out var lfpy, out _dgvForoshPY), 1, 1);
            _lblCountKharid   = lk;
            _lblCountKharidPY = lkpy;
            _lblCountForosh   = lf;
            _lblCountForoshPY = lfpy;

            pnlHistoryArea.Controls.Add(tlp);
        }

        private Panel MakeHistoryPanel(string title, bool isSale, Color hdrColor,
                                        out Label countLabel, out DataGridView dgvOut)
        {
            var t = _theme;

            var outer = new Panel
            {
                Dock        = DockStyle.Fill,
                Margin      = new Padding(4, 4, 4, 4),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor   = t.CardBack,
            };

            // نوار رنگی با عنوان + تعداد ردیف
            var stripe = new Panel { Dock = DockStyle.Top, Height = 22, BackColor = hdrColor };
            var lblTitle = new Label
            {
                Text      = title,
                Dock      = DockStyle.Right,
                Width     = 150,
                Font      = new Font("Tahoma", 8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(26, 42, 74),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent,
            };
            countLabel = new Label
            {
                Text      = "",
                Dock      = DockStyle.Fill,
                Font      = new Font("Tahoma", 7.5f),
                ForeColor = Color.FromArgb(40, 70, 110),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                Padding   = new Padding(4, 0, 0, 0),
            };
            stripe.Controls.Add(lblTitle);
            stripe.Controls.Add(countLabel);

            // TextBox فیلتر
            var txt = new TextBox
            {
                Dock            = DockStyle.Top,
                Height          = 26,
                Font            = new Font("Tahoma", 8.5f),
                BackColor       = t.InputBack,
                ForeColor       = t.TextPrimary,
                BorderStyle     = BorderStyle.FixedSingle,
                PlaceholderText = "فیلتر  (نام طرف حساب / تاریخ / شماره فاکتور)",
                RightToLeft     = RightToLeft.Yes,
            };

            // DataGridView — مستقیم به DataTable وصل می‌شود
            var dgv = new DataGridView
            {
                Dock                          = DockStyle.Fill,
                AllowUserToAddRows            = false,
                AllowUserToDeleteRows         = false,
                ReadOnly                      = true,
                RowHeadersVisible             = false,
                AutoGenerateColumns           = false,
                Font                          = new Font("Tahoma", 8.5f),
                ColumnHeadersHeight           = 26,
                ColumnHeadersHeightSizeMode   = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                RightToLeft                   = RightToLeft.Yes,
                BackgroundColor               = t.CardBack,
                BorderStyle                   = BorderStyle.None,
                GridColor                     = t.BorderColor,
                MultiSelect                   = false,
                SelectionMode                 = DataGridViewSelectionMode.FullRowSelect,
                ScrollBars                    = ScrollBars.Vertical,
                ShowCellToolTips              = false,
                AutoSizeRowsMode              = DataGridViewAutoSizeRowsMode.None,
            };
            dgv.RowTemplate.Height = 26;
            dgv.ColumnHeadersDefaultCellStyle.BackColor   = hdrColor;
            dgv.ColumnHeadersDefaultCellStyle.Font        = new Font("Tahoma", 8.5f, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Alignment   = DataGridViewContentAlignment.MiddleRight;
            // رنگ‌های سلول — صریح تا از تم ارث نبرد
            dgv.DefaultCellStyle.BackColor          = Color.White;
            dgv.DefaultCellStyle.ForeColor          = Color.FromArgb(20, 40, 80);
            dgv.DefaultCellStyle.Alignment          = DataGridViewContentAlignment.MiddleRight;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(180, 210, 250);
            dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(
                isSale ? 245 : 240, isSale ? 252 : 246, isSale ? 245 : 255);
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = Color.FromArgb(20, 40, 80);

            // ستون‌ها
            (string Prop, string Hdr, int Fill)[] cols = isSale
                ? new[] {
                    ("ShomareFactur", "ش.فاکتور",   18),
                    ("TarikhFactor",  "تاریخ",       20),
                    ("NamTarafHesab", "نام خریدار",  35),
                    ("Fi",            "فی فروش",     17),
                    ("Meghdad",       "تعداد",        10),
                  }
                : new[] {
                    ("ShomareFactur", "ش.فاکتور",    18),
                    ("TarikhFactor",  "تاریخ",        20),
                    ("NamTarafHesab", "نام فروشنده",  35),
                    ("Fi",            "فی خرید",      17),
                    ("Meghdad",       "تعداد",         10),
                  };

            foreach (var (prop, hdr, fill) in cols)
                dgv.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = prop,
                    HeaderText       = hdr,
                    Name             = prop,
                    FillWeight       = fill,
                    SortMode         = DataGridViewColumnSortMode.Programmatic,
                    MinimumWidth     = 30,
                });
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // فیلتر real-time — بازسازی ردیف‌ها از DataTable ذخیره‌شده در Tag
            txt.TextChanged += (s, _) => FillDgv(dgv, txt.Text.Trim());

            // سورت با کلیک روی هدر
            string lastSortCol = "";
            bool   sortAsc     = true;
            dgv.ColumnHeaderMouseClick += (s, e) =>
            {
                if (dgv.Tag is not System.Data.DataTable dt) return;
                var colName = dgv.Columns[e.ColumnIndex].DataPropertyName;
                if (string.IsNullOrEmpty(colName)) return;
                if (colName == lastSortCol) sortAsc = !sortAsc;
                else { lastSortCol = colName; sortAsc = true; }
                try { dt.DefaultView.Sort = $"{colName} {(sortAsc ? "ASC" : "DESC")}"; }
                catch { }
                FillDgv(dgv, txt.Text.Trim());
                // نمایش فلش سورت
                foreach (DataGridViewColumn c in dgv.Columns)
                    c.HeaderCell.SortGlyphDirection = SortOrder.None;
                dgv.Columns[e.ColumnIndex].HeaderCell.SortGlyphDirection =
                    sortAsc ? SortOrder.Ascending : SortOrder.Descending;
            };

            // دابل‌کلیک روی طرف حساب → باز کردن معین آن شخص
            dgv.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (!dgv.Columns.Contains("NamTarafHesab")) return;
                var nm = dgv.Rows[e.RowIndex].Cells["NamTarafHesab"].Value?.ToString();
                if (!string.IsNullOrWhiteSpace(nm))
                    OpenMoayanForPerson(nm.Trim());
            };

            // ترتیب: Fill اول، سپس Top‌ها (آخری بالاترین)
            outer.Controls.Add(dgv);    // Fill
            outer.Controls.Add(txt);    // Top
            outer.Controls.Add(stripe); // Top — بالاترین
            dgvOut = dgv;
            return outer;
        }

        // ── بارگذاری تاریخچه با کلیک روی ردیف ─────────────────
        private void DgvSearch_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvSearch.CurrentRow?.DataBoundItem is System.Data.DataRowView drv)
            {
                string kodKala = drv["KodKala"]?.ToString() ?? "";
                string namKala = drv["NamKala"]?.ToString() ?? "";
                _ = LoadItemHistoryAsync(kodKala, namKala);
            }
        }

        // ناوبری از صفحه جستجو → گردش کالا با نام کالای انتخابی
        private void NavigateToGardesh(string namKala)
        {
            // بساز صفحه اگر هنوز ساخته نشده
            if (!_gardeshPageBuilt) BuildGardeshPage();

            // برو به صفحه گردش کالا
            ShowPage(pnlGardesh);
            SetActiveNav(btnNavGardesh);

            // فقط کالا تیک بزن، بقیه رو بردار
            if (_chkGSrchKala   != null) _chkGSrchKala.Checked   = true;
            if (_chkGSrchTaraf  != null) _chkGSrchTaraf.Checked  = false;
            if (_chkGSrchFactur != null) _chkGSrchFactur.Checked = false;
            if (_chkGSrchJam    != null) _chkGSrchJam.Checked    = false;
            if (_chkGSrchFi     != null) _chkGSrchFi.Checked     = false;

            // ست کردن متن جستجو → TextChanged اتوماتیک RunGardeshAsync رو صدا میزنه
            if (_txtGardeshSearch != null)
                _txtGardeshSearch.Text = namKala;
        }

        private async Task LoadItemHistoryAsync(string kodKala, string namKala)
        {
            _historyCts?.Cancel();
            _historyCts?.Dispose();
            _historyCts = new CancellationTokenSource();
            var ct = _historyCts.Token;

            // ناحیه تاریخچه — ارتفاع ثابت ۴۵۰px
            pnlHistoryArea.Height  = 450;
            pnlHistoryArea.Visible = true;
            // اجبار به layout مجدد تا Height اعمال شود
            pnlSearch.PerformLayout();

            try
            {
                var t1 = DatabaseHelper.GetItemHistoryAsync(kodKala, namKala, "Forosh",   ct);
                var t2 = DatabaseHelper.GetItemHistoryAsync(kodKala, namKala, "Kharid",   ct);
                var t3 = DatabaseHelper.GetItemHistoryAsync(kodKala, namKala, "ForoshPY", ct);
                var t4 = DatabaseHelper.GetItemHistoryAsync(kodKala, namKala, "KharidPY", ct);

                // آمار موازی با تاریخچه
                var ts1 = DatabaseHelper.GetTableStatsAsync("Kharid",   kodKala, namKala, ct);
                var ts2 = DatabaseHelper.GetTableStatsAsync("Forosh",   kodKala, namKala, ct);
                var ts3 = DatabaseHelper.GetTableStatsAsync("KharidPY", kodKala, namKala, ct);
                var ts4 = DatabaseHelper.GetTableStatsAsync("ForoshPY", kodKala, namKala, ct);

                await Task.WhenAll(t1, t2, t3, t4, ts1, ts2, ts3, ts4);
                if (ct.IsCancellationRequested) return;

                // پر کردن manual ردیف‌ها (بدون DataSource — بدون binding bug)
                BindHistory(_dgvForosh,   t1.Result, _lblCountForosh);
                BindHistory(_dgvKharid,   t2.Result, _lblCountKharid);
                BindHistory(_dgvForoshPY, t3.Result, _lblCountForoshPY);
                BindHistory(_dgvKharidPY, t4.Result, _lblCountKharidPY);

                // آپدیت پنل آمار
                UpdateProductStats(namKala, ts1.Result, ts2.Result, ts3.Result, ts4.Result);
            }
            catch (OperationCanceledException) { }
            catch { }
        }

        // ── هلپرهای تاریخچه (بدون DataSource) ─────────────────────
        /// <summary>DataTable را در Tag ذخیره می‌کند و DGV را پر می‌کند.</summary>
        private static void BindHistory(DataGridView? dgv, System.Data.DataTable dt, Label? lbl)
        {
            if (dgv == null) return;
            dgv.Tag = dt;
            FillDgv(dgv, "");
            if (dgv.Rows.Count > 0 && dgv.FirstDisplayedScrollingRowIndex != 0)
                dgv.FirstDisplayedScrollingRowIndex = 0;
            if (lbl != null)
                lbl.Text = dt.Rows.Count > 0 ? $"{dt.Rows.Count} ردیف" : "";
        }

        /// <summary>فرمت عدد: هزارگان جدا + اعشار فقط وقتی لازم است (حداکثر ۲ رقم).</summary>
        private static string Fmt(object? v)
        {
            if (v == null || v == DBNull.Value) return "";
            decimal d;
            try { d = Convert.ToDecimal(v); }
            catch { return v?.ToString() ?? ""; }
            return d % 1 == 0
                ? ((long)d).ToString("N0")   // بدون اعشار
                : d.ToString("N2");           // حداکثر ۲ رقم اعشار
        }

        /// <summary>ردیف‌های DGV را از Tag (DataTable) با اعمال فیلتر بازسازی می‌کند.</summary>
        private static void FillDgv(DataGridView dgv, string filter)
        {
            if (dgv.Tag is not System.Data.DataTable dt) return;
            string q = filter.Trim();
            bool hasFilter = !string.IsNullOrEmpty(q);
            string ql = q.ToLower();

            dgv.Rows.Clear();

            // استفاده از dt.Rows مستقیم (ساده‌ترین روش)
            foreach (System.Data.DataRow row in dt.Rows)
            {
                if (hasFilter)
                {
                    var f = row["ShomareFactur"]?.ToString() ?? "";
                    var n = row["NamTarafHesab"]?.ToString() ?? "";
                    var d = row["TarikhFactor"]?.ToString() ?? "";
                    if (!f.Contains(ql, StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains(ql, StringComparison.OrdinalIgnoreCase) &&
                        !d.Contains(ql, StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                dgv.Rows.Add(
                    row["ShomareFactur"],
                    row["TarikhFactor"],
                    row["NamTarafHesab"],
                    Fmt(row["Fi"]),
                    Fmt(row["Meghdad"])
                );
            }

            // اجبار به height صحیح بعد از add
            for (int i = 0; i < dgv.Rows.Count; i++)
                dgv.Rows[i].Height = 26;

            dgv.Refresh();
        }

        /// <summary>
        /// هندلر صریح سورت برای گریدهای جستجو.
        /// کلیک روی هدر → DataSource نرمال‌شده براساس آن ستون مرتب می‌شود.
        /// کلیک مجدد → ترتیب معکوس.
        /// </summary>
        private static void AttachSortHandler(DataGridView grid, BindingSource source,
            System.Collections.Generic.Dictionary<string,string>? colMap = null)
        {
            string lastCol = "";
            bool   asc     = true;

            grid.ColumnHeaderMouseClick += (s, e) =>
            {
                if (source.DataSource == null) return;
                var colName = grid.Columns[e.ColumnIndex].DataPropertyName;
                if (string.IsNullOrEmpty(colName)) return;

                if (colName == lastCol) asc = !asc;
                else { lastCol = colName; asc = true; }

                // اگر نگاشت ستون وجود داشت (مثل Mojodi → _MojodiNum) از آن استفاده کن
                var sortName = (colMap != null && colMap.TryGetValue(colName, out var mapped))
                    ? mapped : colName;

                try { source.Sort = $"{sortName} {(asc ? "ASC" : "DESC")}"; }
                catch { return; }

                // نمایش فلش سورت روی هدر فعال
                foreach (DataGridViewColumn c in grid.Columns)
                    c.HeaderCell.SortGlyphDirection = SortOrder.None;
                grid.Columns[e.ColumnIndex].HeaderCell.SortGlyphDirection =
                    asc ? SortOrder.Ascending : SortOrder.Descending;
            };
        }

        // ── ساید بار جمع/باز ──────────────────────────────────
        private void btnToggleSidebar_Click(object? sender, EventArgs e) => ToggleSidebar();

        private void ToggleSidebar()
        {
            _sidebarExpanded = !_sidebarExpanded;

            if (_sidebarExpanded)
            {
                pnlSidebar.Width    = 150;
                lblAppTitle.Visible = true;
                lblSepLine.Visible  = true;
                btnNavHome.Text       = "🏠   صفحه اصلی";
                btnNavSearch.Text     = "🔍   جستجوی کالا";
                btnNavUpdate.Text     = "🔄   به‌روزرسانی";
                btnNavPhonePrice.Text = "📞   قیمت تلفنی";
                btnNavSettings.Text   = "⚙    تنظیمات";
                foreach (var btn in new[] { btnNavHome, btnNavSearch, btnNavUpdate, btnNavPhonePrice, btnNavSettings })
                {
                    btn.TextAlign = ContentAlignment.MiddleRight;
                    btn.Padding   = new Padding(0, 0, 14, 0);
                }
                btnToggleSidebar.Text = "▶";
            }
            else
            {
                pnlSidebar.Width    = 50;
                lblAppTitle.Visible = false;
                lblSepLine.Visible  = false;
                btnNavHome.Text       = "🏠";
                btnNavSearch.Text     = "🔍";
                btnNavUpdate.Text     = "🔄";
                btnNavPhonePrice.Text = "📞";
                btnNavSettings.Text   = "⚙";
                foreach (var btn in new[] { btnNavHome, btnNavSearch, btnNavUpdate, btnNavPhonePrice, btnNavSettings })
                {
                    btn.TextAlign = ContentAlignment.MiddleCenter;
                    btn.Padding   = new Padding(0);
                    btn.Font      = new Font("Segoe UI Emoji", 14f);
                }
                btnToggleSidebar.Text = "◀";
            }
        }

        /// <summary>منوی راست‌کلیک با subitem های toggle ستون</summary>
        private void BuildSearchContextMenu(TableSetting anbarTable)
        {
            var cms = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };

            var mnuCols = new ToolStripMenuItem("⚙  حذف/اضافه ستون") { Font = Font };
            cms.Items.Add(mnuCols);

            foreach (var col in anbarTable.Columns)
            {
                bool isVisible = col.DbColumn is "NamKala" or "Mojodi";
                var item = new ToolStripMenuItem(col.ExcelHeader)
                {
                    Checked      = isVisible,
                    CheckOnClick = true,
                    Font         = Font
                };
                string dbCol = col.DbColumn;   // capture برای lambda
                item.CheckedChanged += (s, _) =>
                {
                    if (dgvSearch.Columns.Contains(dbCol))
                        dgvSearch.Columns[dbCol].Visible = ((ToolStripMenuItem)s!).Checked;
                };
                mnuCols.DropDownItems.Add(item);
            }

            dgvSearch.ContextMenuStrip = cms;
        }

        // ── فرمت‌بندی قیمت با جداکننده هزارتایی ──────────────
        private void DgvPriceSearch_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null) return;
            if (dgvPriceSearch.Columns[e.ColumnIndex].Name != "Price") return;

            string raw = e.Value.ToString()?.Trim() ?? "";
            if (string.IsNullOrEmpty(raw)) return;

            // استخراج بخش عددی (ارقام + نقطه اعشار)
            var sb = new System.Text.StringBuilder();
            bool dotSeen = false;
            foreach (char c in raw)
            {
                if (char.IsDigit(c))       sb.Append(c);
                else if (c == '.' && !dotSeen) { sb.Append(c); dotSeen = true; }
            }

            if (sb.Length > 0 &&
                decimal.TryParse(sb.ToString(),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out decimal val))
            {
                e.Value             = val.ToString("N0");   // جداکننده هزارتایی
                e.FormattingApplied = true;
            }
        }

        // ── TextBox جستجو ──────────────────────────────────────
        private void txtSearch_TextChanged(object? sender, EventArgs e)
        {
            _searchTimer.Stop();
            _searchTimer.Start();
        }

        private void SearchTimer_Tick(object? sender, EventArgs e)
        {
            _searchTimer.Stop();
            _ = RunSearchAsync();
        }

        // ── اجرای جستجو (هر دو جدول به صورت موازی) ─────────
        private async Task RunSearchAsync()
        {
            var anbarTable = _settings.Tables.FirstOrDefault(t => t.TableName == "anbar");

            // لغو جستجوی قبلی
            _searchCts?.Cancel();
            _searchCts?.Dispose();
            _searchCts = new CancellationTokenSource();
            var ct = _searchCts.Token;

            lblSearchCount.Text      = "در حال جستجو...";
            lblSearchCount.ForeColor = System.Drawing.Color.DarkBlue;
            lblPriceCount.Text       = "در حال جستجو...";
            lblPriceCount.ForeColor  = System.Drawing.Color.DarkBlue;

            try
            {
                string term = txtSearch.Text;

                // اگر چیزی نوشته نشده نتیجه نشان نده
                if (string.IsNullOrWhiteSpace(term))
                {
                    _searchSource.DataSource      = null;
                    _priceSearchSource.DataSource = null;
                    lblSearchCount.Text      = "برای جستجو تایپ کنید...";
                    lblSearchCount.ForeColor = System.Drawing.Color.Gray;
                    lblPriceCount.Text       = "";
                    RefreshRecentPhonePricePanel(); // بازگشت به ۵ رکورد اخیر
                    return;
                }

                // هر دو کوئری به صورت موازی اجرا می‌شوند
                var anbarTask = anbarTable != null
                    ? DatabaseHelper.SearchAnbarAsync(term, anbarTable, ct)
                    : Task.FromResult(new System.Data.DataTable());
                var priceTask = DatabaseHelper.SearchListPriceAsync(term, ct);

                await Task.WhenAll(anbarTask, priceTask);
                if (ct.IsCancellationRequested) return;

                // ── نتایج انبار ───────────────────────────────────
                if (anbarTable != null)
                {
                    var dt = anbarTask.Result;
                    // ستون عددی کمکی برای سورت صحیح موجودی
                    if (!dt.Columns.Contains("_MojodiNum"))
                    {
                        dt.Columns.Add(new System.Data.DataColumn("_MojodiNum", typeof(double)));
                        foreach (System.Data.DataRow row in dt.Rows)
                            row["_MojodiNum"] = double.TryParse(row["Mojodi"]?.ToString()?.Trim(),
                                System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out double v)
                                ? v : 0d;
                    }
                    _searchSource.DataSource = dt;

                    // بروزرسانی هدرها اگه تنظیمات تغییر کرده
                    foreach (var col in anbarTable.Columns)
                        if (dgvSearch.Columns.Contains(col.DbColumn))
                            dgvSearch.Columns[col.DbColumn].HeaderText = col.ExcelHeader;

                    int count = dt.Rows.Count;
                    if (string.IsNullOrWhiteSpace(term))
                    {
                        lblSearchCount.Text      = count >= 3000
                            ? $"{count:N0} کالا (حداکثر ۳۰۰۰ نمایش داده می‌شود)"
                            : $"{count:N0} کالا در انبار";
                        lblSearchCount.ForeColor = System.Drawing.Color.Gray;
                    }
                    else
                    {
                        lblSearchCount.Text      = count > 0 ? $"{count:N0} کالا یافت شد" : "هیچ کالایی یافت نشد";
                        lblSearchCount.ForeColor = count > 0 ? System.Drawing.Color.DarkGreen : System.Drawing.Color.OrangeRed;
                    }
                }

                // ── قیمت‌های تلفنی فیلترشده ─────────────────────────
                RefreshRecentPhonePricePanel(term);

                // ── نتایج لیست قیمت ──────────────────────────────
                var priceDt = priceTask.Result;
                _priceSearchSource.DataSource = priceDt;
                int pcount = priceDt.Rows.Count;
                if (string.IsNullOrWhiteSpace(term))
                {
                    lblPriceCount.Text      = pcount >= 2000
                        ? $"{pcount:N0} قیمت (حداکثر ۲۰۰۰ نمایش داده می‌شود)"
                        : $"{pcount:N0} قیمت در لیست";
                    lblPriceCount.ForeColor = System.Drawing.Color.Gray;
                }
                else
                {
                    lblPriceCount.Text      = pcount > 0 ? $"{pcount:N0} قیمت یافت شد" : "هیچ قیمتی یافت نشد";
                    lblPriceCount.ForeColor = pcount > 0 ? System.Drawing.Color.DarkGreen : System.Drawing.Color.OrangeRed;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested)
                {
                    lblSearchCount.Text      = "خطا: " + ex.Message;
                    lblSearchCount.ForeColor = System.Drawing.Color.Red;
                }
            }
        }

        // ══════════════════════════════════════════════════════
        //  لیست قیمت
        // ══════════════════════════════════════════════════════

        private void lvwPriceSources_AfterLabelEdit(object? sender, LabelEditEventArgs e)
        {
            // ذخیره نام جدید در تنظیمات (ExcelFile/کلید DB دست نمی‌خورد)
            string? newName = e.Label?.Trim();
            if (string.IsNullOrEmpty(newName)) { e.CancelEdit = true; return; }

            var src = (PriceSource)lvwPriceSources.Items[e.Item].Tag!;
            src.DisplayName = newName;
            _settings.Save();
        }

        private void btnPriceHistory_Click(object? sender, EventArgs e)
        {
            using var frm = new PriceHistoryForm();
            frm.ShowDialog(this);
        }

        private void BuildPriceSourceRows()
        {
            lvwPriceSources.Items.Clear();
            foreach (var src in _settings.PriceSources)
            {
                var item = new ListViewItem(src.DisplayName)
                {
                    Tag     = src,
                    Checked = false   // پیش‌فرض: غیرفعال تا تیک زده شود
                };
                item.SubItems.Add("—");
                lvwPriceSources.Items.Add(item);
            }
        }

        private async void btnUpdatePrices_Click(object? sender, EventArgs e)
        {
            // بررسی تیک
            bool anyChecked = false;
            foreach (ListViewItem item in lvwPriceSources.Items)
                if (item.Checked) { anyChecked = true; break; }

            if (!anyChecked)
            {
                MessageBox.Show("لطفاً حداقل یک منبع لیست قیمت را تیک بزنید.",
                    "توجه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // UI — قفل
            btnUpdatePrices.Enabled = false;
            btnStartImport.Enabled  = false;
            btnCancel.Visible       = true;
            btnCancel.Enabled       = true;
            btnSelectFolder.Enabled = false;

            // ریست وضعیت فقط منابع تیک‌خورده
            foreach (ListViewItem item in lvwPriceSources.Items)
                if (item.Checked)
                {
                    item.SubItems[1].Text = "—";
                    item.ForeColor        = SystemColors.WindowText;
                    item.ToolTipText      = "";
                }

            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                await RunPriceSourcesAsync(ct);

                if (lblGlobalStatus.ForeColor != Color.OrangeRed)
                {
                    lblGlobalStatus.Text      = "✓  لیست قیمت بروزرسانی شد.";
                    lblGlobalStatus.ForeColor = Color.DarkGreen;
                }
            }
            catch (OperationCanceledException)
            {
                lblGlobalStatus.Text      = "⚠  عملیات لغو شد.";
                lblGlobalStatus.ForeColor = Color.OrangeRed;
            }
            catch (Exception ex)
            {
                lblGlobalStatus.Text      = "✗  خطا: " + ex.Message;
                lblGlobalStatus.ForeColor = Color.Red;
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                btnUpdatePrices.Enabled = true;
                btnStartImport.Enabled  = !string.IsNullOrEmpty(txtFolder.Text) &&
                                           Directory.Exists(txtFolder.Text);
                btnCancel.Visible       = false;
                btnSelectFolder.Enabled = true;
            }
        }

        private async Task RunPriceSourcesAsync(CancellationToken ct)
        {
            // پوشه لیست قیمت — اگر تنظیم نشده، از پوشه اصلی استفاده می‌شود
            string priceFolder = !string.IsNullOrEmpty(txtPriceFolder.Text) &&
                                 Directory.Exists(txtPriceFolder.Text)
                ? txtPriceFolder.Text
                : txtFolder.Text.Trim();

            if (string.IsNullOrEmpty(priceFolder) || !Directory.Exists(priceFolder))
            {
                lblGlobalStatus.Text      = "⚠  پوشه لیست قیمت انتخاب نشده است.";
                lblGlobalStatus.ForeColor = Color.OrangeRed;
                return;
            }

            lblGlobalStatus.Text      = "در حال بروزرسانی لیست قیمت...";
            lblGlobalStatus.ForeColor = Color.DarkBlue;

            foreach (ListViewItem item in lvwPriceSources.Items)
            {
                if (!item.Checked) continue;
                var src = (PriceSource)item.Tag!;

                item.SubItems[1].Text = "⏳ در حال پردازش...";
                item.ForeColor        = Color.DarkBlue;
                lvwPriceSources.EnsureVisible(item.Index);
                lvwPriceSources.Refresh();

                string excelPath = Path.Combine(priceFolder, src.ExcelFile);
                if (!File.Exists(excelPath))
                {
                    item.SubItems[1].Text = "⚠ فایل پیدا نشد";
                    item.ForeColor        = Color.OrangeRed;
                    continue;
                }

                ct.ThrowIfCancellationRequested();
                try
                {
                    int count = await ListPriceImporter.UpdateSourceAsync(
                        src, excelPath, ct);
                    item.SubItems[1].Text = $"✓ {count:N0} ردیف";
                    item.ForeColor        = Color.DarkGreen;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    item.SubItems[1].Text = "✗ خطا";
                    item.ForeColor        = Color.Red;
                    item.ToolTipText      = ex.Message;
                }
            }
        }

        // ══════════════════════════════════════════════════════
        //  تم و ظاهر
        // ══════════════════════════════════════════════════════

        /// <summary>اعمال تم روی تمام کنترل‌های اصلی</summary>
        private void ApplyTheme(AppTheme t, bool applyDwm = true)
        {
            _theme = t;

            // ── فرم ───────────────────────────────────────────────
            this.BackColor = t.FormBack;
            this.ForeColor = t.TextPrimary;

            // ── سایدبار ───────────────────────────────────────────
            pnlSidebar.BackColor  = t.SidebarBack;
            lblAppTitle.BackColor = t.SidebarBack;
            lblAppTitle.ForeColor = t.SidebarText;
            lblSepLine.BackColor  = ThemeManager.BlendColor(t.SidebarBack, Color.White, 0.18f);
            foreach (Control c in pnlSidebar.Controls)
                if (c is Button b) { b.BackColor = t.SidebarBack; b.ForeColor = t.SidebarText; }
            if (_activeNavBtn != null) SetActiveNav(_activeNavBtn);

            // ── صفحات محتوا ──────────────────────────────────────
            pnlHome.BackColor       = t.FormBack;
            pnlSearch.BackColor     = t.FormBack;
            pnlUpdate.BackColor     = t.FormBack;
            pnlSettings.BackColor   = t.FormBack;
            pnlPhonePrice.BackColor = t.FormBack;

            // ── صفحه جستجو ───────────────────────────────────────
            splitSearch.BackColor        = t.BorderColor;
            splitSearch.Panel1.BackColor = t.FormBack;
            splitSearch.Panel2.BackColor = t.FormBack;

            lblAnbarHdr.BackColor = t.GridHeader;
            lblAnbarHdr.ForeColor = t.TextPrimary;
            lblPriceHdr.BackColor = t.GridHeader;
            lblPriceHdr.ForeColor = t.TextPrimary;
            lblSearchCount.ForeColor = t.TextSecondary;
            lblPriceCount.ForeColor  = t.TextSecondary;

            txtSearch.BackColor = t.InputBack;
            txtSearch.ForeColor = t.TextPrimary;

            // ── فیلدهای متنی ─────────────────────────────────────
            txtFolder.BackColor      = t.InputBack;
            txtFolder.ForeColor      = t.TextPrimary;
            txtPriceFolder.BackColor = t.InputBack;
            txtPriceFolder.ForeColor = t.TextPrimary;
            txtExcelFile.BackColor   = t.InputBack;
            txtExcelFile.ForeColor   = t.TextPrimary;

            // ── DataGridView‌ها ───────────────────────────────────
            ApplyThemeDgv(dgvSearch,      t);
            ApplyThemeDgv(dgvPriceSearch, t);
            ApplyThemeDgv(dgvColumns,     t);

            // ── ListView‌ها ───────────────────────────────────────
            lvwStatus.BackColor       = t.CardBack;
            lvwStatus.ForeColor       = t.TextPrimary;
            lvwPriceSources.BackColor = t.CardBack;
            lvwPriceSources.ForeColor = t.TextPrimary;

            lblGlobalStatus.ForeColor = t.TextPrimary;

            // ── DWM (dark title-bar + rounded corners) ──
            if (applyDwm && this.IsHandleCreated)
                ThemeManager.ApplyDwm(this.Handle, t.IsDark, false);

            // ── صفحه تنظیمات (بازسازی اگر باز است) ──────────────
            if (pnlSettings.Visible && _settingsBuilt)
                BuildSettingsPage();

            // ── دارک‌سازیِ بازگشتیِ کلِ درختِ کنترل‌ها (پالت CLICK) ──
            StyleTree(this);
        }

        private static void ApplyThemeDgv(System.Windows.Forms.DataGridView dgv, AppTheme t)
        {
            dgv.EnableHeadersVisualStyles = false;
            dgv.BackgroundColor = t.CardBack;
            dgv.GridColor       = t.BorderColor;
            dgv.DefaultCellStyle.BackColor          = t.CardBack;
            dgv.DefaultCellStyle.ForeColor          = t.TextPrimary;
            dgv.DefaultCellStyle.SelectionBackColor = t.AccentColor;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = t.GridHeader;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = t.TextPrimary;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = t.GridHeader;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = t.GridAltRow;
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = t.TextPrimary;
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = t.AccentColor;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;
            dgv.RowHeadersDefaultCellStyle.BackColor = t.GridHeader;
            dgv.RowHeadersDefaultCellStyle.ForeColor = t.TextSecondary;
        }

        // ══════════════════════════════════════════════════════
        //  دارک‌سازیِ بازگشتیِ کل درختِ کنترل‌ها (پالت CLICK)
        //  پس‌زمینه‌های روشن → سطوحِ تیره، متنِ تیره → روشن،
        //  ورودی‌ها/گریدها/لیست‌ها هماهنگ، و دکمه‌های آبی → بنفشِ برند.
        // ══════════════════════════════════════════════════════
        private void StyleTree(Control? root)
        {
            if (root == null) return;
            foreach (Control c in root.Controls)
            {
                StyleOne(c, _theme);
                if (c.HasChildren) StyleTree(c);
            }
        }

        private static bool IsLight(Color c) => c.A > 8 && c.GetBrightness() > 0.60f;
        private static bool IsDarkText(Color c) => c.A > 8 && c.GetBrightness() < 0.45f;
        private static bool IsBluish(Color c) => c.B > c.R + 35 && c.B > c.G + 15;

        private void StyleOne(Control c, AppTheme t)
        {
            switch (c)
            {
                case System.Windows.Forms.DataGridView dgv:
                    ApplyThemeDgv(dgv, t);
                    break;

                case TextBox tb:
                    tb.BackColor = t.InputBack;
                    tb.ForeColor = t.TextPrimary;
                    break;

                case ComboBox cb:
                    cb.BackColor = t.InputBack;
                    cb.ForeColor = t.TextPrimary;
                    cb.FlatStyle = FlatStyle.Flat;
                    break;

                case ListView lv:
                    lv.BackColor = t.CardBack;
                    lv.ForeColor = t.TextPrimary;
                    break;

                case CheckBox ck:
                    if (IsDarkText(ck.ForeColor)) ck.ForeColor = t.TextPrimary;
                    break;

                case Button b:
                    // دکمه‌های آبی/سرمه‌ای → بنفشِ برند؛ روشن → سطحِ تیره؛ سبز/قرمز (وضعیت) دست‌نخورده
                    if (IsLight(b.BackColor))
                    { b.BackColor = t.Surface2; b.ForeColor = t.TextPrimary; }
                    else if (IsBluish(b.BackColor))
                    { b.BackColor = t.AccentColor; b.ForeColor = Color.White; }
                    if (b.FlatStyle == FlatStyle.Flat) b.FlatAppearance.BorderSize = 0;
                    break;

                case Label lbl:
                    if (IsLight(lbl.BackColor)) lbl.BackColor = t.CardBack;
                    if (IsDarkText(lbl.ForeColor)) lbl.ForeColor = t.TextPrimary;
                    break;

                case SplitContainer:
                case Panel:   // شاملِ FlowLayoutPanel و TableLayoutPanel نیز می‌شود
                    if (IsLight(c.BackColor)) c.BackColor = t.FormBack;
                    break;
            }
        }

        // ══════════════════════════════════════════════════════
        //  صفحه تنظیمات — ساخت UI
        // ══════════════════════════════════════════════════════

        private void BuildSettingsPage()
        {
            _settingsBuilt = true;
            pnlSettings.Controls.Clear();
            pnlSettings.AutoScroll = true;
            pnlSettings.Padding    = new Padding(20, 14, 20, 24);

            var t = _theme;

            // ── عنوان ─────────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = "⚙  تنظیمات",
                Font      = TryFont("Segoe UI Variable Display", 22f)
                         ?? TryFont("Segoe UI", 22f)
                         ?? new Font("Tahoma", 18f, FontStyle.Bold),
                ForeColor = t.TextPrimary,
                BackColor = t.FormBack,
                Dock      = DockStyle.Top,
                Height    = 62,
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 20, 0)
            };

            // ── کارت: تم و رنگ ───────────────────────────────────
            var pnlThemeCard = MakeCard(t, 0);
            pnlThemeCard.Height = 210;   // عنوان(38)+زیرعنوان(22)+flow(132)+padding(18)

            var lblThemeTitle = new Label
            {
                Text      = "🎨  تم و رنگ",
                Font      = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = t.TextPrimary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 38,
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblThemeSub = new Label
            {
                Text      = "ظاهر نرم‌افزار را انتخاب کنید. تغییر بلافاصله اعمال می‌شود.",
                Font      = new Font("Tahoma", 9f),
                ForeColor = t.TextSecondary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleRight
            };

            // ── ردیف کارت‌های تم ─────────────────────────────────
            var flowThemes = new FlowLayoutPanel
            {
                Dock          = DockStyle.Top,
                Height        = 132,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = false,
                AutoScroll    = true,     // اسکرول افقی اگه کارت‌ها جا نشوند
                Padding       = new Padding(8, 8, 8, 0),
                BackColor     = t.CardBack
            };

            // 5 تم ثابت
            foreach (var kv in ThemeManager.Themes)
                flowThemes.Controls.Add(MakeThemeCard(kv.Value, kv.Key == _settings.ThemeName, t));

            // تم سفارشی
            var customTheme = ThemeManager.BuildCustom(
                _settings.CustomAccent, _settings.CustomSidebar, _settings.CustomForm);
            flowThemes.Controls.Add(MakeThemeCard(customTheme, "custom" == _settings.ThemeName, t));

            // ─── ترتیب افزودن به pnlThemeCard ───────────────────
            pnlThemeCard.Controls.Add(flowThemes);      // Top
            pnlThemeCard.Controls.Add(lblThemeSub);     // Top
            pnlThemeCard.Controls.Add(lblThemeTitle);   // Top (بالا)

            // ── کارت: تنظیم رنگ کاربر ────────────────────────────
            // ارتفاع = عنوان(36) + زیرعنوان(22) + رنگ‌ها(60) + padding = 140
            var pnlCustomCard = MakeCard(t, 12);
            pnlCustomCard.Height  = 140;
            pnlCustomCard.Visible = (_settings.ThemeName == "custom");

            var lblCustomTitle = new Label
            {
                Text      = "🖌  تنظیم رنگ کاربر",
                Font      = new Font("Tahoma", 11f, FontStyle.Bold),
                ForeColor = t.TextPrimary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 36,
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblCustomSub = new Label
            {
                Text      = "رنگ‌های اصلی نرم‌افزار را سفارشی کنید.",
                Font      = new Font("Tahoma", 9f),
                ForeColor = t.TextSecondary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleRight
            };

            var btnAccent  = MakeColorBtn("رنگ اصلی",   ThemeManager.ParseHex(_settings.CustomAccent,  Color.FromArgb(0, 120, 212)));
            var btnSidebar = MakeColorBtn("سایدبار",    ThemeManager.ParseHex(_settings.CustomSidebar, Color.FromArgb(26, 42, 74)));
            var btnFormBg  = MakeColorBtn("پس‌زمینه",  ThemeManager.ParseHex(_settings.CustomForm,    Color.FromArgb(24, 24, 36)));

            btnAccent.Click += (s, _) =>
            {
                using var dlg = new ColorDialog { Color = btnAccent.BackColor, FullOpen = true };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    btnAccent.BackColor = dlg.Color;
                    _settings.CustomAccent = ThemeManager.ToHex(dlg.Color);
                    _settings.Save();
                    if (_settings.ThemeName == "custom") SelectTheme("custom");
                }
            };
            btnSidebar.Click += (s, _) =>
            {
                using var dlg = new ColorDialog { Color = btnSidebar.BackColor, FullOpen = true };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    btnSidebar.BackColor = dlg.Color;
                    _settings.CustomSidebar = ThemeManager.ToHex(dlg.Color);
                    _settings.Save();
                    if (_settings.ThemeName == "custom") SelectTheme("custom");
                }
            };
            btnFormBg.Click += (s, _) =>
            {
                using var dlg = new ColorDialog { Color = btnFormBg.BackColor, FullOpen = true };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    btnFormBg.BackColor = dlg.Color;
                    _settings.CustomForm = ThemeManager.ToHex(dlg.Color);
                    _settings.Save();
                    if (_settings.ThemeName == "custom") SelectTheme("custom");
                }
            };

            // FlowLayout برای دکمه‌های رنگ (RTL)
            var flowColors = new FlowLayoutPanel
            {
                Dock          = DockStyle.Top,
                Height        = 60,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = false,
                BackColor     = t.CardBack,
                Padding       = new Padding(0, 6, 6, 6)
            };
            flowColors.Controls.Add(btnAccent);
            flowColors.Controls.Add(btnSidebar);
            flowColors.Controls.Add(btnFormBg);

            pnlCustomCard.Controls.Add(flowColors);
            pnlCustomCard.Controls.Add(lblCustomSub);
            pnlCustomCard.Controls.Add(lblCustomTitle);

            // فاصله‌ها
            var lblGap1 = new Label { Dock = DockStyle.Top, Height = 12, BackColor = t.FormBack };
            var lblGap2 = new Label { Dock = DockStyle.Top, Height = 12, BackColor = t.FormBack };
            var lblGap3 = new Label { Dock = DockStyle.Top, Height = 12, BackColor = t.FormBack };

            // کارت فونت
            var pnlFontCard = BuildFontCard(t);

            // ── ترتیب نهایی صفحه ─────────────────────────────────
            // (Controls.Add با Dock=Top: آخری = بالاترین)
            // ترتیب افزودن: آخری بالاترین (Dock=Top)
            pnlSettings.Controls.Add(pnlCustomCard);    // پایین‌ترین
            pnlSettings.Controls.Add(lblGap3);
            pnlSettings.Controls.Add(pnlFontCard);      // کارت فونت
            pnlSettings.Controls.Add(lblGap2);
            pnlSettings.Controls.Add(pnlThemeCard);     // کارت تم
            pnlSettings.Controls.Add(lblGap1);
            pnlSettings.Controls.Add(lblTitle);         // بالاترین (عنوان صفحه)
        }

        // ── کارت‌ظاهری Windows 11 ─────────────────────────────
        private Panel MakeCard(AppTheme t, int topMargin)
        {
            var card = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 230,         // تنظیم در BuildSettingsPage اگر لازم باشد
                BackColor = t.CardBack,
                Padding   = new Padding(14, 10, 14, 10)
            };
            if (topMargin > 0)
                card.Margin = new Padding(0, topMargin, 0, 0);
            card.Paint += (s, e) =>
            {
                var p = (Panel)s!;
                using (var pen = new Pen(t.BorderColor, 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return card;
        }

        // ── کارت انتخاب تم ───────────────────────────────────
        private Panel MakeThemeCard(AppTheme th, bool selected, AppTheme uiTheme)
        {
            const int W = 132, H = 110;

            var card = new Panel
            {
                Size      = new Size(W, H),
                BackColor = th.CardBack,
                Cursor    = Cursors.Hand,
                Margin    = new Padding(0, 0, 8, 0),
                Tag       = th.Id
            };

            // ── پیش‌نمایش رنگی ────────────────────────────────
            var pnlPreview = new Panel
            {
                Size     = new Size(W, H - 32),
                Location = new Point(0, 0)
            };
            pnlPreview.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                using (var b = new SolidBrush(th.FormBack))
                    g.FillRectangle(b, 0, 0, W, H - 32);
                using (var b = new SolidBrush(th.SidebarBack))
                    g.FillRectangle(b, 0, 0, 28, H - 32);
                using (var b = new SolidBrush(th.SidebarActive))
                {
                    g.FillRectangle(b, 4, 18, 20, 4);
                    g.FillRectangle(b, 4, 28, 20, 4);
                }
                using (var b = new SolidBrush(th.CardBack))
                {
                    g.FillRectangle(b, 34, 8, 82, 11);
                    g.FillRectangle(b, 34, 25, 62, 9);
                }
                using (var b = new SolidBrush(th.AccentColor))
                    g.FillRectangle(b, 34, 42, 44, 15);
            };
            card.Controls.Add(pnlPreview);

            // ── نام تم ────────────────────────────────────────
            var lblName = new Label
            {
                Text      = th.DisplayName,
                Size      = new Size(selected ? W - 26 : W, 32),
                Location  = new Point(selected ? 26 : 0, H - 32),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = uiTheme.TextPrimary,
                Font      = new Font("Tahoma", selected ? 9f : 8.5f,
                               selected ? FontStyle.Bold : FontStyle.Regular),
                BackColor = uiTheme.CardBack
            };
            card.Controls.Add(lblName);

            // ── علامت انتخاب ──────────────────────────────────
            if (selected)
            {
                var lblCheck = new Label
                {
                    Text      = "✓",
                    Size      = new Size(26, 32),
                    Location  = new Point(0, H - 32),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = uiTheme.AccentColor,
                    Font      = new Font("Tahoma", 11f, FontStyle.Bold),
                    BackColor = uiTheme.CardBack
                };
                card.Controls.Add(lblCheck);
                lblCheck.Click += (s, _) => SelectTheme(th.Id);
            }

            // ── حاشیه (انتخاب‌شده = accent، غیره = کمرنگ) ────
            card.Paint += (s, e) =>
            {
                var clr = selected ? uiTheme.AccentColor : uiTheme.BorderColor;
                int bw  = selected ? 2 : 1;
                using (var pen = new Pen(clr, bw))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            // ── کلیک روی هر بخش از کارت ──────────────────────
            string id = th.Id;
            card.Click    += (s, _) => SelectTheme(id);
            pnlPreview.Click += (s, _) => SelectTheme(id);
            lblName.Click += (s, _) => SelectTheme(id);

            return card;
        }

        // ── دکمه رنگ‌دهنده ───────────────────────────────────
        private static Button MakeColorBtn(string label, Color back)
        {
            var btn = new Button
            {
                Text      = label,
                Size      = new Size(110, 42),
                BackColor = back,
                ForeColor = back.GetBrightness() < 0.5f ? Color.White : Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
                Cursor    = Cursors.Hand,
                Margin    = new Padding(0, 0, 6, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        /// <summary>انتخاب تم جدید — ذخیره و اعمال</summary>
        private void SelectTheme(string themeId)
        {
            // برنامه فقط تاریک است؛ هر انتخابی به پالت تاریکِ CLICK نگاشت می‌شود
            _settings.ThemeName = "dark";
            _settings.Save();
            ApplyTheme(ThemeManager.Themes["dark"]);
        }

        // ══════════════════════════════════════════════════════
        //  فونت
        // ══════════════════════════════════════════════════════

        /// <summary>اعمال فونت انتخابی روی تمام کنترل‌های اصلی</summary>
        private void ApplyFont(string family, float size, FontStyle style)
        {
            var f    = TryFont(family, size, style)        ?? new Font("Tahoma", size, style);
            var fHdr = TryFont(family, size, FontStyle.Bold) ?? new Font("Tahoma", size, FontStyle.Bold);
            var fLg  = TryFont(family, size + 2f, style)   ?? new Font("Tahoma", size + 2f);

            this.Font = f;

            // سایدبار
            foreach (Control c in pnlSidebar.Controls)
                if (c is Button b) b.Font = f;

            // جستجو
            txtSearch.Font = fLg;

            // فیلدهای متنی
            txtFolder.Font      = f;
            txtPriceFolder.Font = f;
            txtExcelFile.Font   = f;

            // برچسب‌ها
            lblGlobalStatus.Font = fHdr;

            // ListView‌ها
            lvwStatus.Font       = f;
            lvwPriceSources.Font = f;

            // DataGridView‌ها
            foreach (var dgv in new DataGridView[] { dgvSearch, dgvPriceSearch, dgvColumns })
            {
                dgv.Font = f;
                dgv.ColumnHeadersDefaultCellStyle.Font = fHdr;
            }
        }

        private static FontStyle ParseFontEffect(string effect) => effect switch
        {
            "Bold"       => FontStyle.Bold,
            "Italic"     => FontStyle.Italic,
            "BoldItalic" => FontStyle.Bold | FontStyle.Italic,
            _            => FontStyle.Regular
        };

        private static bool IsFontInstalled(string name)
        {
            try { using var ff = new System.Drawing.FontFamily(name); return true; }
            catch { return false; }
        }

        private void SelectFont(string fontName)
        {
            _settings.FontFamily = fontName;
            _settings.Save();
            ApplyFont(fontName, _settings.FontSize, ParseFontEffect(_settings.FontEffect));
            BuildSettingsPage();
        }

        /// <summary>کارت انتخاب فونت — ردیف پیش‌نمایش + اندازه + جلوه</summary>
        private Panel BuildFontCard(AppTheme t)
        {
            var card = MakeCard(t, 0);
            card.Height = 360;   // عنوان(38)+زیرعنوان(22)+فونت‌ها(184)+sep(1)+اندازه(48)+sep(1)+جلوه(44)+padding(22)

            var lblFontTitle = new Label
            {
                Text      = "🔤  فونت و نوشتار",
                Font      = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = t.TextPrimary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 38,
                TextAlign = ContentAlignment.MiddleRight
            };
            var lblFontSub = new Label
            {
                Text      = "فونت، اندازه و جلوه متن نرم‌افزار را تنظیم کنید.",
                Font      = new Font("Tahoma", 9f),
                ForeColor = t.TextSecondary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Top,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleRight
            };

            // ── ردیف انتخاب فونت ──────────────────────────────────
            string[] fontNames =
            {
                "Tahoma", "B Nazanin", "B Titr", "B Koodak", "B Zar",
                "B Traffic", "IRANSans", "Vazir", "Vazirmatn", "Sahel"
            };
            var flowFonts = new FlowLayoutPanel
            {
                Dock          = DockStyle.Top,
                Height        = 184,           // دو ردیف: 80×2 + gap + padding
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = true,          // کارت‌ها رپ می‌شوند، اسکرول داخلی نیست
                AutoScroll    = false,
                Padding       = new Padding(4, 6, 4, 4),
                BackColor     = t.CardBack
            };
            foreach (var fn in fontNames)
                flowFonts.Controls.Add(
                    MakeFontPreviewCard(fn, IsFontInstalled(fn), fn == _settings.FontFamily, t));

            var sep1 = new Label { Dock = DockStyle.Top, Height = 1, BackColor = t.BorderColor };

            // ── ردیف اندازه فونت ──────────────────────────────────
            var pnlSizeRow = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 48,
                BackColor = t.CardBack,
                Padding   = new Padding(8, 8, 10, 0)
            };
            var lblSizeLbl = new Label
            {
                Text      = "اندازه:",
                Font      = new Font("Tahoma", 9.5f),
                ForeColor = t.TextSecondary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Right,
                Width     = 62,
                TextAlign = ContentAlignment.MiddleRight
            };
            var lblSizeVal = new Label
            {
                Text      = $"{(int)_settings.FontSize}",
                Font      = new Font("Tahoma", 10f, FontStyle.Bold),
                ForeColor = t.AccentColor,
                BackColor = t.CardBack,
                Dock      = DockStyle.Left,
                Width     = 40,
                TextAlign = ContentAlignment.MiddleCenter
            };
            var trkSize = new TrackBar
            {
                Minimum       = 8,
                Maximum       = 16,
                Value         = (int)Math.Clamp(_settings.FontSize, 8, 16),
                TickFrequency = 2,
                SmallChange   = 1,
                Dock          = DockStyle.Fill,
                BackColor     = t.CardBack
            };
            trkSize.ValueChanged += (s, _) =>
            {
                _settings.FontSize = trkSize.Value;
                lblSizeVal.Text    = $"{trkSize.Value}";
                _settings.Save();
                ApplyFont(_settings.FontFamily, trkSize.Value,
                           ParseFontEffect(_settings.FontEffect));
            };
            pnlSizeRow.Controls.Add(trkSize);
            pnlSizeRow.Controls.Add(lblSizeVal);
            pnlSizeRow.Controls.Add(lblSizeLbl);

            var sep2 = new Label { Dock = DockStyle.Top, Height = 1, BackColor = t.BorderColor };

            // ── ردیف جلوه بصری ────────────────────────────────────
            var pnlStyleRow = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 44,
                BackColor = t.CardBack,
                Padding   = new Padding(8, 6, 10, 0)
            };
            var lblStyleLbl = new Label
            {
                Text      = "جلوه:",
                Font      = new Font("Tahoma", 9.5f),
                ForeColor = t.TextSecondary,
                BackColor = t.CardBack,
                Dock      = DockStyle.Right,
                Width     = 62,
                TextAlign = ContentAlignment.MiddleRight
            };
            var flowStyle = new FlowLayoutPanel
            {
                Dock          = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents  = false,
                BackColor     = t.CardBack,
                Padding       = new Padding(0, 0, 0, 0)
            };

            (string id, string label, FontStyle fs)[] effects =
            {
                ("Normal",    "معمولی",    FontStyle.Regular),
                ("Bold",      "ضخیم",      FontStyle.Bold),
                ("Italic",    "مورب",      FontStyle.Italic),
                ("BoldItalic","ضخیم+مورب", FontStyle.Bold | FontStyle.Italic),
            };
            foreach (var (id, label, fs) in effects)
            {
                bool sel = _settings.FontEffect == id;
                var btn = new Button
                {
                    Text      = label,
                    Size      = new Size(86, 30),
                    Margin    = new Padding(0, 0, 6, 0),
                    Font      = new Font("Tahoma", 9f, fs),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = sel ? t.AccentColor : t.InputBack,
                    ForeColor = sel ? Color.White   : t.TextPrimary,
                    Cursor    = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = sel ? t.AccentColor : t.BorderColor;
                btn.FlatAppearance.BorderSize  = 1;
                string capturedId = id;
                btn.Click += (s, _) =>
                {
                    _settings.FontEffect = capturedId;
                    _settings.Save();
                    ApplyFont(_settings.FontFamily, _settings.FontSize,
                               ParseFontEffect(_settings.FontEffect));
                    BuildSettingsPage();
                };
                flowStyle.Controls.Add(btn);
            }
            pnlStyleRow.Controls.Add(flowStyle);
            pnlStyleRow.Controls.Add(lblStyleLbl);

            // ترتیب: آخری = بالاترین
            card.Controls.Add(pnlStyleRow);
            card.Controls.Add(sep2);
            card.Controls.Add(pnlSizeRow);
            card.Controls.Add(sep1);
            card.Controls.Add(flowFonts);
            card.Controls.Add(lblFontSub);
            card.Controls.Add(lblFontTitle);

            return card;
        }

        /// <summary>کارت کوچک پیش‌نمایش یک فونت</summary>
        private Panel MakeFontPreviewCard(string fontName, bool installed,
                                          bool selected, AppTheme t)
        {
            const int W = 114, H = 80;
            var card = new Panel
            {
                Size      = new Size(W, H),
                BackColor = t.CardBack,
                Cursor    = installed ? Cursors.Hand : Cursors.Default,
                Margin    = new Padding(0, 0, 6, 6),   // فاصله راست + پایین بین کارت‌ها
                Tag       = fontName
            };

            // پیش‌نمایش متن فارسی
            var lblSample = new Label
            {
                Text      = installed ? "بلبرینگ\nBearing" : "نصب\nنشده",
                Font      = installed
                    ? (TryFont(fontName, 12f) ?? new Font("Tahoma", 12f))
                    : new Font("Tahoma", 8.5f),
                ForeColor = installed ? t.TextPrimary : t.TextSecondary,
                BackColor = t.CardBack,
                Bounds    = new Rectangle(0, 0, W, H - 22),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // نام فونت
            var lblName = new Label
            {
                Text      = fontName,
                Font      = new Font("Tahoma", 7.5f,
                                selected ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = selected  ? t.AccentColor :
                            installed ? t.TextPrimary  : t.TextSecondary,
                BackColor = t.CardBack,
                Bounds    = new Rectangle(0, H - 22, W, 22),
                TextAlign = ContentAlignment.MiddleCenter
            };

            card.Controls.Add(lblSample);
            card.Controls.Add(lblName);

            // حاشیه
            card.Paint += (s, e) =>
            {
                Color clr = selected ? t.AccentColor :
                            installed ? t.BorderColor :
                            ThemeManager.BlendColor(t.BorderColor, t.CardBack, 0.6f);
                int bw = selected ? 2 : 1;
                using (var pen = new Pen(clr, bw))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            if (installed)
            {
                string fn = fontName;
                card.Click      += (s, _) => SelectFont(fn);
                lblSample.Click += (s, _) => SelectFont(fn);
                lblName.Click   += (s, _) => SelectFont(fn);
            }
            return card;
        }

        private static Font? TryFont(string name, float size, FontStyle style = FontStyle.Regular)
        {
            try { return new Font(name, size, style); } catch { return null; }
        }

        private void btnSaveSettings_Click(object? sender, EventArgs e)
        {
            var table = GetSelectedTable();
            if (table == null) return;

            // اعتبارسنجی
            if (dgvColumns.IsCurrentCellInEditMode)
                dgvColumns.CommitEdit(DataGridViewDataErrorContexts.Commit);

            // بروزرسانی نام فایل اکسل
            string excelFile = txtExcelFile.Text.Trim();
            if (!string.IsNullOrEmpty(excelFile))
            {
                if (!excelFile.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                    excelFile += ".xlsx";
                table.ExcelFile = excelFile;
            }

            // بروزرسانی ستون‌ها
            table.Columns.Clear();
            foreach (DataGridViewRow row in dgvColumns.Rows)
            {
                if (row.IsNewRow) continue;
                string dbCol    = row.Cells[0].Value?.ToString()?.Trim() ?? "";
                string excelHdr = row.Cells[1].Value?.ToString()?.Trim() ?? "";
                if (string.IsNullOrEmpty(dbCol)) continue;

                table.Columns.Add(new ColumnMapping
                {
                    DbColumn    = dbCol,
                    ExcelHeader = excelHdr,
                    DataType    = row.Cells[2].Value?.ToString() ?? "Text",
                    IsKey       = row.Cells[3].Value is bool b && b
                });
            }

            _settings.Save();

            // migration ایمن: اضافه کردن ستون‌های جدید به جدول
            try
            {
                DatabaseHelper.EnsureAllTables(_settings.Tables);
                DatabaseHelper.EnsureAllTables(_settings.LastYearTables);
            }
            catch (Exception ex)
            {
                MessageBox.Show("تنظیمات ذخیره شد ولی migration دیتابیس با خطا مواجه شد:\n" + ex.Message,
                    "هشدار", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // ریست گرید جستجو (ستون‌های انبار ممکن است تغییر کرده باشند)
            _searchGridBuilt = false;
            dgvSearch.Columns.Clear();
            _searchSource.DataSource = null;
            // گرید لیست قیمت ستون‌های ثابت دارد — فقط DataSource پاک می‌شود
            _priceSearchSource.DataSource = null;

            MessageBox.Show("تنظیمات با موفقیت ذخیره شد.", "ذخیره",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ══════════════════════════════════════════════════════
        //  گردش کالا
        // ══════════════════════════════════════════════════════

        private void BuildGardeshPage()
        {
            _gardeshPageBuilt = true;
            pnlGardesh.Controls.Clear();
            pnlGardesh.RightToLeft = RightToLeft.Yes;
            pnlGardesh.BackColor   = Color.FromArgb(245, 247, 252);
            pnlGardesh.Padding     = new Padding(18, 12, 18, 10);

            // ── عنوان ──────────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = "🔄  گردش کالا",
                Dock      = DockStyle.Top,
                Height    = 44,
                Font      = new Font("Tahoma", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 50, 120),
                TextAlign = ContentAlignment.MiddleRight
            };

            // ── نوار جستجو + محدوده جستجو ─────────────────────────
            var pnlBar = new Panel
            {
                Dock    = DockStyle.Top,
                Height  = 76,
                Padding = new Padding(0, 4, 0, 2)
            };

            // TextBox جستجو
            var txtSearch = new TextBox
            {
                Dock            = DockStyle.Top,
                Height          = 32,
                Font            = new Font("Tahoma", 11f),
                PlaceholderText = "جستجو در ستون‌های انتخابی...",
                BackColor       = Color.White,
                ForeColor       = Color.FromArgb(20, 40, 80)
            };
            _txtGardeshSearch = txtSearch;

            // پنل چک‌باکس‌های محدوده جستجو
            var pnlSrch = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            var srchItems = new (string Text, bool Def)[]
            {
                ("کالا",           true),
                ("طرف حساب",       false),
                ("شماره فاکتور",   false),
                ("جمع ردیف",       false),
                ("فی",             false),
            };
            _chkGSrchKala   = null; _chkGSrchTaraf  = null;
            _chkGSrchFactur = null; _chkGSrchJam    = null; _chkGSrchFi = null;
            CheckBox?[] srchRefs = new CheckBox?[5];
            int sx = 4;
            for (int i = 0; i < srchItems.Length; i++)
            {
                var chk = new CheckBox
                {
                    Text      = srchItems[i].Text,
                    Checked   = srchItems[i].Def,
                    AutoSize  = true,
                    Font      = new Font("Tahoma", 8.5f),
                    ForeColor = Color.FromArgb(30, 60, 120),
                    Location  = new Point(sx, 4),
                    Cursor    = Cursors.Hand
                };
                chk.CheckedChanged += (s, e) =>
                {
                    string t = txtSearch.Text.Trim();
                    if (t.Length == 0 || t.Length >= 3)
                        _ = RunGardeshAsync(t.Length == 0 ? null : t);
                };
                pnlSrch.Controls.Add(chk);
                srchRefs[i] = chk;
                sx += 105;
            }
            _chkGSrchKala   = srchRefs[0];
            _chkGSrchTaraf  = srchRefs[1];
            _chkGSrchFactur = srchRefs[2];
            _chkGSrchJam    = srchRefs[3];
            _chkGSrchFi     = srchRefs[4];

            txtSearch.TextChanged += (s, e) =>
            {
                string t = txtSearch.Text.Trim();
                if (t.Length == 0 || t.Length >= 3)
                    _ = RunGardeshAsync(t.Length == 0 ? null : t);
            };
            pnlBar.Controls.Add(pnlSrch);
            pnlBar.Controls.Add(txtSearch);

            // ── چک‌باکس‌های فیلتر (جایگزین legend) ────────────────
            var pnlLegend = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 30,
                BackColor = Color.FromArgb(240, 243, 252),
                Padding   = new Padding(4, 2, 4, 2)
            };

            // ۴ چک‌باکس — هر کدوم هم امسال هم سال قبل را پوشش می‌دهد
            var chkItems = new (string Text, Color Fore)[]
            {
                ("خرید",              Color.FromArgb(0,   0,   160)),
                ("فروش",              Color.FromArgb(180, 0,   0  )),
                ("برگشت از خرید",    Color.FromArgb(0,   130, 0  )),
                ("برگشت از فروش",    Color.FromArgb(200, 110, 0  )),
            };

            _chkGKharid  = null; _chkGForosh  = null;
            _chkGBKharid = null; _chkGBForosh = null;

            int lx = 8;
            CheckBox?[] chkRefs = new CheckBox?[4];
            for (int ci = 0; ci < chkItems.Length; ci++)
            {
                var (text, fore) = chkItems[ci];
                var chk = new CheckBox
                {
                    Text      = text,
                    Checked   = true,
                    AutoSize  = true,
                    Font      = new Font("Tahoma", 8.5f, FontStyle.Bold),
                    ForeColor = fore,
                    Location  = new Point(lx, 5),
                    Cursor    = Cursors.Hand
                };
                chk.CheckedChanged += (s, e) => ApplyGardeshFilter();
                pnlLegend.Controls.Add(chk);
                chkRefs[ci] = chk;
                lx += 130;
            }
            _chkGKharid  = chkRefs[0];
            _chkGForosh  = chkRefs[1];
            _chkGBKharid = chkRefs[2];
            _chkGBForosh = chkRefs[3];

            // ── تعداد نتایج ─────────────────────────────────────────
            _lblGardeshCount = new Label
            {
                Dock      = DockStyle.Top,
                Height    = 22,
                Font      = new Font("Tahoma", 9f),
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleRight
            };

            // ── DataGridView ────────────────────────────────────────
            _dgvGardesh = new DataGridView
            {
                Dock                  = DockStyle.Fill,
                AllowUserToAddRows    = false,
                AllowUserToDeleteRows = false,
                ReadOnly              = true,
                RowHeadersVisible     = false,
                SelectionMode         = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns   = false,
                Font                  = new Font("Tahoma", 10f),
                ColumnHeadersHeight   = 32,
                RightToLeft           = RightToLeft.Yes,
                BackgroundColor       = Color.White,
                BorderStyle           = BorderStyle.None,
                GridColor             = Color.FromArgb(210, 218, 235),
                MultiSelect           = false,
                ClipboardCopyMode     = DataGridViewClipboardCopyMode.Disable
            };
            _dgvGardesh.RowTemplate.Height = 28;
            _dgvGardesh.DefaultCellStyle.BackColor          = Color.White;
            _dgvGardesh.DefaultCellStyle.ForeColor          = Color.FromArgb(20, 40, 80);
            _dgvGardesh.DefaultCellStyle.Alignment          = DataGridViewContentAlignment.MiddleRight;
            _dgvGardesh.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 220, 255);
            _dgvGardesh.DefaultCellStyle.SelectionForeColor = Color.Black;
            _dgvGardesh.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 255);
            _dgvGardesh.ColumnHeadersDefaultCellStyle.Font      = new Font("Tahoma", 9.5f, FontStyle.Bold);
            _dgvGardesh.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(210, 225, 255);
            _dgvGardesh.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _dgvGardesh.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // ستون‌ها — SortMode=Programmatic تا سورت دستی مدیریت شود
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NowType",       HeaderText="نوع",            DataPropertyName="NowType",       FillWeight=14, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="TarikhFactor",  HeaderText="تاریخ",          DataPropertyName="TarikhFactor",  FillWeight=12, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamTarafHesab", HeaderText="نام طرف حساب",  DataPropertyName="NamTarafHesab", FillWeight=20, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamKala",       HeaderText="نام کالا",       DataPropertyName="NamKala",       FillWeight=22, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Meghdad",       HeaderText="تعداد / متر",    DataPropertyName="Meghdad",       FillWeight=10, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Mojodi",        HeaderText="موجودی",         DataPropertyName="Mojodi",        FillWeight=11, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Fi",            HeaderText="فی",             DataPropertyName="Fi",            FillWeight=12, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="JamHarSatr",    HeaderText="جمع ردیف",       DataPropertyName="JamHarSatr",    FillWeight=14, SortMode=DataGridViewColumnSortMode.Programmatic });
            _dgvGardesh.Columns.Add(new DataGridViewTextBoxColumn
                { Name="ShomareFactur", HeaderText="شماره فاکتور",   DataPropertyName="ShomareFactur", FillWeight=14, SortMode=DataGridViewColumnSortMode.Programmatic });

            // کلیک روی سرستون → سورت
            _dgvGardesh.ColumnHeaderMouseClick += (s, e) =>
            {
                string col = _dgvGardesh.Columns[e.ColumnIndex].Name;
                if (_gardeshSortCol == col)
                    _gardeshSortDir = _gardeshSortDir == System.ComponentModel.ListSortDirection.Ascending
                        ? System.ComponentModel.ListSortDirection.Descending
                        : System.ComponentModel.ListSortDirection.Ascending;
                else
                {
                    _gardeshSortCol = col;
                    _gardeshSortDir = System.ComponentModel.ListSortDirection.Ascending;
                }
                ApplyGardeshFilter();
            };

            // دابل‌کلیک روی سل → فیلتر ستون
            _dgvGardesh.CellDoubleClick += GardeshCellDoubleClick;

            _dgvGardesh.CellFormatting += DgvGardesh_CellFormatting;
            _dgvGardesh.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.C && _dgvGardesh?.CurrentCell != null)
                {
                    string val = _dgvGardesh.CurrentCell.Value?.ToString()?.Trim() ?? "";
                    if (val.Length > 0) Clipboard.SetText(val);
                    e.Handled = e.SuppressKeyPress = true;
                }
            };

            // ── نوار فیلترهای فعال ────────────────────────────────
            _lblGardeshActiveFilters = new Label
            {
                Dock      = DockStyle.Top,
                Height    = 0,   // مخفی تا زمانی که فیلتری فعال باشد
                Font      = new Font("Tahoma", 8.5f),
                ForeColor = Color.FromArgb(0, 100, 180),
                BackColor = Color.FromArgb(230, 240, 255),
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(6, 0, 6, 0),
                Cursor    = Cursors.Hand
            };
            _lblGardeshActiveFilters.Click += (s, e) =>
            {
                _gardeshColFilters.Clear();
                _gardeshSortCol = "";
                ApplyGardeshFilter();
            };

            pnlGardesh.Controls.Add(_dgvGardesh);               // Fill — اول
            pnlGardesh.Controls.Add(_lblGardeshCount);          // Top
            pnlGardesh.Controls.Add(_lblGardeshActiveFilters);  // Top
            pnlGardesh.Controls.Add(pnlLegend);                 // Top
            pnlGardesh.Controls.Add(pnlBar);                    // Top
            pnlGardesh.Controls.Add(lblTitle);                  // Top — بالاترین

            // بدون جستجو هیچی لود نمی‌شود — حداقل ۳ کاراکتر لازم است
            if (_lblGardeshCount != null)
            {
                _lblGardeshCount.Text      = "برای جستجو حداقل ۳ کاراکتر وارد کنید";
                _lblGardeshCount.ForeColor = Color.Gray;
            }
        }

        // رنگ‌بندی ردیف‌ها بر اساس نوع تراکنش (مثل VBA)
        private static void DgvGardesh_CellFormatting(object? sender,
            DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView dgv) return;
            if (dgv.Rows[e.RowIndex].DataBoundItem is not System.Data.DataRowView drv) return;
            if (e.CellStyle is null) return;

            string nowType = drv["NowType"]?.ToString() ?? "";

            // رنگ متن بر اساس نوع
            Color fore = nowType switch
            {
                "خرید"                      => Color.FromArgb(0,   0,   160),
                "فروش"                      => Color.FromArgb(180, 0,   0  ),
                "برگشت خرید"               => Color.FromArgb(0,   130, 0  ),
                "برگشت فروش"               => Color.FromArgb(200, 110, 0  ),
                var t when t.Contains("سال قبل") && t.Contains("خرید") && !t.Contains("برگشت")
                                            => Color.FromArgb(80,  80,  200),
                var t when t.Contains("سال قبل") && t.Contains("فروش") && !t.Contains("برگشت")
                                            => Color.FromArgb(180, 60,  60 ),
                var t when t.Contains("سال قبل") && t.Contains("برگشت") && t.Contains("خرید")
                                            => Color.FromArgb(50,  160, 50 ),
                var t when t.Contains("سال قبل") && t.Contains("برگشت") && t.Contains("فروش")
                                            => Color.FromArgb(180, 140, 0  ),
                _                           => Color.FromArgb(20,  40,  80 )
            };

            string colName = dgv.Columns[e.ColumnIndex].Name;

            // ردیف «موجودی اول دوره» → خاکستری و کم‌رنگ
            if (nowType.Contains("اول دوره"))
            {
                fore = Color.FromArgb(110, 110, 120);
                e.CellStyle.Font = new Font(dgv.Font, FontStyle.Italic);
            }

            e.CellStyle.ForeColor          = fore;
            e.CellStyle.SelectionForeColor = fore;

            // ستون موجودی پررنگ‌تر تا برجسته باشد
            if (colName == "Mojodi")
                e.CellStyle.Font = new Font(dgv.Font, FontStyle.Bold);

            // فرمت هزارگان برای ستون‌های عددی
            if (colName is "Fi" or "JamHarSatr" or "Meghdad")
            {
                if (e.Value != null)
                {
                    string raw = e.Value.ToString()!.Replace(",", "").Trim();
                    if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal num))
                    {
                        e.Value = num == 0 ? "" : num.ToString("N0");
                        e.FormattingApplied = true;
                    }
                }
            }
        }

        // ══════════════════════════════════════════════════════
        //  ستون «موجودی» گردش کالا
        //  از موجودیِ واقعیِ فعلی (جدول anbar) شروع و برعکس به عقب محاسبه می‌شود؛
        //  آخرین تراکنش (سطر اول) = موجودیِ واقعی، و یک ردیف «موجودی اول دوره» در پایان.
        // ══════════════════════════════════════════════════════
        private static async Task ComputeGardeshMojodiAsync(System.Data.DataTable dt, CancellationToken ct)
        {
            if (dt == null || dt.Rows.Count == 0) return;
            if (!dt.Columns.Contains("Mojodi"))
                dt.Columns.Add("Mojodi", typeof(string));

            // نام کالاهای متمایز + موجودیِ فعلیِ آنها
            var order = new List<string>();
            var groups = new Dictionary<string, List<System.Data.DataRow>>(StringComparer.Ordinal);
            foreach (System.Data.DataRow r in dt.Rows)
            {
                var nm = r["NamKala"]?.ToString()?.Trim() ?? "";
                if (!groups.TryGetValue(nm, out var lst))
                {
                    lst = new List<System.Data.DataRow>();
                    groups[nm] = lst;
                    order.Add(nm);
                }
                lst.Add(r);
            }

            var curMap = await DatabaseHelper.GetMojodiMapAsync(order, ct);
            if (ct.IsCancellationRequested) return;

            var openingRows = new List<(string kala, decimal opening)>();
            foreach (var kala in order)
            {
                // ردیف‌ها به ترتیب تاریخ نزولی‌اند (جدیدترین اول) → محاسبهٔ برعکس
                decimal running = curMap.TryGetValue(kala, out var c) ? c : 0m;
                foreach (var r in groups[kala])
                {
                    r["Mojodi"] = FormatGardeshQty(running);
                    running -= GardeshQtyEffect(r);   // اثر این تراکنش را حذف کن تا موجودیِ قبلش به‌دست آید
                }
                openingRows.Add((kala, running));   // مانده پس از حذف همه = موجودی اول دوره
            }

            // ردیف «موجودی اول دوره» برای هر کالا (در انتها)
            foreach (var (kala, opening) in openingRows)
            {
                var nr = dt.NewRow();
                nr["NowType"] = "موجودی اول دوره";
                nr["NamKala"] = kala;
                nr["Mojodi"]  = FormatGardeshQty(opening);
                dt.Rows.Add(nr);
            }
        }

        // اثر هر تراکنش روی موجودی: خرید/برگشت‌فروش +  ، فروش/برگشت‌خرید −
        private static decimal GardeshQtyEffect(System.Data.DataRow r)
        {
            string t = r["NowType"]?.ToString()?.Trim() ?? "";
            decimal q = DatabaseHelper.ParseFlexibleDecimal(r["Meghdad"]?.ToString());
            if (t.StartsWith("برگشت خرید")) return -q;
            if (t.StartsWith("برگشت فروش")) return +q;
            if (t.StartsWith("خرید"))        return +q;
            if (t.StartsWith("فروش"))        return -q;
            return 0m;
        }

        private static string FormatGardeshQty(decimal d) => d.ToString("#,##0.###");

        private async Task RunGardeshAsync(string? term)
        {
            if (_dgvGardesh == null) return;

            // بدون جستجو هیچ کوئری زده نمی‌شود
            if (string.IsNullOrWhiteSpace(term))
            {
                _gardeshCts?.Cancel();
                _gardeshFullData = null;
                _dgvGardesh.DataSource = null;
                if (_lblGardeshCount != null)
                {
                    _lblGardeshCount.Text      = "برای جستجو حداقل ۳ کاراکتر وارد کنید";
                    _lblGardeshCount.ForeColor = Color.Gray;
                }
                return;
            }

            _gardeshCts?.Cancel();
            _gardeshCts?.Dispose();
            _gardeshCts = new CancellationTokenSource();
            var ct = _gardeshCts.Token;

            if (_lblGardeshCount != null)
            {
                _lblGardeshCount.Text      = "در حال بارگذاری...";
                _lblGardeshCount.ForeColor = Color.DarkBlue;
            }

            try
            {
                var dt = await DatabaseHelper.GetGardeshKalaAsync(
                    term,
                    srchKala   : _chkGSrchKala?.Checked   ?? true,
                    srchTaraf  : _chkGSrchTaraf?.Checked  ?? false,
                    srchFactur : _chkGSrchFactur?.Checked ?? false,
                    srchJam    : _chkGSrchJam?.Checked    ?? false,
                    srchFi     : _chkGSrchFi?.Checked     ?? false,
                    ct);
                if (ct.IsCancellationRequested) return;

                // ستون «موجودی»: محاسبهٔ برعکس از موجودیِ واقعیِ فعلی + ردیف موجودی اول دوره
                await ComputeGardeshMojodiAsync(dt, ct);
                if (ct.IsCancellationRequested) return;

                _gardeshFullData = dt;
                ApplyGardeshFilter();
            }
            catch (OperationCanceledException) { }
            catch
            {
                if (_lblGardeshCount != null)
                {
                    _lblGardeshCount.Text      = "خطا در بارگذاری";
                    _lblGardeshCount.ForeColor = Color.Red;
                }
            }
        }

        // فیلتر client-side بر اساس چک‌باکس‌های نوع تراکنش
        // فیلتر + سورت ترکیبی
        private void ApplyGardeshFilter()
        {
            if (_dgvGardesh == null || _gardeshFullData == null) return;

            bool showKharid  = _chkGKharid?.Checked  == true;
            bool showForosh  = _chkGForosh?.Checked  == true;
            bool showBKharid = _chkGBKharid?.Checked == true;
            bool showBForosh = _chkGBForosh?.Checked == true;
            bool allOn  = showKharid && showForosh && showBKharid && showBForosh;
            bool allOff = !showKharid && !showForosh && !showBKharid && !showBForosh;
            bool noColFilter = _gardeshColFilters.Count == 0;

            DataTable result;
            if (allOff)
            {
                result = _gardeshFullData.Clone();
            }
            else if (allOn && noColFilter)
            {
                result = _gardeshFullData;
            }
            else
            {
                result = _gardeshFullData.Clone();
                foreach (DataRow row in _gardeshFullData.Rows)
                {
                    // ── فیلتر نوع (چک‌باکس) ──────────────────────────
                    string t = row["NowType"]?.ToString()?.Trim() ?? "";
                    bool typeOk;
                    if      (t.StartsWith("برگشت خرید")) typeOk = showBKharid;
                    else if (t.StartsWith("برگشت فروش")) typeOk = showBForosh;
                    else if (t.StartsWith("خرید"))        typeOk = showKharid;
                    else if (t.StartsWith("فروش"))        typeOk = showForosh;
                    else typeOk = true;
                    if (!typeOk) continue;

                    // ── فیلتر ستونی (دابل‌کلیک) ──────────────────────
                    bool colOk = true;
                    foreach (var kvp in _gardeshColFilters)
                    {
                        if (!_gardeshFullData.Columns.Contains(kvp.Key)) continue;
                        string cell = row[kvp.Key]?.ToString() ?? "";
                        if (cell.IndexOf(kvp.Value, StringComparison.OrdinalIgnoreCase) < 0)
                        { colOk = false; break; }
                    }
                    if (!colOk) continue;

                    result.ImportRow(row);
                }
            }

            _dgvGardesh.DataSource = null;
            _dgvGardesh.DataSource = result;

            // ── سورت ─────────────────────────────────────────────────
            if (!string.IsNullOrEmpty(_gardeshSortCol) &&
                _dgvGardesh.Columns.Contains(_gardeshSortCol))
            {
                _dgvGardesh.Sort(
                    _dgvGardesh.Columns[_gardeshSortCol],
                    _gardeshSortDir);
            }

            // ── نوار فیلترهای فعال ───────────────────────────────────
            if (_lblGardeshActiveFilters != null)
            {
                if (_gardeshColFilters.Count > 0)
                {
                    var parts = _gardeshColFilters.Select(kvp =>
                    {
                        string header = _dgvGardesh.Columns.Contains(kvp.Key)
                            ? _dgvGardesh.Columns[kvp.Key].HeaderText
                            : kvp.Key;
                        return $"{header}: «{kvp.Value}»";
                    });
                    _lblGardeshActiveFilters.Text   = "فیلتر فعال: " + string.Join("  |  ", parts) + "   (کلیک برای پاک کردن)";
                    _lblGardeshActiveFilters.Height = 22;
                }
                else
                {
                    _lblGardeshActiveFilters.Text   = "";
                    _lblGardeshActiveFilters.Height = 0;
                }
            }

            int n = result.Rows.Count;
            if (_lblGardeshCount != null)
            {
                _lblGardeshCount.Text      = n == 0 ? "هیچ تراکنشی یافت نشد" : $"{n:N0} ردیف تراکنش";
                _lblGardeshCount.ForeColor = n > 0 ? Color.DarkGreen : Color.OrangeRed;
            }
        }

        // دابل‌کلیک روی سل → TextBox فیلتر روی سرستون
        private void GardeshCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (_dgvGardesh == null || e.RowIndex < 0) return;

            var col        = _dgvGardesh.Columns[e.ColumnIndex];
            string colName = col.Name;
            string colHdr  = col.HeaderText;
            string current = _gardeshColFilters.TryGetValue(colName, out var f) ? f : "";

            // محاسبه موقعیت TextBox روی سرستون در DGV
            Rectangle colRect = _dgvGardesh.GetColumnDisplayRectangle(e.ColumnIndex, true);
            int tbX = _dgvGardesh.Left + colRect.X;
            int tbY = _dgvGardesh.Top;

            var tb = new TextBox
            {
                Text        = current,
                Width       = colRect.Width,
                Height      = _dgvGardesh.ColumnHeadersHeight,
                Location    = new Point(tbX, tbY),
                Font        = new Font("Tahoma", 10f),
                BackColor   = Color.FromArgb(255, 255, 200),
                ForeColor   = Color.FromArgb(0, 60, 120),
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = $"فیلتر {colHdr}..."
            };

            // اضافه کردن به پنل پدر (نه DGV)
            var parent = _dgvGardesh.Parent!;
            parent.Controls.Add(tb);
            tb.BringToFront();
            tb.Focus();
            tb.SelectAll();

            void Commit()
            {
                if (tb.IsDisposed) return;
                string val = tb.Text.Trim();
                if (string.IsNullOrEmpty(val))
                    _gardeshColFilters.Remove(colName);
                else
                    _gardeshColFilters[colName] = val;
                parent.Controls.Remove(tb);
                tb.Dispose();
                ApplyGardeshFilter();
            }

            tb.KeyDown += (s, ke) =>
            {
                if (ke.KeyCode == Keys.Return)  { Commit(); ke.Handled = ke.SuppressKeyPress = true; }
                if (ke.KeyCode == Keys.Escape)  { parent.Controls.Remove(tb); tb.Dispose(); }
            };
            tb.LostFocus += (s, _) => Commit();
        }

        // ══════════════════════════════════════════════════════
        //  ماشین حساب
        // ══════════════════════════════════════════════════════

        private void BuildCalcPage()
        {
            _calcPageBuilt = true;

            // ── بارگذاری slotها از settings ─────────────────────────
            var saved = _settings.CalcSlots;
            for (int s = 0; s < 4; s++)
                for (int v = 0; v < 20; v++)
                    _calcSlots[s, v] = (saved != null && s < saved.Length && saved[s] != null && v < saved[s].Length)
                        ? saved[s][v] : 0;

            pnlCalc.Controls.Clear();
            pnlCalc.RightToLeft = RightToLeft.Yes;
            pnlCalc.BackColor   = Color.FromArgb(245, 247, 252);
            pnlCalc.Padding     = new Padding(18, 12, 18, 12);

            _calcQty   = new TextBox[10];
            _calcFi    = new TextBox[10];
            _calcTotal = new TextBox[10];

            // ── هدر صفحه ────────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = "🧮  ماشین حساب",
                Dock      = DockStyle.Top,
                Height    = 44,
                Font      = new Font("Tahoma", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 50, 120),
                TextAlign = ContentAlignment.MiddleRight
            };

            // ── ردیف عنوان ستون‌ها ──────────────────────────────────
            var pnlHdr = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 30,
                BackColor = Color.FromArgb(210, 225, 255)
            };
            var tlpHdr = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 7,
                RowCount    = 1,
                RightToLeft = RightToLeft.Yes
            };
            CalcSetupColumns(tlpHdr);
            tlpHdr.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tlpHdr.Controls.Add(CalcMakeHdrLbl("#"),        0, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl(""),         1, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl("تعداد"),   2, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl("×"),        3, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl("فی"),       4, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl("="),        5, 0);
            tlpHdr.Controls.Add(CalcMakeHdrLbl("جمع"),      6, 0);
            pnlHdr.Controls.Add(tlpHdr);

            // ── ۱۰ ردیف داده ─────────────────────────────────────────
            var pnlRows = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 10 * 38,
                BackColor = Color.White
            };

            for (int i = 0; i < 10; i++)
            {
                int rowIdx = i; // capture برای lambda
                var rowPanel = new Panel
                {
                    Left        = 0,
                    Top         = i * 38,
                    Width       = pnlRows.Width,
                    Height      = 37,
                    Anchor      = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                    BackColor   = i % 2 == 0 ? Color.White : Color.FromArgb(244, 247, 255),
                    RightToLeft = RightToLeft.Yes
                };

                var tlpRow = new TableLayoutPanel
                {
                    Dock        = DockStyle.Fill,
                    ColumnCount = 7,
                    RowCount    = 1,
                    RightToLeft = RightToLeft.Yes,
                    BackColor   = Color.Transparent
                };
                CalcSetupColumns(tlpRow);
                tlpRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                // شماره ردیف
                tlpRow.Controls.Add(new Label
                {
                    Text      = (i + 1).ToString(),
                    Dock      = DockStyle.Fill,
                    Font      = new Font("Tahoma", 9f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(100, 120, 160),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                }, 0, 0);

                // ستون دکمه‌ها: فقط ردیف‌های ۱-۴ (index 0-3)
                if (i < 4)
                {
                    int slot = i; // slot 0..3
                    var pnlBtns = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
                    var btnSave = new Button
                    {
                        Text      = "ذخیره",
                        Bounds    = new Rectangle(2, 3, 60, 28),
                        Font      = new Font("Tahoma", 8.5f),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.FromArgb(60, 120, 220),
                        ForeColor = Color.White,
                        Cursor    = Cursors.Hand
                    };
                    btnSave.FlatAppearance.BorderSize = 0;
                    btnSave.Click += (s, e) => CalcSaveSlot(slot);

                    var btnRestore = new Button
                    {
                        Text      = "بازگردانی",
                        Bounds    = new Rectangle(66, 3, 78, 28),
                        Font      = new Font("Tahoma", 8.5f),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.FromArgb(240, 245, 255),
                        ForeColor = Color.FromArgb(40, 80, 180),
                        Cursor    = Cursors.Hand
                    };
                    btnRestore.FlatAppearance.BorderSize = 1;
                    btnRestore.FlatAppearance.BorderColor = Color.FromArgb(180, 200, 240);
                    btnRestore.Click += (s, e) => CalcRestoreSlot(slot);

                    pnlBtns.Controls.Add(btnSave);
                    pnlBtns.Controls.Add(btnRestore);
                    tlpRow.Controls.Add(pnlBtns, 1, 0);
                }
                else
                {
                    tlpRow.Controls.Add(new Label { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 1, 0);
                }

                // TextBox تعداد
                var tbQty = CalcMakeTb();
                _calcQty[i] = tbQty;
                tbQty.TextChanged += (s, e) => CalcTbChanged(rowIdx, isQty: true);
                tbQty.KeyDown     += (s, e) => CalcKeyDown(e, rowIdx, isQty: true);
                tlpRow.Controls.Add(CalcWrapTb(tbQty), 2, 0);

                // × علامت
                tlpRow.Controls.Add(new Label
                {
                    Text      = "×",
                    Dock      = DockStyle.Fill,
                    Font      = new Font("Tahoma", 11f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(120, 140, 200),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                }, 3, 0);

                // TextBox فی (با ویژگی +×1000)
                var tbFi = CalcMakeTb();
                _calcFi[i] = tbFi;
                tbFi.TextChanged += (s, e) => CalcTbChanged(rowIdx, isQty: false);
                tbFi.KeyDown     += (s, e) => CalcKeyDown(e, rowIdx, isQty: false);
                tlpRow.Controls.Add(CalcWrapTb(tbFi), 4, 0);

                // = علامت
                tlpRow.Controls.Add(new Label
                {
                    Text      = "=",
                    Dock      = DockStyle.Fill,
                    Font      = new Font("Tahoma", 11f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(120, 140, 200),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                }, 5, 0);

                // TextBox جمع (ReadOnly)
                var tbTotal = new TextBox
                {
                    Dock        = DockStyle.Fill,
                    ReadOnly    = true,
                    Font        = new Font("Tahoma", 10f, FontStyle.Bold),
                    BackColor   = Color.FromArgb(240, 245, 255),
                    ForeColor   = Color.FromArgb(30, 60, 150),
                    TextAlign   = HorizontalAlignment.Center,
                    BorderStyle = BorderStyle.None
                };
                _calcTotal[i] = tbTotal;
                tlpRow.Controls.Add(CalcWrapTb(tbTotal, readOnly: true), 6, 0);

                rowPanel.Controls.Add(tlpRow);
                pnlRows.Controls.Add(rowPanel);
            }

            // ── خط جداکننده ─────────────────────────────────────────
            var sep = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 2,
                BackColor = Color.FromArgb(180, 200, 240)
            };

            // ── پنل پایین: جمع کل + پاک کردن ───────────────────────
            var pnlFooter = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 52,
                BackColor = Color.FromArgb(245, 248, 255),
                Padding   = new Padding(0, 8, 0, 8)
            };

            var btnClear = new Button
            {
                Text      = "پاک کردن",
                Width     = 110,
                Height    = 36,
                Dock      = DockStyle.Left,
                Font      = new Font("Tahoma", 10f),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(220, 60, 60),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand
            };
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click += (s, e) => CalcClearAll();

            var pnlGrand = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            var lblGrandCaption = new Label
            {
                Text      = "جمع کل:",
                Dock      = DockStyle.Right,
                Width     = 80,
                Font      = new Font("Tahoma", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 50, 120),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _lblCalcGrand = new Label
            {
                Text      = "—",
                Dock      = DockStyle.Right,
                Width     = 180,
                Font      = new Font("Tahoma", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 120, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(230, 248, 235)
            };
            pnlGrand.Controls.Add(_lblCalcGrand);
            pnlGrand.Controls.Add(lblGrandCaption);

            pnlFooter.Controls.Add(pnlGrand);
            pnlFooter.Controls.Add(btnClear);

            // ── ترتیب افزودن (DockStyle.Top: آخری بالاترین) ────────
            pnlCalc.Controls.Add(pnlFooter); // ۱ — اول اضافه = پایین‌ترین
            pnlCalc.Controls.Add(sep);
            pnlCalc.Controls.Add(pnlRows);
            pnlCalc.Controls.Add(pnlHdr);
            pnlCalc.Controls.Add(lblTitle);  // آخر اضافه = بالاترین
        }

        // ── هلپرهای ساخت کنترل ─────────────────────────────────────

        private static void CalcSetupColumns(TableLayoutPanel tlp)
        {
            tlp.ColumnStyles.Clear();
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));   // شماره
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152));  // دکمه‌ها
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  24));   // تعداد
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));   // ×
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  30));   // فی
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));   // =
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  30));   // جمع
        }

        private static Label CalcMakeHdrLbl(string text) => new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Tahoma", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 50, 120),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent
        };

        private static TextBox CalcMakeTb() => new TextBox
        {
            Dock      = DockStyle.Fill,
            Font      = new Font("Tahoma", 10.5f),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(20, 40, 80),
            TextAlign = HorizontalAlignment.Center
        };

        private static Panel CalcWrapTb(TextBox tb, bool readOnly = false)
        {
            var p = new Panel
            {
                Dock      = DockStyle.Fill,
                Padding   = new Padding(2, 4, 2, 4),
                BackColor = Color.Transparent
            };
            tb.Dock = DockStyle.Fill;
            p.Controls.Add(tb);
            return p;
        }

        // ── منطق محاسبه ────────────────────────────────────────────

        private void CalcTbChanged(int row, bool isQty)
        {
            if (_calcBusy) return;
            _calcBusy = true;
            try
            {
                var tb = isQty ? _calcQty[row] : _calcFi[row];
                string raw = tb.Text;

                // ویژگی +: در فیلد فی، اگر + وجود دارد × ۱۰۰۰
                if (!isQty && raw.Contains('+'))
                {
                    raw = raw.Replace("+", "").Replace(",", "").Trim();
                    if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal val))
                    {
                        val *= 1000;
                        tb.Text = val.ToString("N0");
                        tb.SelectionStart = tb.Text.Length;
                    }
                }
                else
                {
                    // هزارگان
                    CalcFormatTb(tb);
                }
                CalcRecalculate();
            }
            finally { _calcBusy = false; }
        }

        private static void CalcFormatTb(TextBox tb)
        {
            string raw = tb.Text.Replace(",", "").Trim();
            if (raw.Length == 0 || raw == "." || raw == "-") return;
            if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal num))
            {
                string fmt;
                // اگر نقطه اعشار در متن اصلی بود، حفظ اعشار
                if (tb.Text.Contains('.'))
                {
                    int decPlaces = tb.Text.Length - tb.Text.LastIndexOf('.') - 1;
                    fmt = num.ToString("N" + Math.Min(decPlaces, 4));
                }
                else
                {
                    fmt = num.ToString("N0");
                }
                if (tb.Text != fmt)
                {
                    tb.Text = fmt;
                    tb.SelectionStart = fmt.Length;
                }
            }
        }

        private static decimal CalcParse(TextBox tb)
        {
            string raw = tb.Text.Replace(",", "").Trim();
            if (raw.Length == 0) return 0;
            if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal v))
                return v;
            return 0;
        }

        private void CalcRecalculate()
        {
            decimal grand = 0;
            for (int i = 0; i < 10; i++)
            {
                decimal qty   = CalcParse(_calcQty[i]);
                decimal fi    = CalcParse(_calcFi[i]);
                decimal total = qty * fi;
                grand += total;
                if (_calcTotal[i] != null)
                    _calcTotal[i].Text = total == 0 ? "" : total.ToString("N0");
            }
            if (_lblCalcGrand != null)
                _lblCalcGrand.Text = grand == 0 ? "—" : grand.ToString("N0");
        }

        // ── Navigation: Enter پایین، Tab زیگزاگ ────────────────────

        private void CalcKeyDown(KeyEventArgs e, int row, bool isQty)
        {
            if (e.KeyCode == Keys.Return)
            {
                // حرکت به ردیف بعدی در همان ستون
                int next = (row + 1) % 10;
                var target = isQty ? _calcQty[next] : _calcFi[next];
                target?.Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Tab && !e.Shift)
            {
                // زیگزاگ: qty→fi همان ردیف، fi→qty ردیف بعد
                TextBox? target;
                if (isQty)
                    target = _calcFi[row];
                else
                    target = _calcQty[(row + 1) % 10];
                target?.Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Tab && e.Shift)
            {
                // معکوس: fi→qty همان ردیف، qty→fi ردیف قبل
                TextBox? target;
                if (!isQty)
                    target = _calcQty[row];
                else
                    target = _calcFi[(row + 9) % 10];
                target?.Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
        }

        // ── ذخیره و بازگردانی Slot ─────────────────────────────────

        private void CalcSaveSlot(int slot)
        {
            for (int i = 0; i < 10; i++)
            {
                _calcSlots[slot, i]      = CalcParse(_calcQty[i]);
                _calcSlots[slot, i + 10] = CalcParse(_calcFi[i]);
            }
            // ذخیره دائمی در settings.json
            for (int i = 0; i < 20; i++)
                _settings.CalcSlots[slot][i] = _calcSlots[slot, i];
            try { _settings.Save(); } catch { }
        }

        private void CalcRestoreSlot(int slot)
        {
            _calcBusy = true;
            try
            {
                for (int i = 0; i < 10; i++)
                {
                    decimal qty = _calcSlots[slot, i];
                    decimal fi  = _calcSlots[slot, i + 10];
                    _calcQty[i].Text = qty == 0 ? "" : qty.ToString("N0");
                    _calcFi[i].Text  = fi  == 0 ? "" : fi.ToString("N0");
                }
            }
            finally { _calcBusy = false; }
            CalcRecalculate();
        }

        private void CalcClearAll()
        {
            _calcBusy = true;
            try
            {
                for (int i = 0; i < 10; i++)
                {
                    _calcQty[i].Text   = "";
                    _calcFi[i].Text    = "";
                    _calcTotal[i].Text = "";
                }
            }
            finally { _calcBusy = false; }
            if (_lblCalcGrand != null) _lblCalcGrand.Text = "—";
            _calcQty[0]?.Focus();
        }

        // ══════════════════════════════════════════════════════
        //  صفحه قیمت تلفنی
        // ══════════════════════════════════════════════════════

        private void BuildPhonePricePage()
        {
            _phonePriceData     = null;

            pnlPhonePrice.Controls.Clear();
            pnlPhonePrice.Padding   = new Padding(18, 14, 18, 14);
            pnlPhonePrice.BackColor = _theme.FormBack;

            var t = _theme;

            // ── هدر ─────────────────────────────────────────────
            var pnlHeader = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 52,
                BackColor = t.FormBack
            };
            var lblTitle = new Label
            {
                Text      = "📞  قیمت تلفنی",
                Font      = new Font(_settings.FontFamily, 14f, FontStyle.Bold),
                ForeColor = t.TextPrimary,
                BackColor = t.FormBack,
                Dock      = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };
            pnlHeader.Controls.Add(lblTitle);

            // ── برچسب حالت ───────────────────────────────────────
            _lblPhonePriceMode = new Label
            {
                Text      = "حالت ورود — ردیف‌ها را پر کنید و دکمه ثبت را بزنید",
                Dock      = DockStyle.Top,
                Height    = 30,
                Font      = new Font("Tahoma", 9.5f),
                ForeColor = Color.FromArgb(0, 120, 60),
                BackColor = Color.FromArgb(230, 252, 238),
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 10, 0)
            };

            // ── DataGridView اصلی ─────────────────────────────────
            _dgvPhonePrice = new DataGridView
            {
                Dock                  = DockStyle.Fill,
                AllowUserToAddRows    = true,
                AllowUserToDeleteRows = false,
                RowHeadersVisible     = false,
                ReadOnly              = false,
                SelectionMode         = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns   = false,
                Font                  = new Font("Tahoma", 10.5f),
                ColumnHeadersHeight   = 38,
                RightToLeft           = RightToLeft.Yes,
                BackgroundColor       = Color.White,
                BorderStyle           = BorderStyle.None,
                GridColor             = Color.FromArgb(220, 225, 235),
                MultiSelect           = false,
                ShowCellToolTips      = false,
                AutoSizeColumnsMode   = DataGridViewAutoSizeColumnsMode.Fill
            };
            _dgvPhonePrice.RowTemplate.Height = 34;
            _dgvPhonePrice.ColumnHeadersDefaultCellStyle.Font =
                new Font("Tahoma", 10.5f, FontStyle.Bold);
            _dgvPhonePrice.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(225, 235, 255);
            _dgvPhonePrice.ColumnHeadersDefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
            _dgvPhonePrice.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
            _dgvPhonePrice.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(180, 210, 250);
            _dgvPhonePrice.DefaultCellStyle.SelectionForeColor = Color.Black;
            _dgvPhonePrice.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(245, 248, 255);

            // رنگ پیش‌فرض سلول‌ها — صریحاً تنظیم می‌شود تا در تم تاریک متن دیده شود
            _dgvPhonePrice.DefaultCellStyle.BackColor = Color.White;
            _dgvPhonePrice.DefaultCellStyle.ForeColor = Color.Black;
            _dgvPhonePrice.AlternatingRowsDefaultCellStyle.ForeColor = Color.Black;

            // تاریخ امروز برای ردیف جدید (ستاره)
            _dgvPhonePrice.DefaultValuesNeeded += (s, ev) =>
            {
                ev.Row.Cells["Tarikh"].Value = TodayPersianDate();
            };

            // هزارگان: فرمت‌بندی نمایش و هنگام ورود
            _dgvPhonePrice.CellFormatting        += PhonePriceMoney_CellFormatting;
            _dgvPhonePrice.CellEndEdit           += PhonePriceMoney_CellEndEdit;
            _dgvPhonePrice.EditingControlShowing += PhonePriceMoney_EditingControlShowing;

            // Ctrl+C فقط مقدار سلول فعلی را کپی کند (نه کل ردیف)
            _dgvPhonePrice.ClipboardCopyMode = DataGridViewClipboardCopyMode.Disable;
            _dgvPhonePrice.KeyDown           += PhonePriceDgv_KeyDown;

            // ستون‌ها (DataPropertyName برای حالت Edit استفاده می‌شود)
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Tarikh",         HeaderText="تاریخ",       DataPropertyName="Tarikh",         FillWeight=15, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamKala",        HeaderText="نام کالا",    DataPropertyName="NamKala",        FillWeight=30, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="FiKharid",       HeaderText="فی خرید",     DataPropertyName="FiKharid",       FillWeight=15, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="NamForoshandeh", HeaderText="نام فروشنده", DataPropertyName="NamForoshandeh", FillWeight=25, SortMode=DataGridViewColumnSortMode.NotSortable });
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="QimatDolar",     HeaderText="قیمت دلار",   DataPropertyName="QimatDolar",     FillWeight=15, SortMode=DataGridViewColumnSortMode.NotSortable });
            // ستون Id — پنهان، برای ویرایش/حذف در Edit mode
            _dgvPhonePrice.Columns.Add(new DataGridViewTextBoxColumn
                { Name="Id", HeaderText="Id", DataPropertyName="Id", Visible=false, SortMode=DataGridViewColumnSortMode.NotSortable });

            // ── نوار پایین (دکمه‌ها) ─────────────────────────────
            var pnlFooter = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 54,
                BackColor = t.FormBack
            };

            _btnPhonePriceSubmit = new Button
            {
                Text      = "💾  ثبت",
                Bounds    = new Rectangle(6, 9, 130, 36),
                Font      = new Font("Tahoma", 10.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 140, 70),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            _btnPhonePriceSubmit.FlatAppearance.BorderSize = 0;
            _btnPhonePriceSubmit.Click += PhonePriceSubmit_Click;

            // دکمه اکسل — با منوی واردات / صادرات
            var cmsExcel = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
            cmsExcel.Items.Add("📤  خروجی به اکسل",         null, PhonePriceExportExcel_Click);
            cmsExcel.Items.Add("📥  وارد کردن از اکسل",    null, PhonePriceImportExcel_Click);

            _btnPhonePriceExcel = new Button
            {
                Text      = "📊",
                Bounds    = new Rectangle(142, 9, 48, 36),
                Font      = new Font("Segoe UI Emoji", 14f),
                BackColor = Color.FromArgb(32, 130, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            _btnPhonePriceExcel.FlatAppearance.BorderSize = 0;
            _btnPhonePriceExcel.Click += (s, ev) =>
                cmsExcel.Show(_btnPhonePriceExcel!, 0, _btnPhonePriceExcel!.Height);

            _btnPhonePriceEdit = new Button
            {
                Text      = "✏️  ویرایش",
                Bounds    = new Rectangle(196, 9, 130, 36),
                Font      = new Font("Tahoma", 10f),
                BackColor = Color.FromArgb(60, 90, 160),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            _btnPhonePriceEdit.FlatAppearance.BorderSize = 0;
            _btnPhonePriceEdit.Click += PhonePriceEdit_Click;

            _btnPhonePriceSave = new Button
            {
                Text      = "💾  ذخیره تغییرات",
                Bounds    = new Rectangle(6, 9, 165, 36),
                Font      = new Font("Tahoma", 10.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 140, 70),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Visible   = false,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            _btnPhonePriceSave.FlatAppearance.BorderSize = 0;
            _btnPhonePriceSave.Click += PhonePriceSave_Click;

            _btnPhonePriceCancel = new Button
            {
                Text      = "❌  لغو",
                Bounds    = new Rectangle(177, 9, 110, 36),
                Font      = new Font("Tahoma", 10f),
                BackColor = Color.FromArgb(160, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Visible   = false,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            _btnPhonePriceCancel.FlatAppearance.BorderSize = 0;
            _btnPhonePriceCancel.Click += PhonePriceCancel_Click;

            pnlFooter.Controls.Add(_btnPhonePriceSubmit);
            pnlFooter.Controls.Add(_btnPhonePriceExcel);
            pnlFooter.Controls.Add(_btnPhonePriceEdit);
            pnlFooter.Controls.Add(_btnPhonePriceSave);
            pnlFooter.Controls.Add(_btnPhonePriceCancel);

            // بارگذاری حالت پیش‌فرض: 10 ردیف خالی برای ورود
            PhonePriceLoadEntryRows();

            // ترتیب افزودن (DockStyle.Top: آخری = بالاترین)
            pnlPhonePrice.Controls.Add(_dgvPhonePrice);     // Fill — اول
            pnlPhonePrice.Controls.Add(pnlFooter);           // Bottom
            pnlPhonePrice.Controls.Add(_lblPhonePriceMode); // Top
            pnlPhonePrice.Controls.Add(pnlHeader);           // Top — آخری = بالاترین
        }

        // ── بارگذاری ردیف‌های خالی (حالت ورود) ──────────────────
        private void PhonePriceLoadEntryRows()
        {
            if (_dgvPhonePrice == null) return;
            _dgvPhonePrice.AllowUserToDeleteRows = false;
            _dgvPhonePrice.DataSource            = null;
            _dgvPhonePrice.Rows.Clear();
            string todayShamsi = TodayPersianDate();
            for (int i = 0; i < 10; i++)
            {
                int idx = _dgvPhonePrice.Rows.Add();
                _dgvPhonePrice.Rows[idx].Cells["Tarikh"].Value = todayShamsi;
            }
            _dgvPhonePrice.AllowUserToAddRows = true;
        }

        // ── بارگذاری داده‌های موجود (حالت ویرایش) ──────────────────
        private void PhonePriceLoadEditRows()
        {
            if (_dgvPhonePrice == null) return;
            try
            {
                _phonePriceData              = DatabaseHelper.GetPhonePrices();
                _phonePriceData.DefaultView.Sort = "Tarikh DESC, Id DESC";
                _dgvPhonePrice.DataSource    = null;
                _dgvPhonePrice.Rows.Clear();
                _dgvPhonePrice.DataSource    = _phonePriceData;
                _dgvPhonePrice.AllowUserToDeleteRows = true;
                _dgvPhonePrice.AllowUserToAddRows    = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در بارگذاری داده‌ها:\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── دکمه ویرایش ──────────────────────────────────────────
        private void PhonePriceEdit_Click(object? sender, EventArgs e)
        {
            PhonePriceLoadEditRows();

            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.Text      = "حالت ویرایش — تمام اطلاعات قابل تغییر و حذف هستند";
            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.ForeColor  = Color.FromArgb(140, 60, 0);
            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.BackColor  = Color.FromArgb(255, 245, 220);
            if (_btnPhonePriceSubmit != null) _btnPhonePriceSubmit.Visible  = false;
            if (_btnPhonePriceExcel  != null) _btnPhonePriceExcel.Visible   = false;
            if (_btnPhonePriceEdit   != null) _btnPhonePriceEdit.Visible    = false;
            if (_btnPhonePriceSave   != null) _btnPhonePriceSave.Visible    = true;
            if (_btnPhonePriceCancel != null) _btnPhonePriceCancel.Visible  = true;
        }

        // ── دکمه لغو ─────────────────────────────────────────────
        private void PhonePriceCancel_Click(object? sender, EventArgs e)
        {
            _phonePriceData     = null;
            PhonePriceLoadEntryRows();

            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.Text      = "حالت ورود — ردیف‌ها را پر کنید و دکمه ثبت را بزنید";
            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.ForeColor  = Color.FromArgb(0, 120, 60);
            if (_lblPhonePriceMode   != null) _lblPhonePriceMode.BackColor  = Color.FromArgb(230, 252, 238);
            if (_btnPhonePriceSubmit != null) _btnPhonePriceSubmit.Visible  = true;
            if (_btnPhonePriceExcel  != null) _btnPhonePriceExcel.Visible   = true;
            if (_btnPhonePriceEdit   != null) _btnPhonePriceEdit.Visible    = true;
            if (_btnPhonePriceSave   != null) _btnPhonePriceSave.Visible    = false;
            if (_btnPhonePriceCancel != null) _btnPhonePriceCancel.Visible  = false;
        }

        // ── دکمه ثبت (حالت ورود) ─────────────────────────────────
        private void PhonePriceSubmit_Click(object? sender, EventArgs e)
        {
            if (_dgvPhonePrice == null) return;

            _dgvPhonePrice.CommitEdit(DataGridViewDataErrorContexts.Commit);
            _dgvPhonePrice.EndEdit();

            int count = 0;
            try
            {
                foreach (DataGridViewRow row in _dgvPhonePrice.Rows)
                {
                    if (row.IsNewRow) continue;
                    var tarikh           = row.Cells["Tarikh"].Value?.ToString()?.Trim()         ?? "";
                    var namKala          = row.Cells["NamKala"].Value?.ToString()?.Trim()         ?? "";
                    var fiKharid         = row.Cells["FiKharid"].Value?.ToString()?.Trim()        ?? "";
                    var namForoshandeh   = row.Cells["NamForoshandeh"].Value?.ToString()?.Trim()  ?? "";
                    var qimatDolar       = row.Cells["QimatDolar"].Value?.ToString()?.Trim()      ?? "";

                    // ردیف‌هایی که کاملاً خالی هستند رد می‌شوند
                    if (string.IsNullOrEmpty(tarikh) && string.IsNullOrEmpty(namKala) &&
                        string.IsNullOrEmpty(fiKharid) && string.IsNullOrEmpty(namForoshandeh) &&
                        string.IsNullOrEmpty(qimatDolar))
                        continue;

                    DatabaseHelper.InsertPhonePriceRow(tarikh, namKala, fiKharid, namForoshandeh, qimatDolar);
                    count++;
                }

                if (count == 0)
                {
                    MessageBox.Show("هیچ داده‌ای برای ثبت وجود ندارد.",
                        "توجه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show($"{count} ردیف با موفقیت ثبت شد.",
                    "ثبت موفق", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // ریست گرید به 10 ردیف خالی
                PhonePriceLoadEntryRows();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در ثبت:\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── دکمه ذخیره تغییرات (حالت ویرایش) ────────────────────
        private void PhonePriceSave_Click(object? sender, EventArgs e)
        {
            if (_dgvPhonePrice == null || _phonePriceData == null) return;

            try
            {
                _dgvPhonePrice.CommitEdit(DataGridViewDataErrorContexts.Commit);
                _dgvPhonePrice.EndEdit();

                int inserted = 0, updated = 0, deleted = 0;

                foreach (System.Data.DataRow row in _phonePriceData.Rows)
                {
                    switch (row.RowState)
                    {
                        case System.Data.DataRowState.Added:
                            DatabaseHelper.InsertPhonePriceRow(
                                row["Tarikh"]?.ToString()         ?? "",
                                row["NamKala"]?.ToString()        ?? "",
                                row["FiKharid"]?.ToString()       ?? "",
                                row["NamForoshandeh"]?.ToString() ?? "",
                                row["QimatDolar"]?.ToString()     ?? "");
                            inserted++;
                            break;

                        case System.Data.DataRowState.Modified:
                            DatabaseHelper.UpdatePhonePriceRow(
                                Convert.ToInt32(row["Id"]),
                                row["Tarikh"]?.ToString()         ?? "",
                                row["NamKala"]?.ToString()        ?? "",
                                row["FiKharid"]?.ToString()       ?? "",
                                row["NamForoshandeh"]?.ToString() ?? "",
                                row["QimatDolar"]?.ToString()     ?? "");
                            updated++;
                            break;

                        case System.Data.DataRowState.Deleted:
                            var idObj = row["Id", System.Data.DataRowVersion.Original];
                            if (idObj != DBNull.Value)
                                DatabaseHelper.DeletePhonePriceRow(Convert.ToInt32(idObj));
                            deleted++;
                            break;
                    }
                }

                _phonePriceData.AcceptChanges();

                string msg = inserted == 0 && updated == 0 && deleted == 0
                    ? "هیچ تغییری ذخیره نشد."
                    : $"ذخیره موفق:\n" +
                      (inserted > 0 ? $"• {inserted} ردیف جدید\n" : "") +
                      (updated  > 0 ? $"• {updated} ردیف ویرایش شده\n" : "") +
                      (deleted  > 0 ? $"• {deleted} ردیف حذف شده\n" : "");

                MessageBox.Show(msg.TrimEnd(), "نتیجه", MessageBoxButtons.OK, MessageBoxIcon.Information);
                PhonePriceCancel_Click(sender, e);   // بازگشت به حالت ورود
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در ذخیره:\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── Ctrl+C: فقط مقدار سلول فعلی ────────────────────────────
        private static void PhonePriceDgv_KeyDown(object? sender, KeyEventArgs e)
        {
            if (!e.Control || e.KeyCode != Keys.C || sender is not DataGridView dgv) return;
            // وقتی داخل TextBox ویرایش هستیم، کپی عادی TextBox اجرا شود
            if (dgv.IsCurrentCellInEditMode) return;

            string val = dgv.CurrentCell?.Value?.ToString()?.Trim() ?? "";
            if (val.Length > 0)
                Clipboard.SetText(val);
            e.Handled        = true;
            e.SuppressKeyPress = true;
        }

        // ── خواندن تاریخ از سلول اکسل (OADate → شمسی) ─────────────
        private static string ReadExcelDateCell(ClosedXML.Excel.IXLCell cell)
        {
            // اگه سلول نوع DateTime داشت مستقیم بخون
            try
            {
                if (cell.DataType == ClosedXML.Excel.XLDataType.DateTime ||
                    cell.DataType == ClosedXML.Excel.XLDataType.Number)
                {
                    var raw = cell.GetValue<string>().Replace(",", "").Trim();
                    if (double.TryParse(raw, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out double oaDate)
                        && oaDate > 1 && oaDate < 200000)
                    {
                        var dt = DateTime.FromOADate(oaDate);
                        var pc = new System.Globalization.PersianCalendar();
                        return $"{pc.GetYear(dt)}/{pc.GetMonth(dt):D2}/{pc.GetDayOfMonth(dt):D2}";
                    }
                }
            }
            catch { }
            return cell.GetValue<string>();
        }

        // ── هزارگان: ستون‌های فی خرید و قیمت دلار ─────────────────

        private static readonly string[] _moneyColumns = { "FiKharid", "QimatDolar" };

        /// <summary>فرمت‌بندی نمایش: هزارگان برای ستون‌های عددی + تاریخ شمسی برای Tarikh</summary>
        private static void PhonePriceMoney_CellFormatting(object? sender,
            DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || sender is not DataGridView dgv) return;
            string colName = dgv.Columns[e.ColumnIndex].Name;

            // ── هزارگان ───────────────────────────────────────────
            if (Array.IndexOf(_moneyColumns, colName) >= 0)
            {
                string raw = e.Value.ToString()!.Replace(",", "").Trim();
                if (raw.Length == 0) return;
                if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal num))
                {
                    e.Value = num.ToString("N0");
                    e.FormattingApplied = true;
                }
                return;
            }

            // ── تبدیل OADate به تاریخ شمسی ───────────────────────
            if (colName == "Tarikh")
            {
                string val = e.Value.ToString()?.Replace(",", "").Trim() ?? "";
                if (val.Length == 0) return;
                // اگه مقدار یه عدد بود (تاریخ سریال اکسل) به شمسی تبدیل کن
                if (double.TryParse(val, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double oaDate)
                    && oaDate > 1 && oaDate < 200000)
                {
                    try
                    {
                        var dt = DateTime.FromOADate(oaDate);
                        var pc = new System.Globalization.PersianCalendar();
                        e.Value = $"{pc.GetYear(dt)}/{pc.GetMonth(dt):D2}/{pc.GetDayOfMonth(dt):D2}";
                        e.FormattingApplied = true;
                    }
                    catch { /* مقدار غیرمجاز — رها کن */ }
                }
            }
        }

        /// <summary>هنگام باز شدن TextBox ویرایش، TextChanged را وصل کرده و فرمت اولیه اعمال می‌کند</summary>
        private void PhonePriceMoney_EditingControlShowing(object? sender,
            DataGridViewEditingControlShowingEventArgs e)
        {
            if (_dgvPhonePrice == null) return;
            int colIdx = _dgvPhonePrice.CurrentCell?.ColumnIndex ?? -1;
            if (colIdx < 0) return;
            string colName = _dgvPhonePrice.Columns[colIdx].Name;
            if (Array.IndexOf(_moneyColumns, colName) < 0) return;

            if (e.Control is not TextBox tb) return;

            // اول unsubscribe تا از subscription مضاعف جلوگیری شود
            tb.TextChanged -= MoneyTextBox_TextChanged;
            tb.TextChanged += MoneyTextBox_TextChanged;

            // فرمت اولیه (مقدار موجود در سلول)
            FormatMoneyTextBox(tb, selectAll: true);
        }

        private void MoneyTextBox_TextChanged(object? sender, EventArgs e)
        {
            if (_formattingMoney || sender is not TextBox tb) return;
            FormatMoneyTextBox(tb, selectAll: false);
        }

        private void FormatMoneyTextBox(TextBox tb, bool selectAll)
        {
            _formattingMoney = true;
            try
            {
                string raw = tb.Text.Replace(",", "").Trim();
                if (raw.Length == 0) return;
                if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal num))
                {
                    string formatted = num.ToString("N0");
                    if (tb.Text == formatted) return;
                    tb.Text = formatted;
                    if (selectAll)
                        tb.SelectAll();
                    else
                        tb.SelectionStart = formatted.Length; // مکان‌نما آخر متن
                }
            }
            finally
            {
                _formattingMoney = false;
            }
        }

        /// <summary>پس از اتمام ورود، مقدار خام را با هزارگان جایگزین می‌کند</summary>
        private void PhonePriceMoney_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            if (_dgvPhonePrice == null) return;
            string colName = _dgvPhonePrice.Columns[e.ColumnIndex].Name;
            if (Array.IndexOf(_moneyColumns, colName) < 0) return;

            var cell = _dgvPhonePrice.Rows[e.RowIndex].Cells[e.ColumnIndex];
            string raw = cell.Value?.ToString()?.Replace(",", "").Trim() ?? "";
            if (raw.Length == 0) return;
            if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal num))
                cell.Value = num.ToString("N0");
        }

        // ── تاریخ امروز به شمسی ──────────────────────────────────
        private static string TodayPersianDate()
        {
            var pc  = new System.Globalization.PersianCalendar();
            var now = DateTime.Now;
            return $"{pc.GetYear(now)}/{pc.GetMonth(now):D2}/{pc.GetDayOfMonth(now):D2}";
        }

        // ── خروجی اکسل ───────────────────────────────────────────
        private void PhonePriceExportExcel_Click(object? sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog
            {
                Title      = "ذخیره فایل اکسل",
                Filter     = "Excel Files|*.xlsx",
                FileName   = "قیمت_تلفنی_" + TodayPersianDate().Replace("/", "-") + ".xlsx",
                DefaultExt = "xlsx"
            };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                var dt = DatabaseHelper.GetPhonePrices();
                using var wb = new ClosedXML.Excel.XLWorkbook();
                var ws = wb.Worksheets.Add("قیمت تلفنی");

                ws.Cell(1, 1).Value = "تاریخ";
                ws.Cell(1, 2).Value = "نام کالا";
                ws.Cell(1, 3).Value = "فی خرید";
                ws.Cell(1, 4).Value = "نام فروشنده";
                ws.Cell(1, 5).Value = "قیمت دلار";

                var hdr = ws.Range(1, 1, 1, 5);
                hdr.Style.Font.Bold = true;
                hdr.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightBlue;

                int r = 2;
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    ws.Cell(r, 1).Value = row["Tarikh"]?.ToString()         ?? "";
                    ws.Cell(r, 2).Value = row["NamKala"]?.ToString()        ?? "";
                    ws.Cell(r, 3).Value = row["FiKharid"]?.ToString()       ?? "";
                    ws.Cell(r, 4).Value = row["NamForoshandeh"]?.ToString() ?? "";
                    ws.Cell(r, 5).Value = row["QimatDolar"]?.ToString()     ?? "";
                    r++;
                }
                ws.Columns().AdjustToContents();
                wb.SaveAs(sfd.FileName);

                MessageBox.Show($"{dt.Rows.Count} ردیف با موفقیت صادر شد.",
                    "خروجی اکسل", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در صادر کردن:\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── واردات از اکسل ───────────────────────────────────────
        private void PhonePriceImportExcel_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Title  = "انتخاب فایل اکسل",
                Filter = "Excel Files|*.xlsx;*.xls"
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            try
            {
                using var wb = new ClosedXML.Excel.XLWorkbook(ofd.FileName);
                var ws = wb.Worksheet(1);

                // ردیف اول هدر فرض می‌شود؛ از ردیف دوم می‌خوانیم
                var rows = ws.RangeUsed()?.Rows().Skip(1).ToList();
                if (rows == null || rows.Count == 0)
                {
                    MessageBox.Show("فایل خالی است یا فرمت مناسب ندارد.",
                        "توجه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int count = 0;
                foreach (var row in rows)
                {
                    var tarikh         = ReadExcelDateCell(row.Cell(1));
                    var namKala        = row.Cell(2).GetValue<string>();
                    var fiKharid       = row.Cell(3).GetValue<string>();
                    var namForoshandeh = row.Cell(4).GetValue<string>();
                    var qimatDolar     = row.Cell(5).GetValue<string>();

                    if (string.IsNullOrWhiteSpace(tarikh) &&
                        string.IsNullOrWhiteSpace(namKala) &&
                        string.IsNullOrWhiteSpace(fiKharid) &&
                        string.IsNullOrWhiteSpace(namForoshandeh) &&
                        string.IsNullOrWhiteSpace(qimatDolar))
                        continue;

                    DatabaseHelper.InsertPhonePriceRow(
                        tarikh, namKala, fiKharid, namForoshandeh, qimatDolar);
                    count++;
                }

                MessageBox.Show($"{count} ردیف از اکسل وارد شد.",
                    "ورود داده", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطا در وارد کردن:\n" + ex.Message,
                    "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
