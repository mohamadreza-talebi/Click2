using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace AnbarManager
{
    /// <summary>
    /// فرم مشاهده، بازگردانی و حذف تاریخچه لیست قیمت.
    /// تاریخ به شمسی نمایش داده می‌شود؛ ساعت ذخیره اما نمایش داده نمی‌شود.
    /// </summary>
    public class PriceHistoryForm : Form
    {
        private ListView lvwSnapshots = null!;
        private Button   btnRestore = null!;
        private Button   btnDelete = null!;
        private Button   btnClose = null!;
        private Label    lblStatus = null!;

        private static readonly PersianCalendar _pc = new();

        public PriceHistoryForm()
        {
            BuildUI();
            this.Load += (s, e) => ThemeManager.ApplyDwm(this.Handle, true, false);
            _ = LoadAsync();
        }

        // ── ساخت UI ─────────────────────────────────────────────
        private void BuildUI()
        {
            Text          = "تاریخچه لیست قیمت";
            Size          = new Size(580, 500);
            MinimumSize   = new Size(480, 380);
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft   = RightToLeft.Yes;
            Font          = new Font("Tahoma", 10f);
            BackColor     = Color.FromArgb(0x0C, 0x0E, 0x15);
            ForeColor     = Color.FromArgb(0xF2, 0xF0, 0xF7);
            MinimizeBox   = false;
            MaximizeBox   = false;

            // ── عنوان ─────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = "📋  تاریخچه نسخه‌های پشتیبان لیست قیمت",
                Font      = new Font("Tahoma", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0xF2, 0xF0, 0xF7),
                Dock      = DockStyle.Top,
                Height    = 46,
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 10, 0)
            };

            var lblHint = new Label
            {
                Text      = "برای بازگردانی یا حذف، یک ردیف انتخاب کنید. " +
                             "دوبار کلیک روی نام برای ویرایش.",
                Font      = new Font("Tahoma", 9f),
                ForeColor = Color.FromArgb(0xA7, 0xA6, 0xB2),
                Dock      = DockStyle.Top,
                Height    = 24,
                TextAlign = ContentAlignment.MiddleRight,
                Padding   = new Padding(0, 0, 10, 0)
            };

            // ── وضعیت ─────────────────────────────────────────
            lblStatus = new Label
            {
                Dock      = DockStyle.Top,
                Height    = 26,
                TextAlign = ContentAlignment.MiddleRight,
                Font      = new Font("Tahoma", 9.5f),
                ForeColor = Color.Gray,
                Text      = "در حال بارگذاری...",
                Padding   = new Padding(0, 0, 10, 0)
            };

            // ── ListView ──────────────────────────────────────
            lvwSnapshots = new ListView
            {
                Dock              = DockStyle.Fill,
                View              = View.Details,
                FullRowSelect     = true,
                GridLines         = true,
                Font              = new Font("Tahoma", 10f),
                HeaderStyle       = ColumnHeaderStyle.Nonclickable,
                RightToLeftLayout = true,
                BackColor         = Color.FromArgb(0x18, 0x1B, 0x24),
                ForeColor         = Color.FromArgb(0xF2, 0xF0, 0xF7),
                MultiSelect       = false,
                BorderStyle       = BorderStyle.None
            };
            lvwSnapshots.Columns.Add("تاریخ",       115);
            lvwSnapshots.Columns.Add("منبع",        210);
            lvwSnapshots.Columns.Add("تعداد ردیف",  110);

            lvwSnapshots.SelectedIndexChanged += (s, e) =>
            {
                bool sel = lvwSnapshots.SelectedItems.Count > 0;
                btnRestore.Enabled = sel;
                btnDelete.Enabled  = sel;
            };

            // ── دکمه‌ها ───────────────────────────────────────
            var pnlButtons = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 52,
                BackColor = Color.FromArgb(0x12, 0x14, 0x1A)
            };

            btnRestore = MakeBtn("بازگردانی", Color.FromArgb(0, 140, 70),
                new Rectangle(6, 10, 130, 32), true, FontStyle.Bold);
            btnRestore.Enabled = false;
            btnRestore.Click  += BtnRestore_Click;

            btnDelete = MakeBtn("حذف نسخه", Color.FromArgb(180, 50, 50),
                new Rectangle(142, 10, 115, 32), true, FontStyle.Regular);
            btnDelete.Enabled = false;
            btnDelete.Click  += BtnDelete_Click;

            btnClose = MakeBtn("بستن", Color.FromArgb(90, 100, 120),
                new Rectangle(263, 10, 100, 32), true, FontStyle.Regular);
            btnClose.Click += (s, e) => Close();

            pnlButtons.Controls.Add(btnRestore);
            pnlButtons.Controls.Add(btnDelete);
            pnlButtons.Controls.Add(btnClose);

            // ── ترتیب ─────────────────────────────────────────
            Controls.Add(lvwSnapshots);
            Controls.Add(lblStatus);
            Controls.Add(lblHint);
            Controls.Add(lblTitle);
            Controls.Add(pnlButtons);
        }

        // ── بارگذاری snapshot‌ها ─────────────────────────────
        private async System.Threading.Tasks.Task LoadAsync()
        {
            try
            {
                var dt = await DatabaseHelper.GetHistorySnapshotsAsync();
                if (IsDisposed) return;

                lvwSnapshots.Items.Clear();
                foreach (DataRow row in dt.Rows)
                {
                    var snap     = Convert.ToDateTime(row["SnapshotDate"]);
                    string date  = ToJalali(snap);         // فقط تاریخ شمسی
                    string src   = row["SourceKey"]?.ToString() ?? "";
                    string count = row["RowCount"]?.ToString() ?? "0";

                    var item = new ListViewItem(date) { Tag = row };
                    item.SubItems.Add(src);
                    item.SubItems.Add(count);
                    lvwSnapshots.Items.Add(item);
                }

                int n = lvwSnapshots.Items.Count;
                lblStatus.Text      = n > 0 ? $"{n} نسخه پشتیبان موجود است."
                                             : "هیچ نسخه پشتیبانی وجود ندارد.";
                lblStatus.ForeColor = Color.Gray;
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    lblStatus.Text      = "✗  خطا: " + ex.Message;
                    lblStatus.ForeColor = Color.Red;
                }
            }
        }

        // ── بازگردانی ────────────────────────────────────────
        private async void BtnRestore_Click(object? sender, EventArgs e)
        {
            if (lvwSnapshots.SelectedItems.Count == 0) return;

            var row       = (DataRow)lvwSnapshots.SelectedItems[0].Tag!;
            string snapId = row["SnapshotId"].ToString()!;
            string srcKey = row["SourceKey"].ToString()!;
            string date   = lvwSnapshots.SelectedItems[0].Text;

            var ans = MessageBox.Show(
                $"لیست قیمت «{srcKey}» به نسخه {date} بازگردانده می‌شود." +
                $"\nداده‌های فعلی این منبع جایگزین می‌شوند.\nادامه می‌دهید؟",
                "بازگردانی", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes) return;

            SetBusy(true, "در حال بازگردانی...");
            try
            {
                await DatabaseHelper.RestoreSnapshotAsync(snapId, srcKey, CancellationToken.None);
                lblStatus.Text      = $"✓  «{srcKey}» به تاریخ {date} بازگردانده شد.";
                lblStatus.ForeColor = Color.DarkGreen;
            }
            catch (Exception ex)
            {
                lblStatus.Text      = "✗  خطا: " + ex.Message;
                lblStatus.ForeColor = Color.Red;
            }
            finally { SetBusy(false, ""); }
        }

        // ── حذف snapshot ─────────────────────────────────────
        private async void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (lvwSnapshots.SelectedItems.Count == 0) return;

            var selItem   = lvwSnapshots.SelectedItems[0];
            var row       = (DataRow)selItem.Tag!;
            string snapId = row["SnapshotId"].ToString()!;
            string srcKey = row["SourceKey"].ToString()!;
            string date   = selItem.Text;

            var ans = MessageBox.Show(
                $"نسخه پشتیبان «{srcKey}» تاریخ {date} حذف می‌شود.\nاین عملیات برگشت‌ناپذیر است.\nادامه می‌دهید؟",
                "حذف نسخه", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (ans != DialogResult.Yes) return;

            SetBusy(true, "در حال حذف...");
            try
            {
                await DatabaseHelper.DeleteSnapshotAsync(snapId, CancellationToken.None);
                lvwSnapshots.Items.Remove(selItem);

                int n = lvwSnapshots.Items.Count;
                lblStatus.Text      = n > 0
                    ? $"نسخه حذف شد. {n} نسخه باقی‌مانده."
                    : "هیچ نسخه پشتیبانی وجود ندارد.";
                lblStatus.ForeColor = Color.Gray;
            }
            catch (Exception ex)
            {
                lblStatus.Text      = "✗  خطا: " + ex.Message;
                lblStatus.ForeColor = Color.Red;
            }
            finally { SetBusy(false, ""); }
        }

        // ── کمکی‌ها ──────────────────────────────────────────
        private void SetBusy(bool busy, string statusText)
        {
            btnRestore.Enabled = !busy && lvwSnapshots.SelectedItems.Count > 0;
            btnDelete.Enabled  = !busy && lvwSnapshots.SelectedItems.Count > 0;
            btnClose.Enabled   = !busy;
            if (!string.IsNullOrEmpty(statusText))
            {
                lblStatus.Text      = statusText;
                lblStatus.ForeColor = Color.DarkBlue;
            }
        }

        private static string ToJalali(DateTime dt)
        {
            // فقط تاریخ — ساعت ذخیره شده ولی نمایش داده نمی‌شود
            return $"{_pc.GetYear(dt)}/{_pc.GetMonth(dt):D2}/{_pc.GetDayOfMonth(dt):D2}";
        }

        private static Button MakeBtn(string text, Color back, Rectangle bounds,
                                      bool flatBorder, FontStyle style)
        {
            var btn = new Button
            {
                Text      = text,
                Bounds    = bounds,
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Tahoma", 10f, style),
                Cursor    = Cursors.Hand,
                Anchor    = AnchorStyles.Top | AnchorStyles.Left
            };
            btn.FlatAppearance.BorderSize = flatBorder ? 0 : 1;
            return btn;
        }
    }

}
