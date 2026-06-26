namespace AnbarManager
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            // ── اعلان کنترل‌ها ───────────────────────────────────
            pnlSidebar        = new System.Windows.Forms.Panel();
            lblAppTitle       = new System.Windows.Forms.Label();
            lblSepLine        = new System.Windows.Forms.Label();
            btnNavHome        = new System.Windows.Forms.Button();
            btnNavSearch      = new System.Windows.Forms.Button();
            btnNavUpdate      = new System.Windows.Forms.Button();
            btnNavSettings    = new System.Windows.Forms.Button();
            btnToggleSidebar  = new System.Windows.Forms.Button();

            btnNavPhonePrice = new System.Windows.Forms.Button();
            pnlPhonePrice    = new System.Windows.Forms.Panel();

            btnNavCalc    = new System.Windows.Forms.Button();
            pnlCalc       = new System.Windows.Forms.Panel();

            btnNavGardesh = new System.Windows.Forms.Button();
            pnlGardesh    = new System.Windows.Forms.Panel();

            btnNavMoayan = new System.Windows.Forms.Button();
            pnlMoayan    = new System.Windows.Forms.Panel();

            btnNavNiaz   = new System.Windows.Forms.Button();
            pnlNiazAnbar = new System.Windows.Forms.Panel();

            pnlHome         = new System.Windows.Forms.Panel();
            pnlSettings     = new System.Windows.Forms.Panel();
            pnlSearch       = new System.Windows.Forms.Panel();
            pnlHistoryArea  = new System.Windows.Forms.Panel();
            txtSearch        = new System.Windows.Forms.TextBox();
            splitSearch      = new System.Windows.Forms.SplitContainer();
            dgvSearch        = new System.Windows.Forms.DataGridView();
            lblSearchCount   = new System.Windows.Forms.Label();
            dgvPriceSearch   = new System.Windows.Forms.DataGridView();
            lblPriceCount    = new System.Windows.Forms.Label();
            pnlUpdate        = new System.Windows.Forms.Panel();
            splitUpdateMain  = new System.Windows.Forms.SplitContainer();
            splitUpdateSub   = new System.Windows.Forms.SplitContainer();
            txtLastYearFolder       = new System.Windows.Forms.TextBox();
            btnSelectLastYearFolder = new System.Windows.Forms.Button();
            btnUpdateLastYear       = new System.Windows.Forms.Button();
            lvwLastYearStatus       = new System.Windows.Forms.ListView();

            // صفحه به‌روزرسانی — طرف راست (import)
            txtFolder       = new System.Windows.Forms.TextBox();
            btnSelectFolder = new System.Windows.Forms.Button();
            btnStartImport  = new System.Windows.Forms.Button();
            btnCancel       = new System.Windows.Forms.Button();
            lvwStatus            = new System.Windows.Forms.ListView();
            lvwPriceSources      = new System.Windows.Forms.ListView();
            lblGlobalStatus      = new System.Windows.Forms.Label();
            txtPriceFolder       = new System.Windows.Forms.TextBox();
            btnSelectPriceFolder = new System.Windows.Forms.Button();
            btnUpdatePrices      = new System.Windows.Forms.Button();
            btnPriceHistory      = new System.Windows.Forms.Button();

            // صفحه به‌روزرسانی — طرف چپ (تنظیمات)
            cmbTable        = new System.Windows.Forms.ComboBox();
            txtExcelFile    = new System.Windows.Forms.TextBox();
            dgvColumns      = new System.Windows.Forms.DataGridView();
            btnSaveSettings = new System.Windows.Forms.Button();
            btnAddColumn    = new System.Windows.Forms.Button();
            btnRemoveColumn = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ══════════════════════════════════════════════════════
            //  فرم
            // ══════════════════════════════════════════════════════
            this.Text          = "مدیریت انبار";
            this.Size          = new System.Drawing.Size(1100, 820);
            this.MinimumSize   = new System.Drawing.Size(860, 680);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.RightToLeft   = System.Windows.Forms.RightToLeft.Yes;
            this.Font          = new System.Drawing.Font("Tahoma", 10f);
            this.BackColor     = System.Drawing.Color.WhiteSmoke;
            this.Load         += new System.EventHandler(this.MainForm_Load);

            // ══════════════════════════════════════════════════════
            //  سایدبار (راست)
            // ══════════════════════════════════════════════════════
            pnlSidebar.Dock      = System.Windows.Forms.DockStyle.Right;
            pnlSidebar.Width     = 150;
            pnlSidebar.BackColor = System.Drawing.Color.FromArgb(26, 42, 74);

            lblAppTitle.Text      = "مدیریت انبار";
            lblAppTitle.Font      = new System.Drawing.Font("Tahoma", 13f, System.Drawing.FontStyle.Bold);
            lblAppTitle.ForeColor = System.Drawing.Color.White;
            lblAppTitle.Dock      = System.Windows.Forms.DockStyle.Top;
            lblAppTitle.Height    = 64;
            lblAppTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            lblSepLine.Height    = 1;
            lblSepLine.Dock      = System.Windows.Forms.DockStyle.Top;
            lblSepLine.BackColor = System.Drawing.Color.FromArgb(55, 75, 115);

            Nav(btnNavHome,       "🏠   صفحه اصلی",    btnNavHome_Click);
            Nav(btnNavSearch,     "🔍   جستجوی کالا",  btnNavSearch_Click);
            Nav(btnNavUpdate,     "🔄   به‌روزرسانی",   btnNavUpdate_Click);
            Nav(btnNavPhonePrice, "📞   قیمت تلفنی",   btnNavPhonePrice_Click);
            Nav(btnNavCalc,       "🧮   ماشین حساب",   btnNavCalc_Click);
            Nav(btnNavGardesh,    "🔄   گردش کالا",     btnNavGardesh_Click);
            Nav(btnNavMoayan,     "👤   معین اشخاص",    btnNavMoayan_Click);
            Nav(btnNavNiaz,       "📦   نیاز انبار",     btnNavNiaz_Click);
            Nav(btnNavSettings,   "⚙    تنظیمات",       btnNavSettings_Click);

            // دکمه تاگل جمع/باز کردن ساید بار
            btnToggleSidebar.Text      = "▶";
            btnToggleSidebar.Dock      = System.Windows.Forms.DockStyle.Top;
            btnToggleSidebar.Height    = 32;
            btnToggleSidebar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnToggleSidebar.FlatAppearance.BorderSize = 0;
            btnToggleSidebar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(55, 75, 115);
            btnToggleSidebar.BackColor = System.Drawing.Color.FromArgb(18, 30, 58);
            btnToggleSidebar.ForeColor = System.Drawing.Color.FromArgb(130, 165, 210);
            btnToggleSidebar.Font      = new System.Drawing.Font("Tahoma", 11f);
            btnToggleSidebar.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            btnToggleSidebar.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnToggleSidebar.Click    += new System.EventHandler(this.btnToggleSidebar_Click);

            // ترتیب معکوس = آخری بالا (DockStyle.Top: آخرین = بالاترین)
            pnlSidebar.Controls.Add(btnNavSettings);
            pnlSidebar.Controls.Add(btnNavNiaz);
            pnlSidebar.Controls.Add(btnNavMoayan);
            pnlSidebar.Controls.Add(btnNavGardesh);
            pnlSidebar.Controls.Add(btnNavCalc);
            pnlSidebar.Controls.Add(btnNavPhonePrice);
            pnlSidebar.Controls.Add(btnNavUpdate);
            pnlSidebar.Controls.Add(btnNavSearch);
            pnlSidebar.Controls.Add(btnNavHome);
            pnlSidebar.Controls.Add(lblSepLine);
            pnlSidebar.Controls.Add(lblAppTitle);
            pnlSidebar.Controls.Add(btnToggleSidebar); // آخرین = بالاترین

            // ══════════════════════════════════════════════════════
            //  صفحه اصلی (placeholder)
            // ══════════════════════════════════════════════════════
            pnlHome.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlHome.Visible = false;
            pnlHome.Controls.Add(new System.Windows.Forms.Label
            {
                Text = "صفحه اصلی\n(به زودی)", Dock = System.Windows.Forms.DockStyle.Fill,
                Font = new System.Drawing.Font("Tahoma", 20f),
                ForeColor = System.Drawing.Color.LightGray,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });

            // ══════════════════════════════════════════════════════
            //  صفحه قیمت تلفنی (محتوا در کد ساخته می‌شود)
            // ══════════════════════════════════════════════════════
            pnlPhonePrice.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlPhonePrice.Visible = false;

            // ══════════════════════════════════════════════════════
            //  صفحه تنظیمات (محتوا در کد ساخته می‌شود)
            // ══════════════════════════════════════════════════════
            pnlSettings.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlSettings.Visible = false;

            // ══════════════════════════════════════════════════════
            //  صفحه جستجو
            // ══════════════════════════════════════════════════════
            pnlSearch.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlSearch.Visible = false;
            pnlSearch.Padding = new System.Windows.Forms.Padding(18, 14, 18, 10);

            // عنوان صفحه (حذف شد تا جای بیشتری برای گریدها باشد)
            var lblSearchTitle = new System.Windows.Forms.Label
            {
                Visible   = false,
                Text      = "🔍  جستجوی کالا",
                Font      = new System.Drawing.Font("Tahoma", 14f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(26, 42, 74),
                Dock      = System.Windows.Forms.DockStyle.Top,
                Height    = 0,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            // کادر جستجو (مشترک برای هر دو گرید)
            var pnlSearchBar = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 48 };

            txtSearch.Dock            = System.Windows.Forms.DockStyle.Fill;
            txtSearch.Font            = new System.Drawing.Font("Tahoma", 12f);
            txtSearch.BackColor       = System.Drawing.Color.White;
            txtSearch.BorderStyle     = System.Windows.Forms.BorderStyle.FixedSingle;
            txtSearch.PlaceholderText = "نام کالا یا کد کالا را بنویسید...";
            txtSearch.Margin          = new System.Windows.Forms.Padding(0, 6, 0, 6);
            txtSearch.TextChanged    += new System.EventHandler(this.txtSearch_TextChanged);
            pnlSearchBar.Controls.Add(txtSearch);

            // ── SplitContainer: موجودی انبار (Panel1=راست RTL) | لیست قیمت (Panel2=چپ RTL) ──
            // الگوی صحیح ISupportInitialize برای جلوگیری از SplitterDistance exception
            splitSearch = new System.Windows.Forms.SplitContainer();
            ((System.ComponentModel.ISupportInitialize)splitSearch).BeginInit();
            splitSearch.Panel1.SuspendLayout();
            splitSearch.Panel2.SuspendLayout();
            splitSearch.SuspendLayout();

            splitSearch.Dock            = System.Windows.Forms.DockStyle.Fill;
            splitSearch.Orientation     = System.Windows.Forms.Orientation.Vertical;
            splitSearch.SplitterWidth   = 5;
            splitSearch.BackColor       = System.Drawing.Color.FromArgb(200, 210, 230);
            // Size و SplitterDistance باید قبل از Panel1MinSize/Panel2MinSize تنظیم شوند
            // تا EndInit validation پاس کند (Width=0 باعث crash می‌شود)
            splitSearch.Size            = new System.Drawing.Size(800, 400);
            splitSearch.SplitterDistance = 397;
            splitSearch.Panel1MinSize   = 150;
            splitSearch.Panel2MinSize   = 150;

            // ─── محتوای Panel1 (موجودی انبار) ────────────────────
            lblAnbarHdr = new System.Windows.Forms.Label
            {
                Visible   = false,
                Height    = 0,
                Dock      = System.Windows.Forms.DockStyle.Top,
            };

            lblSearchCount.Dock      = System.Windows.Forms.DockStyle.Top;
            lblSearchCount.Height    = 22;
            lblSearchCount.Text      = "";
            lblSearchCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            lblSearchCount.Font      = new System.Drawing.Font("Tahoma", 9f);
            lblSearchCount.ForeColor = System.Drawing.Color.Gray;
            lblSearchCount.Padding   = new System.Windows.Forms.Padding(0, 0, 4, 0);

            dgvSearch.Dock                   = System.Windows.Forms.DockStyle.Fill;
            dgvSearch.AllowUserToAddRows     = false;
            dgvSearch.AllowUserToDeleteRows  = false;
            dgvSearch.ReadOnly               = true;
            dgvSearch.RowHeadersVisible      = false;
            dgvSearch.SelectionMode          = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            dgvSearch.AutoGenerateColumns    = false;
            dgvSearch.Font                   = new System.Drawing.Font("Tahoma", 10.5f);
            dgvSearch.ColumnHeadersHeight    = 36;
            dgvSearch.RowTemplate.Height     = 32;
            dgvSearch.RightToLeft            = System.Windows.Forms.RightToLeft.Yes;
            dgvSearch.BackgroundColor        = System.Drawing.Color.White;
            dgvSearch.BorderStyle            = System.Windows.Forms.BorderStyle.None;
            dgvSearch.GridColor              = System.Drawing.Color.FromArgb(220, 225, 235);
            dgvSearch.MultiSelect            = false;
            dgvSearch.ShowCellToolTips       = false;
            dgvSearch.ColumnHeadersDefaultCellStyle.Font =
                new System.Drawing.Font("Tahoma", 10.5f, System.Drawing.FontStyle.Bold);
            dgvSearch.ColumnHeadersDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(230, 236, 248);
            dgvSearch.ColumnHeadersDefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvSearch.DefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvSearch.DefaultCellStyle.SelectionBackColor =
                System.Drawing.Color.FromArgb(180, 210, 250);
            dgvSearch.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.Black;
            dgvSearch.AlternatingRowsDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(245, 248, 255);

            splitSearch.Panel1.Controls.Add(dgvSearch);       // Fill — اول
            splitSearch.Panel1.Controls.Add(lblSearchCount);  // Top
            splitSearch.Panel1.Controls.Add(lblAnbarHdr);     // Top — بالاترین

            // ─── محتوای Panel2 (لیست قیمت) ───────────────────────
            lblPriceHdr = new System.Windows.Forms.Label
            {
                Visible   = false,
                Height    = 0,
                Dock      = System.Windows.Forms.DockStyle.Top,
            };

            lblPriceCount.Dock      = System.Windows.Forms.DockStyle.Top;
            lblPriceCount.Height    = 22;
            lblPriceCount.Text      = "";
            lblPriceCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            lblPriceCount.Font      = new System.Drawing.Font("Tahoma", 9f);
            lblPriceCount.ForeColor = System.Drawing.Color.Gray;
            lblPriceCount.Padding   = new System.Windows.Forms.Padding(0, 0, 4, 0);

            dgvPriceSearch.Dock                   = System.Windows.Forms.DockStyle.Fill;
            dgvPriceSearch.AllowUserToAddRows     = false;
            dgvPriceSearch.AllowUserToDeleteRows  = false;
            dgvPriceSearch.ReadOnly               = true;
            dgvPriceSearch.RowHeadersVisible      = false;
            dgvPriceSearch.SelectionMode          = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            dgvPriceSearch.AutoGenerateColumns    = false;
            dgvPriceSearch.Font                   = new System.Drawing.Font("Tahoma", 10.5f);
            dgvPriceSearch.ColumnHeadersHeight    = 36;
            dgvPriceSearch.RowTemplate.Height     = 32;
            dgvPriceSearch.RightToLeft            = System.Windows.Forms.RightToLeft.Yes;
            dgvPriceSearch.BackgroundColor        = System.Drawing.Color.White;
            dgvPriceSearch.BorderStyle            = System.Windows.Forms.BorderStyle.None;
            dgvPriceSearch.GridColor              = System.Drawing.Color.FromArgb(220, 225, 235);
            dgvPriceSearch.MultiSelect            = false;
            dgvPriceSearch.ShowCellToolTips       = false;
            dgvPriceSearch.ColumnHeadersDefaultCellStyle.Font =
                new System.Drawing.Font("Tahoma", 10.5f, System.Drawing.FontStyle.Bold);
            dgvPriceSearch.ColumnHeadersDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(210, 248, 228);
            dgvPriceSearch.ColumnHeadersDefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvPriceSearch.DefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvPriceSearch.DefaultCellStyle.SelectionBackColor =
                System.Drawing.Color.FromArgb(180, 210, 250);
            dgvPriceSearch.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.Black;
            dgvPriceSearch.AlternatingRowsDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(242, 255, 248);

            splitSearch.Panel2.Controls.Add(dgvPriceSearch);  // Fill — اول
            splitSearch.Panel2.Controls.Add(lblPriceCount);   // Top
            splitSearch.Panel2.Controls.Add(lblPriceHdr);     // Top — بالاترین

            // پایان init
            splitSearch.Panel1.ResumeLayout(false);
            splitSearch.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitSearch).EndInit();
            splitSearch.ResumeLayout(false);

            // ── پنل تاریخچه کالا (پایین صفحه جستجو) ─────────────────
            // محتوا به‌صورت برنامه‌نویسی در BuildHistoryPanels() ساخته می‌شود
            pnlHistoryArea.Dock      = System.Windows.Forms.DockStyle.Bottom;
            pnlHistoryArea.Height    = 0;       // پنهان — با کلیک روی ردیف نمایش می‌یابد
            pnlHistoryArea.Visible   = false;
            pnlHistoryArea.BackColor = System.Drawing.Color.FromArgb(245, 247, 252);

            // ترتیب افزودن به pnlSearch
            pnlSearch.Controls.Add(pnlHistoryArea);   // Bottom — اول
            pnlSearch.Controls.Add(splitSearch);       // Fill
            pnlSearch.Controls.Add(pnlSearchBar);     // Top
            pnlSearch.Controls.Add(lblSearchTitle);   // Top — بالاترین

            // ══════════════════════════════════════════════════════
            //  صفحه به‌روزرسانی
            // ══════════════════════════════════════════════════════
            pnlUpdate.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlUpdate.Visible = false;

            // ── پنل چپ: تنظیمات ───────────────────────────────
            var pnlSettingsSide = new System.Windows.Forms.Panel
            {
                Dock      = System.Windows.Forms.DockStyle.Left,
                Width     = 355,
                BackColor = System.Drawing.Color.FromArgb(245, 247, 252),
                Padding   = new System.Windows.Forms.Padding(10, 10, 10, 8)
            };

            // عنوان تنظیمات
            var lblSettingsTitle = new System.Windows.Forms.Label
            {
                Text      = "⚙  تنظیمات جداول",
                Font      = new System.Drawing.Font("Tahoma", 12f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(26, 42, 74),
                Dock      = System.Windows.Forms.DockStyle.Top,
                Height    = 40,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            // انتخاب جدول
            var pnlComboRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 38 };
            var lblTable = new System.Windows.Forms.Label
            {
                Text = "جدول:", Dock = System.Windows.Forms.DockStyle.Right,
                Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };
            cmbTable.Dock          = System.Windows.Forms.DockStyle.Fill;
            cmbTable.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbTable.Font          = new System.Drawing.Font("Tahoma", 10f);
            cmbTable.Margin        = new System.Windows.Forms.Padding(0, 6, 0, 6);
            cmbTable.SelectedIndexChanged += new System.EventHandler(this.cmbTable_SelectedIndexChanged);
            pnlComboRow.Controls.Add(cmbTable);
            pnlComboRow.Controls.Add(lblTable);

            // نام فایل اکسل
            var pnlFileRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 38 };
            var lblFile = new System.Windows.Forms.Label
            {
                Text = "فایل:", Dock = System.Windows.Forms.DockStyle.Right,
                Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };
            txtExcelFile.Dock      = System.Windows.Forms.DockStyle.Fill;
            txtExcelFile.Font      = new System.Drawing.Font("Tahoma", 10f);
            txtExcelFile.BackColor = System.Drawing.Color.White;
            pnlFileRow.Controls.Add(txtExcelFile);
            pnlFileRow.Controls.Add(lblFile);

            // عنوان گرید ستون‌ها
            var lblColsHeader = new System.Windows.Forms.Label
            {
                Text      = "ستون‌های جدول:",
                Dock      = System.Windows.Forms.DockStyle.Top,
                Height    = 24,
                Font      = new System.Drawing.Font("Tahoma", 9f),
                ForeColor = System.Drawing.Color.Gray,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            // DataGridView ستون‌ها
            dgvColumns.Dock                    = System.Windows.Forms.DockStyle.Fill;
            dgvColumns.AllowUserToAddRows      = true;
            dgvColumns.AllowUserToDeleteRows   = false;
            dgvColumns.RowHeadersVisible       = false;
            dgvColumns.SelectionMode           = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            dgvColumns.EditMode                = System.Windows.Forms.DataGridViewEditMode.EditOnEnter;
            dgvColumns.ReadOnly                = false;
            dgvColumns.Font                    = new System.Drawing.Font("Tahoma", 9.5f);
            dgvColumns.ColumnHeadersHeight     = 32;
            dgvColumns.RowTemplate.Height      = 30;
            dgvColumns.RightToLeft             = System.Windows.Forms.RightToLeft.Yes;
            dgvColumns.BackgroundColor         = System.Drawing.Color.White;
            dgvColumns.BorderStyle             = System.Windows.Forms.BorderStyle.None;
            dgvColumns.GridColor               = System.Drawing.Color.FromArgb(220, 225, 235);
            dgvColumns.AutoSizeColumnsMode     = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            dgvColumns.ColumnHeadersDefaultCellStyle.Font =
                new System.Drawing.Font("Tahoma", 9.5f, System.Drawing.FontStyle.Bold);
            dgvColumns.ColumnHeadersDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(230, 236, 248);
            dgvColumns.ColumnHeadersDefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvColumns.DefaultCellStyle.Alignment =
                System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dgvColumns.DefaultCellStyle.SelectionBackColor =
                System.Drawing.Color.FromArgb(180, 210, 250);
            dgvColumns.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.Black;

            var colDb = new System.Windows.Forms.DataGridViewTextBoxColumn
            { HeaderText = "ستون دیتابیس", ReadOnly = false, FillWeight = 30 };
            var colExcel = new System.Windows.Forms.DataGridViewTextBoxColumn
            { HeaderText = "هدر اکسل", ReadOnly = false, FillWeight = 30 };
            var colType = new System.Windows.Forms.DataGridViewComboBoxColumn
            {
                HeaderText = "نوع", FillWeight = 20, ReadOnly = false,
                DataSource = new[] { "Text", "Decimal" }
            };
            var colKey = new System.Windows.Forms.DataGridViewCheckBoxColumn
            { HeaderText = "کلید", FillWeight = 20 };

            dgvColumns.Columns.Add(colDb);
            dgvColumns.Columns.Add(colExcel);
            dgvColumns.Columns.Add(colType);
            dgvColumns.Columns.Add(colKey);

            // دکمه‌های پایین تنظیمات
            var pnlColBtns = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Bottom, Height = 44 };

            btnAddColumn.Text      = "+ ستون";
            btnAddColumn.Bounds    = new System.Drawing.Rectangle(0, 6, 80, 32);
            btnAddColumn.Font      = new System.Drawing.Font("Tahoma", 9f);
            btnAddColumn.BackColor = System.Drawing.Color.FromArgb(26, 90, 160);
            btnAddColumn.ForeColor = System.Drawing.Color.White;
            btnAddColumn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnAddColumn.FlatAppearance.BorderSize = 0;
            btnAddColumn.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnAddColumn.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                     System.Windows.Forms.AnchorStyles.Left;
            btnAddColumn.Click    += new System.EventHandler(this.btnAddColumn_Click);

            btnRemoveColumn.Text      = "- حذف";
            btnRemoveColumn.Bounds    = new System.Drawing.Rectangle(86, 6, 80, 32);
            btnRemoveColumn.Font      = new System.Drawing.Font("Tahoma", 9f);
            btnRemoveColumn.BackColor = System.Drawing.Color.FromArgb(160, 50, 50);
            btnRemoveColumn.ForeColor = System.Drawing.Color.White;
            btnRemoveColumn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnRemoveColumn.FlatAppearance.BorderSize = 0;
            btnRemoveColumn.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnRemoveColumn.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                        System.Windows.Forms.AnchorStyles.Left;
            btnRemoveColumn.Click    += new System.EventHandler(this.btnRemoveColumn_Click);

            btnSaveSettings.Text      = "💾 ذخیره";
            btnSaveSettings.Bounds    = new System.Drawing.Rectangle(172, 6, 158, 32);
            btnSaveSettings.Font      = new System.Drawing.Font("Tahoma", 9.5f, System.Drawing.FontStyle.Bold);
            btnSaveSettings.BackColor = System.Drawing.Color.FromArgb(0, 140, 70);
            btnSaveSettings.ForeColor = System.Drawing.Color.White;
            btnSaveSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnSaveSettings.FlatAppearance.BorderSize = 0;
            btnSaveSettings.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnSaveSettings.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                        System.Windows.Forms.AnchorStyles.Left;
            btnSaveSettings.Click    += new System.EventHandler(this.btnSaveSettings_Click);

            pnlColBtns.Controls.Add(btnAddColumn);
            pnlColBtns.Controls.Add(btnRemoveColumn);
            pnlColBtns.Controls.Add(btnSaveSettings);

            // ترتیب افزودن به پنل تنظیمات (Top از آخر به اول، Fill اول)
            pnlSettingsSide.Controls.Add(dgvColumns);        // Fill — اول
            pnlSettingsSide.Controls.Add(pnlColBtns);        // Bottom
            pnlSettingsSide.Controls.Add(lblColsHeader);     // Top — آخرین Top = پایین‌ترین
            pnlSettingsSide.Controls.Add(pnlFileRow);        // Top
            pnlSettingsSide.Controls.Add(pnlComboRow);       // Top
            pnlSettingsSide.Controls.Add(lblSettingsTitle);  // Top — اول = بالاترین

            // ── خط جداکننده عمودی ──────────────────────────────
            var lblDivider = new System.Windows.Forms.Label
            {
                Dock      = System.Windows.Forms.DockStyle.Left,
                Width     = 1,
                BackColor = System.Drawing.Color.FromArgb(210, 215, 230)
            };

            // ── پنل راست: import ───────────────────────────────
            var pnlImportSide = new System.Windows.Forms.Panel
            {
                Dock    = System.Windows.Forms.DockStyle.Fill,
                Padding = new System.Windows.Forms.Padding(18, 14, 18, 10)
            };

            // عنوان
            var lblUT = new System.Windows.Forms.Label
            {
                Text      = "به‌روزرسانی پایگاه داده",
                Font      = new System.Drawing.Font("Tahoma", 14f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(26, 42, 74),
                Dock      = System.Windows.Forms.DockStyle.Top,
                Height    = 44,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            // ردیف انتخاب پوشه
            var pnlFolderRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 46 };

            var tlp = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 3, RowCount = 1
            };
            tlp.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 120));
            tlp.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100));
            tlp.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 110));

            btnSelectFolder.Text      = "انتخاب پوشه";
            btnSelectFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            btnSelectFolder.Margin    = new System.Windows.Forms.Padding(0, 6, 4, 6);
            btnSelectFolder.BackColor = System.Drawing.Color.FromArgb(26, 42, 74);
            btnSelectFolder.ForeColor = System.Drawing.Color.White;
            btnSelectFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnSelectFolder.FlatAppearance.BorderSize = 0;
            btnSelectFolder.Click    += new System.EventHandler(this.btnSelectFolder_Click);

            txtFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            txtFolder.ReadOnly  = true;
            txtFolder.BackColor = System.Drawing.Color.White;
            txtFolder.Margin    = new System.Windows.Forms.Padding(0, 6, 4, 6);
            txtFolder.Font      = new System.Drawing.Font("Tahoma", 9.5f);

            var lblFL = new System.Windows.Forms.Label
            {
                Text = "پوشه فایل‌ها:", Dock = System.Windows.Forms.DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                Margin = new System.Windows.Forms.Padding(0, 0, 6, 0)
            };

            tlp.Controls.Add(lblFL,           0, 0);
            tlp.Controls.Add(txtFolder,        1, 0);
            tlp.Controls.Add(btnSelectFolder,  2, 0);
            pnlFolderRow.Controls.Add(tlp);

            // ردیف دکمه‌های import
            var pnlBtnRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 50 };

            btnStartImport.Text      = "▶   شروع به‌روزرسانی";
            btnStartImport.Bounds    = new System.Drawing.Rectangle(130, 8, 220, 36);
            btnStartImport.Font      = new System.Drawing.Font("Tahoma", 11f, System.Drawing.FontStyle.Bold);
            btnStartImport.BackColor = System.Drawing.Color.FromArgb(0, 140, 70);
            btnStartImport.ForeColor = System.Drawing.Color.White;
            btnStartImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnStartImport.FlatAppearance.BorderSize = 0;
            btnStartImport.Enabled   = false;
            btnStartImport.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                       System.Windows.Forms.AnchorStyles.Left;
            btnStartImport.Click    += new System.EventHandler(this.btnStartImport_Click);

            btnCancel.Text      = "■  لغو";
            btnCancel.Bounds    = new System.Drawing.Rectangle(12, 8, 110, 36);
            btnCancel.BackColor = System.Drawing.Color.FromArgb(180, 50, 50);
            btnCancel.ForeColor = System.Drawing.Color.White;
            btnCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Visible   = false;
            btnCancel.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                   System.Windows.Forms.AnchorStyles.Left;
            btnCancel.Click    += new System.EventHandler(this.btnCancel_Click);

            pnlBtnRow.Controls.Add(btnStartImport);
            pnlBtnRow.Controls.Add(btnCancel);

            // وضعیت کلی
            lblGlobalStatus.Dock      = System.Windows.Forms.DockStyle.Top;
            lblGlobalStatus.Height    = 26;
            lblGlobalStatus.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            lblGlobalStatus.Font      = new System.Drawing.Font("Tahoma", 9.5f, System.Drawing.FontStyle.Bold);

            // ListView وضعیت (جداول اصلی)
            lvwStatus.Dock              = System.Windows.Forms.DockStyle.Fill;
            lvwStatus.View              = System.Windows.Forms.View.Details;
            lvwStatus.FullRowSelect     = true;
            lvwStatus.GridLines         = true;
            lvwStatus.ShowItemToolTips  = true;
            lvwStatus.Font              = new System.Drawing.Font("Tahoma", 10f);
            lvwStatus.HeaderStyle       = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            lvwStatus.RightToLeftLayout = true;
            lvwStatus.Columns.Add("جدول",   160);
            lvwStatus.Columns.Add("وضعیت",  190);
            lvwStatus.Columns.Add("کل",      75);
            lvwStatus.Columns.Add("جدید",    75);
            lvwStatus.Columns.Add("تکراری",  75);

            // ── بخش لیست قیمت ─────────────────────────────────────
            var pnlListPriceSection = new System.Windows.Forms.Panel
            {
                Dock      = System.Windows.Forms.DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(248, 250, 255)
            };

            lvwPriceSources.Dock              = System.Windows.Forms.DockStyle.Fill;
            lvwPriceSources.View              = System.Windows.Forms.View.Details;
            lvwPriceSources.CheckBoxes        = true;
            lvwPriceSources.LabelEdit         = true;
            lvwPriceSources.FullRowSelect     = true;
            lvwPriceSources.ShowItemToolTips  = true;
            lvwPriceSources.Font              = new System.Drawing.Font("Tahoma", 9.5f);
            lvwPriceSources.HeaderStyle       = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            lvwPriceSources.RightToLeftLayout = true;
            lvwPriceSources.BackColor         = System.Drawing.Color.White;
            lvwPriceSources.Columns.Add("منبع",   185);
            lvwPriceSources.Columns.Add("وضعیت", 170);
            lvwPriceSources.AfterLabelEdit += new System.Windows.Forms.LabelEditEventHandler(
                this.lvwPriceSources_AfterLabelEdit);

            // ردیف انتخاب پوشه برای لیست قیمت
            var pnlLPFolderRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 36 };

            var tlpLP = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 3, RowCount = 1
            };
            tlpLP.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 50));
            tlpLP.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100));
            tlpLP.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 90));

            var lblLPFolderLbl = new System.Windows.Forms.Label
            {
                Text      = "پوشه:",
                Dock      = System.Windows.Forms.DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                Margin    = new System.Windows.Forms.Padding(0, 0, 4, 0),
                Font      = new System.Drawing.Font("Tahoma", 9f)
            };

            txtPriceFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            txtPriceFolder.ReadOnly  = true;
            txtPriceFolder.BackColor = System.Drawing.Color.White;
            txtPriceFolder.Margin    = new System.Windows.Forms.Padding(0, 5, 4, 5);
            txtPriceFolder.Font      = new System.Drawing.Font("Tahoma", 9f);

            btnSelectPriceFolder.Text      = "انتخاب";
            btnSelectPriceFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            btnSelectPriceFolder.Margin    = new System.Windows.Forms.Padding(0, 5, 0, 5);
            btnSelectPriceFolder.BackColor = System.Drawing.Color.FromArgb(26, 42, 74);
            btnSelectPriceFolder.ForeColor = System.Drawing.Color.White;
            btnSelectPriceFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnSelectPriceFolder.FlatAppearance.BorderSize = 0;
            btnSelectPriceFolder.Font      = new System.Drawing.Font("Tahoma", 9f);
            btnSelectPriceFolder.Click    += new System.EventHandler(this.btnSelectPriceFolder_Click);

            tlpLP.Controls.Add(lblLPFolderLbl,       0, 0);
            tlpLP.Controls.Add(txtPriceFolder,       1, 0);
            tlpLP.Controls.Add(btnSelectPriceFolder, 2, 0);
            pnlLPFolderRow.Controls.Add(tlpLP);

            // ردیف دکمه بروزرسانی لیست قیمت
            var pnlLPBtnRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 40 };

            btnUpdatePrices.Text      = "▶  بروزرسانی لیست قیمت";
            btnUpdatePrices.Bounds    = new System.Drawing.Rectangle(6, 4, 230, 32);
            btnUpdatePrices.Font      = new System.Drawing.Font("Tahoma", 10f, System.Drawing.FontStyle.Bold);
            btnUpdatePrices.BackColor = System.Drawing.Color.FromArgb(0, 130, 80);
            btnUpdatePrices.ForeColor = System.Drawing.Color.White;
            btnUpdatePrices.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnUpdatePrices.FlatAppearance.BorderSize = 0;
            btnUpdatePrices.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnUpdatePrices.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                        System.Windows.Forms.AnchorStyles.Left;
            btnUpdatePrices.Click    += new System.EventHandler(this.btnUpdatePrices_Click);

            btnPriceHistory.Text      = "📋 تاریخچه";
            btnPriceHistory.Bounds    = new System.Drawing.Rectangle(242, 4, 110, 32);
            btnPriceHistory.Font      = new System.Drawing.Font("Tahoma", 9.5f);
            btnPriceHistory.BackColor = System.Drawing.Color.FromArgb(70, 90, 130);
            btnPriceHistory.ForeColor = System.Drawing.Color.White;
            btnPriceHistory.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnPriceHistory.FlatAppearance.BorderSize = 0;
            btnPriceHistory.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnPriceHistory.Anchor    = System.Windows.Forms.AnchorStyles.Top |
                                        System.Windows.Forms.AnchorStyles.Left;
            btnPriceHistory.Click    += new System.EventHandler(this.btnPriceHistory_Click);

            pnlLPBtnRow.Controls.Add(btnUpdatePrices);
            pnlLPBtnRow.Controls.Add(btnPriceHistory);

            pnlListPriceSection.Controls.Add(lvwPriceSources); // Fill
            pnlListPriceSection.Controls.Add(pnlLPBtnRow);     // Top
            pnlListPriceSection.Controls.Add(pnlLPFolderRow);  // Top

            // ── بخش داده‌های سال قبل ───────────────────────────────
            var pnlLastYearSection = new System.Windows.Forms.Panel
            {
                Dock      = System.Windows.Forms.DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(248, 252, 248)
            };

            var lblLYHeader = new System.Windows.Forms.Label
            {
                Text      = "📁  داده‌های سال قبل — بروزرسانی جداول تاریخی",
                Dock      = System.Windows.Forms.DockStyle.Top,
                Height    = 28,
                Font      = new System.Drawing.Font("Tahoma", 9.5f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(26, 74, 26),
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                BackColor = System.Drawing.Color.FromArgb(210, 240, 210)
            };

            // ردیف انتخاب پوشه سال قبل
            var pnlLYFolderRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 34 };
            var tlpLY = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 3, RowCount = 1
            };
            tlpLY.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 50));
            tlpLY.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100));
            tlpLY.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 86));

            var lblLYFolderLbl = new System.Windows.Forms.Label
            {
                Text = "پوشه:", Dock = System.Windows.Forms.DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                Margin = new System.Windows.Forms.Padding(0, 0, 4, 0),
                Font = new System.Drawing.Font("Tahoma", 9f)
            };

            txtLastYearFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            txtLastYearFolder.ReadOnly  = true;
            txtLastYearFolder.BackColor = System.Drawing.Color.White;
            txtLastYearFolder.Margin    = new System.Windows.Forms.Padding(0, 5, 4, 5);
            txtLastYearFolder.Font      = new System.Drawing.Font("Tahoma", 9f);

            btnSelectLastYearFolder.Text      = "انتخاب";
            btnSelectLastYearFolder.Dock      = System.Windows.Forms.DockStyle.Fill;
            btnSelectLastYearFolder.Margin    = new System.Windows.Forms.Padding(0, 4, 0, 4);
            btnSelectLastYearFolder.BackColor = System.Drawing.Color.FromArgb(26, 74, 26);
            btnSelectLastYearFolder.ForeColor = System.Drawing.Color.White;
            btnSelectLastYearFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnSelectLastYearFolder.FlatAppearance.BorderSize = 0;
            btnSelectLastYearFolder.Font      = new System.Drawing.Font("Tahoma", 9f);
            btnSelectLastYearFolder.Click    += new System.EventHandler(this.btnSelectLastYearFolder_Click);

            tlpLY.Controls.Add(lblLYFolderLbl,       0, 0);
            tlpLY.Controls.Add(txtLastYearFolder,     1, 0);
            tlpLY.Controls.Add(btnSelectLastYearFolder, 2, 0);
            pnlLYFolderRow.Controls.Add(tlpLY);

            // دکمه بروزرسانی
            var pnlLYBtnRow = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 38 };

            btnUpdateLastYear.Text      = "▶  بروزرسانی داده‌های سال قبل";
            btnUpdateLastYear.Bounds    = new System.Drawing.Rectangle(6, 3, 260, 30);
            btnUpdateLastYear.Font      = new System.Drawing.Font("Tahoma", 9.5f, System.Drawing.FontStyle.Bold);
            btnUpdateLastYear.BackColor = System.Drawing.Color.FromArgb(0, 130, 60);
            btnUpdateLastYear.ForeColor = System.Drawing.Color.White;
            btnUpdateLastYear.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnUpdateLastYear.FlatAppearance.BorderSize = 0;
            btnUpdateLastYear.Cursor    = System.Windows.Forms.Cursors.Hand;
            btnUpdateLastYear.Anchor    = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            btnUpdateLastYear.Enabled   = false;
            btnUpdateLastYear.Click    += new System.EventHandler(this.btnUpdateLastYear_Click);
            pnlLYBtnRow.Controls.Add(btnUpdateLastYear);

            // ListView وضعیت سال قبل
            lvwLastYearStatus.Dock              = System.Windows.Forms.DockStyle.Fill;
            lvwLastYearStatus.View              = System.Windows.Forms.View.Details;
            lvwLastYearStatus.FullRowSelect     = true;
            lvwLastYearStatus.GridLines         = true;
            lvwLastYearStatus.ShowItemToolTips  = true;
            lvwLastYearStatus.Font              = new System.Drawing.Font("Tahoma", 9.5f);
            lvwLastYearStatus.HeaderStyle       = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            lvwLastYearStatus.RightToLeftLayout = true;
            lvwLastYearStatus.BackColor         = System.Drawing.Color.White;
            lvwLastYearStatus.Columns.Add("جدول",   155);
            lvwLastYearStatus.Columns.Add("وضعیت",  185);
            lvwLastYearStatus.Columns.Add("کل",       55);
            lvwLastYearStatus.Columns.Add("جدید",     55);
            lvwLastYearStatus.Columns.Add("تکراری",   55);

            pnlLastYearSection.Controls.Add(lvwLastYearStatus);  // Fill
            pnlLastYearSection.Controls.Add(pnlLYBtnRow);        // Top
            pnlLastYearSection.Controls.Add(pnlLYFolderRow);     // Top
            pnlLastYearSection.Controls.Add(lblLYHeader);         // Top — بالاترین

            // ── SplitContainer داخلی: جداول اصلی | لیست قیمت ──────
            ((System.ComponentModel.ISupportInitialize)splitUpdateSub).BeginInit();
            splitUpdateSub.SuspendLayout();
            splitUpdateSub.Dock          = System.Windows.Forms.DockStyle.Fill;
            splitUpdateSub.Orientation   = System.Windows.Forms.Orientation.Horizontal;
            splitUpdateSub.SplitterWidth = 5;
            splitUpdateSub.Panel1MinSize = 80;
            splitUpdateSub.Panel2MinSize = 80;
            splitUpdateSub.BackColor     = System.Drawing.Color.FromArgb(200, 210, 230);
            splitUpdateSub.Panel1.Controls.Add(lvwStatus);
            splitUpdateSub.Panel2.Controls.Add(pnlListPriceSection);
            splitUpdateSub.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitUpdateSub).EndInit();

            // ── SplitContainer بیرونی: (جداول + قیمت) | سال قبل ──
            ((System.ComponentModel.ISupportInitialize)splitUpdateMain).BeginInit();
            splitUpdateMain.SuspendLayout();
            splitUpdateMain.Dock          = System.Windows.Forms.DockStyle.Fill;
            splitUpdateMain.Orientation   = System.Windows.Forms.Orientation.Horizontal;
            splitUpdateMain.SplitterWidth = 5;
            splitUpdateMain.Panel1MinSize = 120;
            splitUpdateMain.Panel2MinSize = 100;
            splitUpdateMain.BackColor     = System.Drawing.Color.FromArgb(200, 210, 230);
            splitUpdateMain.Panel1.Controls.Add(splitUpdateSub);
            splitUpdateMain.Panel2.Controls.Add(pnlLastYearSection);
            splitUpdateMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitUpdateMain).EndInit();

            // ── هدر ثابت (پوشه + دکمه‌ها) ───────────────────────
            var pnlImportHeader = new System.Windows.Forms.Panel
            { Dock = System.Windows.Forms.DockStyle.Top, Height = 166 };
            // ترتیب اضافه کردن: آخرین = بالاترین
            pnlImportHeader.Controls.Add(lblGlobalStatus);
            pnlImportHeader.Controls.Add(pnlBtnRow);
            pnlImportHeader.Controls.Add(pnlFolderRow);
            pnlImportHeader.Controls.Add(lblUT);

            // ترتیب افزودن به pnlImportSide: Fill اول، سپس Top
            pnlImportSide.Controls.Add(splitUpdateMain);   // Fill
            pnlImportSide.Controls.Add(pnlImportHeader);   // Top — بالای Fill

            // ترتیب افزودن به pnlUpdate
            // Fill اول، سپس Left‌ها (آخرین Left = چپ‌ترین)
            pnlUpdate.Controls.Add(pnlImportSide);    // Fill
            pnlUpdate.Controls.Add(lblDivider);        // Left (خط جداکننده)
            pnlUpdate.Controls.Add(pnlSettingsSide);  // Left

            // ══════════════════════════════════════════════════════
            //  ترکیب نهایی فرم
            // ══════════════════════════════════════════════════════
            pnlCalc.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlCalc.Visible = false;

            pnlGardesh.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlGardesh.Visible = false;

            pnlMoayan.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlMoayan.Visible = false;

            pnlNiazAnbar.Dock    = System.Windows.Forms.DockStyle.Fill;
            pnlNiazAnbar.Visible = false;

            this.Controls.Add(pnlHome);
            this.Controls.Add(pnlSettings);
            this.Controls.Add(pnlNiazAnbar);
            this.Controls.Add(pnlMoayan);
            this.Controls.Add(pnlGardesh);
            this.Controls.Add(pnlCalc);
            this.Controls.Add(pnlPhonePrice);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlUpdate);
            this.Controls.Add(pnlSidebar);

            this.ResumeLayout(false);
        }

        private void Nav(System.Windows.Forms.Button btn, string text,
                         System.EventHandler handler)
        {
            btn.Text      = text;
            btn.Dock      = System.Windows.Forms.DockStyle.Top;
            btn.Height    = 52;
            btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = System.Drawing.Color.FromArgb(26, 42, 74);
            btn.ForeColor = System.Drawing.Color.FromArgb(200, 215, 235);
            btn.Font      = new System.Drawing.Font("Tahoma", 10.5f);
            btn.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            btn.Padding   = new System.Windows.Forms.Padding(0, 0, 14, 0);
            btn.Cursor    = System.Windows.Forms.Cursors.Hand;
            btn.Click    += handler;
        }

        #endregion

        private System.Windows.Forms.Panel    pnlSidebar;
        private System.Windows.Forms.Label    lblAppTitle;
        private System.Windows.Forms.Label    lblSepLine;
        private System.Windows.Forms.Button   btnNavHome;
        private System.Windows.Forms.Button   btnNavSearch;
        private System.Windows.Forms.Button   btnNavUpdate;
        private System.Windows.Forms.Button   btnNavSettings;
        private System.Windows.Forms.Button   btnToggleSidebar;

        private System.Windows.Forms.Button        btnNavPhonePrice;
        private System.Windows.Forms.Panel         pnlPhonePrice;

        private System.Windows.Forms.Button        btnNavCalc;
        private System.Windows.Forms.Panel         pnlCalc;

        private System.Windows.Forms.Button        btnNavGardesh;
        private System.Windows.Forms.Panel         pnlGardesh;

        private System.Windows.Forms.Button        btnNavMoayan;
        private System.Windows.Forms.Panel         pnlMoayan;

        private System.Windows.Forms.Button        btnNavNiaz;
        private System.Windows.Forms.Panel         pnlNiazAnbar;

        private System.Windows.Forms.Panel         pnlHome;
        private System.Windows.Forms.Panel         pnlSettings;
        private System.Windows.Forms.Panel          pnlSearch;
        private System.Windows.Forms.TextBox        txtSearch;
        private System.Windows.Forms.SplitContainer splitSearch;
        private System.Windows.Forms.DataGridView   dgvSearch;
        private System.Windows.Forms.Label          lblSearchCount;
        private System.Windows.Forms.Label          lblAnbarHdr;
        private System.Windows.Forms.DataGridView   dgvPriceSearch;
        private System.Windows.Forms.Label          lblPriceCount;
        private System.Windows.Forms.Label          lblPriceHdr;
        private System.Windows.Forms.Panel         pnlUpdate;
        private System.Windows.Forms.Panel         pnlHistoryArea;

        private System.Windows.Forms.TextBox  txtFolder;
        private System.Windows.Forms.Button   btnSelectFolder;
        private System.Windows.Forms.Button   btnStartImport;
        private System.Windows.Forms.Button   btnCancel;
        private System.Windows.Forms.ListView lvwStatus;
        private System.Windows.Forms.ListView  lvwPriceSources;
        private System.Windows.Forms.TextBox  txtPriceFolder;
        private System.Windows.Forms.Button   btnSelectPriceFolder;
        private System.Windows.Forms.Button   btnUpdatePrices;
        private System.Windows.Forms.Button   btnPriceHistory;
        private System.Windows.Forms.Label    lblGlobalStatus;

        private System.Windows.Forms.TextBox       txtLastYearFolder;
        private System.Windows.Forms.Button        btnSelectLastYearFolder;
        private System.Windows.Forms.Button        btnUpdateLastYear;
        private System.Windows.Forms.ListView      lvwLastYearStatus;
        private System.Windows.Forms.SplitContainer splitUpdateMain;
        private System.Windows.Forms.SplitContainer splitUpdateSub;

        private System.Windows.Forms.ComboBox      cmbTable;
        private System.Windows.Forms.TextBox       txtExcelFile;
        private System.Windows.Forms.DataGridView  dgvColumns;
        private System.Windows.Forms.Button        btnSaveSettings;
        private System.Windows.Forms.Button        btnAddColumn;
        private System.Windows.Forms.Button        btnRemoveColumn;
    }
}
