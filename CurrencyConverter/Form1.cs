using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CurrencyConverter
{
    public partial class Form1 : Form
    {
        private readonly ICurrencyService _service = new CurrencyService();

        // عناصر القائمة الجانبية
        private Panel pnlSidebar;
        private Panel pnlContent;
        private bool _sidebarExpanded = true;
        private Button btnToggleMenu, btnHome, btnRates, btnConvert, btnFavorites, btnAnalysis, btnLogout;

        // النوافذ الفرعية
        private Panel viewHome, viewRates, viewConvert, viewFavorites, viewAnalysis;

        // عناصر شاشة الأسعار
        private ComboBox cmbRatesDate;
        private DataGridView dgvRates;
        private Label lblRatesInfo;

        // عناصر شاشة التحويل
        private ComboBox cmbConvFrom, cmbConvTo;
        private TextBox txtConvAmount, txtConvResult;
        private Label lblConvRateInfo;

        // عناصر شاشة المفضلة
        private DataGridView dgvFavorites;

        // عناصر شاشة التحليل التاريخي
        private DateTimePicker dtpFrom, dtpTo;
        private ComboBox cmbAnalysisCurrency;
        private Panel pnlChart;
        private Label lblStats;
        private List<(DateTime Date, decimal Rate)> _chartData = new List<(DateTime Date, decimal Rate)>();

        public Form1()
        {
            InitializeComponent();
            LoadInitialData();
            BuildMainLayout();
            BuildHomeView();
            BuildRatesView();
            BuildConvertView();
            BuildFavoritesView();
            BuildAnalysisView();
            ShowView(viewHome);
        }

        private void LoadInitialData()
        {
            string dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            if (!Directory.Exists(dataFolder))
            {
                var parent = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory);
                if (parent?.Parent?.Parent?.Parent != null)
                    dataFolder = Path.Combine(parent.Parent.Parent.Parent.FullName, "Data");
            }
            _service.LoadFromFolder(dataFolder);
        }

        private void BuildMainLayout()
        {
            this.Controls.Clear();
            this.Text = "نظام تحويل العملات - Currency Converter";
            this.Size = new Size(1050, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.Font = new Font("Segoe UI", 10);
            this.BackColor = Color.FromArgb(245, 247, 250);

            // القائمة الجانبية اليمينية
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Color.FromArgb(28, 46, 74)
            };

            btnToggleMenu = CreateNavButton("☰  القائمة", 10);
            btnToggleMenu.Click += (s, e) => ToggleSidebar();

            btnHome = CreateNavButton("🏠  الرئيسية", 65);
            btnHome.Click += (s, e) => ShowView(viewHome);

            btnRates = CreateNavButton("📋  أسعار العملات", 115);
            btnRates.Click += (s, e) => { RefreshRatesView(); ShowView(viewRates); };

            btnConvert = CreateNavButton("🔄  تحويل العملات", 165);
            btnConvert.Click += (s, e) => { RefreshConvertCurrencies(); ShowView(viewConvert); };

            btnFavorites = CreateNavButton("⭐  المفضلة", 215);
            btnFavorites.Click += (s, e) => { RefreshFavoritesView(); ShowView(viewFavorites); };

            btnAnalysis = CreateNavButton("📈  التحليل التاريخي", 265);
            btnAnalysis.Click += (s, e) => { RefreshAnalysisCurrencies(); ShowView(viewAnalysis); };

            btnLogout = CreateNavButton("🚪  تسجيل الخروج", 560);
            btnLogout.BackColor = Color.FromArgb(180, 50, 50);
            btnLogout.Click += BtnLogout_Click;

            pnlSidebar.Controls.AddRange(new Control[] { btnToggleMenu, btnHome, btnRates, btnConvert, btnFavorites, btnAnalysis, btnLogout });

            // منطقة المحتوى
            pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                BackColor = Color.FromArgb(245, 247, 250)
            };

            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlSidebar);
        }

        private Button CreateNavButton(string text, int top)
        {
            return new Button
            {
                Text = text,
                Location = new Point(5, top),
                Size = new Size(210, 44),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(28, 46, 74),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
        }

        private void ToggleSidebar()
        {
            _sidebarExpanded = !_sidebarExpanded;
            pnlSidebar.Width = _sidebarExpanded ? 220 : 60;
            btnToggleMenu.Text = _sidebarExpanded ? "☰  القائمة" : "☰";
            btnHome.Text = _sidebarExpanded ? "🏠  الرئيسية" : "🏠";
            btnRates.Text = _sidebarExpanded ? "📋  أسعار العملات" : "📋";
            btnConvert.Text = _sidebarExpanded ? "🔄  تحويل العملات" : "🔄";
            btnFavorites.Text = _sidebarExpanded ? "⭐  المفضلة" : "⭐";
            btnAnalysis.Text = _sidebarExpanded ? "📈  التحليل التاريخي" : "📈";
            btnLogout.Text = _sidebarExpanded ? "🚪  تسجيل الخروج" : "🚪";

            foreach (Control c in pnlSidebar.Controls)
                c.Width = _sidebarExpanded ? 210 : 50;
        }

        private void ShowView(Panel view)
        {
            foreach (Control c in pnlContent.Controls) c.Visible = false;
            view.Visible = true;
            view.BringToFront();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            _service.ClearFavorites();
            this.Hide();
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() == DialogResult.OK)
                {
                    ShowView(viewHome);
                    this.Show();
                }
                else
                {
                    this.Close();
                }
            }
        }

        // =================== 1. الصفحة الرئيسية ===================
        private void BuildHomeView()
        {
            viewHome = new Panel { Dock = DockStyle.Fill, Visible = false };
            Label lblWelcome = new Label
            {
                Text = "مرحباً بك في نظام تحويل العملات",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(28, 46, 74),
                AutoSize = true,
                Location = new Point(40, 40)
            };

            Label lblDesc = new Label
            {
                Text = "نظام مكتبي متكامل لإدارة أسعار صرف العملات اليومية وتحويلها وتحليلها تاريخياً مقابل الدولار الأمريكي (USD).\n\n" +
                       "• أسعار العملات: استعراض الأسعار حسب التاريخ واستيراد ملفات JSON إضافية.\n" +
                       "• تحويل العملات: التحويل بأحدث أسعار صرف متوفرة مع إمكانية التبديل والإضافة للمفضلة.\n" +
                       "• المفضلة: حفظ أزواج التحويل المتكررة مؤقتاً طوال الجلسة.\n" +
                       "• التحليل التاريخي: عرض رسم بياني تفاعلي وإحصاءات (الأدنى، الأعلى، المتوسط).",
                Font = new Font("Segoe UI", 12),
                ForeColor = Color.FromArgb(70, 80, 95),
                Location = new Point(40, 110),
                Size = new Size(720, 260)
            };

            viewHome.Controls.AddRange(new Control[] { lblWelcome, lblDesc });
            pnlContent.Controls.Add(viewHome);
        }

        // =================== 2. شاشة أسعار العملات ===================
        private void BuildRatesView()
        {
            viewRates = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblTitle = new Label { Text = "أسعار العملات اليومية", Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
            Label lblDate = new Label { Text = "اختر التاريخ:", Location = new Point(20, 60), AutoSize = true };

            cmbRatesDate = new ComboBox { Location = new Point(120, 57), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRatesDate.SelectedIndexChanged += (s, e) => LoadRatesTable();

            Button btnImport = new Button
            {
                Text = "استيراد ملفات JSON",
                Location = new Point(320, 55),
                Size = new Size(170, 34),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnImport.Click += BtnImport_Click;

            lblRatesInfo = new Label { Location = new Point(510, 60), AutoSize = true, ForeColor = Color.DarkGreen, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            dgvRates = new DataGridView
            {
                Location = new Point(20, 110),
                Size = new Size(740, 480),
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                RowHeadersVisible = false
            };
            dgvRates.Columns.Add(new DataGridViewTextBoxColumn { Name = "Code", HeaderText = "الرمز", Width = 150 });
            dgvRates.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "العملة", Width = 350 });
            dgvRates.Columns.Add(new DataGridViewTextBoxColumn { Name = "Rate", HeaderText = "لكل دولار", Width = 200 });

            viewRates.Controls.AddRange(new Control[] { lblTitle, lblDate, cmbRatesDate, btnImport, lblRatesInfo, dgvRates });
            pnlContent.Controls.Add(viewRates);
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "JSON Files (*.json)|*.json", Multiselect = true })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    int imported = 0;
                    foreach (string file in ofd.FileNames)
                    {
                        try
                        {
                            _service.ImportFile(file);
                            imported++;
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"خطأ في الملف {Path.GetFileName(file)}:\n{ex.Message}", "خطأ استيراد", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    RefreshRatesView();
                    MessageBox.Show($"تم استيراد {imported} ملف بنجاح.", "نجاح");
                }
            }
        }

        private void RefreshRatesView()
        {
            cmbRatesDate.Items.Clear();
            foreach (var d in _service.Archive.Keys)
                cmbRatesDate.Items.Add(d.ToString("yyyy-MM-dd"));

            if (cmbRatesDate.Items.Count > 0)
                cmbRatesDate.SelectedIndex = 0;
            else
                lblRatesInfo.Text = "لا توجد ملفات أسعار محملة.";
        }

        private void LoadRatesTable()
        {
            dgvRates.Rows.Clear();
            if (cmbRatesDate.SelectedItem == null) return;

            DateTime selectedDate = DateTime.ParseExact(cmbRatesDate.SelectedItem.ToString(), "yyyy-MM-dd", null);
            var data = _service.Archive[selectedDate];

            foreach (var kv in data.rates)
            {
                dgvRates.Rows.Add(kv.Key, CurrencyService.GetCurrencyName(kv.Key), kv.Value.ToString("F4"));
            }
            lblRatesInfo.Text = $"التاريخ: {selectedDate:yyyy-MM-dd} | عدد العملات: {data.rates.Count}";
        }

        // =================== 3. شاشة تحويل العملات ===================
        private void BuildConvertView()
        {
            viewConvert = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblTitle = new Label { Text = "تحويل العملات (بأحدث الأسعار)", Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
            lblConvRateInfo = new Label { Location = new Point(20, 55), AutoSize = true, ForeColor = Color.FromArgb(0, 102, 204), Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            Label lblFrom = new Label { Text = "من عملة:", Location = new Point(20, 110), AutoSize = true };
            cmbConvFrom = new ComboBox { Location = new Point(120, 107), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbConvFrom.SelectedIndexChanged += (s, e) => CalculateConversion();

            Button btnSwap = new Button { Text = "⇄ تبديل العملتين", Location = new Point(320, 105), Size = new Size(140, 32) };
            btnSwap.Click += (s, e) =>
            {
                if (cmbConvFrom.SelectedItem != null && cmbConvTo.SelectedItem != null)
                {
                    var tmp = cmbConvFrom.SelectedItem;
                    cmbConvFrom.SelectedItem = cmbConvTo.SelectedItem;
                    cmbConvTo.SelectedItem = tmp;
                }
            };

            Label lblTo = new Label { Text = "إلى عملة:", Location = new Point(20, 160), AutoSize = true };
            cmbConvTo = new ComboBox { Location = new Point(120, 157), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbConvTo.SelectedIndexChanged += (s, e) => CalculateConversion();

            Label lblAmount = new Label { Text = "المبلغ:", Location = new Point(20, 210), AutoSize = true };
            txtConvAmount = new TextBox { Location = new Point(120, 207), Width = 180, Text = "100" };
            txtConvAmount.TextChanged += (s, e) => CalculateConversion();

            Label lblResult = new Label { Text = "الناتج:", Location = new Point(20, 260), AutoSize = true };
            txtConvResult = new TextBox { Location = new Point(120, 257), Width = 180, ReadOnly = true, BackColor = Color.FromArgb(235, 245, 235), Font = new Font("Segoe UI", 11, FontStyle.Bold) };

            Button btnCalc = new Button
            {
                Text = "تحويل",
                Location = new Point(120, 315),
                Size = new Size(120, 40),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnCalc.Click += (s, e) => CalculateConversion();

            Button btnAddFav = new Button
            {
                Text = "★ إضافة للمفضلة",
                Location = new Point(260, 315),
                Size = new Size(160, 40),
                BackColor = Color.FromArgb(230, 150, 0),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAddFav.Click += (s, e) =>
            {
                if (cmbConvFrom.SelectedItem == null || cmbConvTo.SelectedItem == null) return;
                string f = cmbConvFrom.SelectedItem.ToString();
                string t = cmbConvTo.SelectedItem.ToString();
                if (_service.AddFavorite(f, t))
                    MessageBox.Show($"تمت إضافة الزوج {f} → {t} إلى المفضلة.", "تم");
                else
                    MessageBox.Show("هذا الزوج موجود بالفعل في المفضلة!", "تنبيه");
            };

            viewConvert.Controls.AddRange(new Control[] { lblTitle, lblConvRateInfo, lblFrom, cmbConvFrom, btnSwap, lblTo, cmbConvTo, lblAmount, txtConvAmount, lblResult, txtConvResult, btnCalc, btnAddFav });
            pnlContent.Controls.Add(viewConvert);
        }

        private void RefreshConvertCurrencies(string selectFrom = null, string selectTo = null)
        {
            var latest = _service.GetLatestDate();
            if (latest == null) return;

            var currencies = _service.Archive[latest.Value].rates.Keys.ToList();
            cmbConvFrom.DataSource = new List<string>(currencies);
            cmbConvTo.DataSource = new List<string>(currencies);

            cmbConvFrom.SelectedItem = selectFrom ?? (currencies.Contains("USD") ? "USD" : currencies.FirstOrDefault());
            cmbConvTo.SelectedItem = selectTo ?? (currencies.Contains("ILS") ? "ILS" : currencies.FirstOrDefault());

            CalculateConversion();
        }

        private void CalculateConversion()
        {
            var latest = _service.GetLatestDate();
            if (latest == null || cmbConvFrom.SelectedItem == null || cmbConvTo.SelectedItem == null) return;

            if (!decimal.TryParse(txtConvAmount.Text, out decimal amount) || amount < 0)
            {
                txtConvResult.Text = "قيمة غير صالحة";
                return;
            }

            string from = cmbConvFrom.SelectedItem.ToString();
            string to = cmbConvTo.SelectedItem.ToString();

            decimal unitRate = _service.Convert(1m, from, to, latest.Value);
            decimal result = _service.Convert(amount, from, to, latest.Value);

            txtConvResult.Text = result.ToString("F4");
            lblConvRateInfo.Text = $"أحدث تاريخ: {latest.Value:yyyy-MM-dd} | سعر الصرف: 1 {from} = {unitRate:F4} {to}";
        }

        // =================== 4. شاشة التحويلات المفضلة ===================
        private void BuildFavoritesView()
        {
            viewFavorites = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblTitle = new Label { Text = "التحويلات المفضلة (مؤقتة للجلسة الحالية)", Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };

            dgvFavorites = new DataGridView
            {
                Location = new Point(20, 65),
                Size = new Size(500, 380),
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                RowHeadersVisible = false
            };
            dgvFavorites.Columns.Add(new DataGridViewTextBoxColumn { Name = "From", HeaderText = "من عملة", Width = 240 });
            dgvFavorites.Columns.Add(new DataGridViewTextBoxColumn { Name = "To", HeaderText = "إلى عملة", Width = 240 });
            dgvFavorites.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) UseSelectedFavorite();
            };

            Button btnUse = new Button
            {
                Text = "استخدام الزوج",
                Location = new Point(20, 465),
                Size = new Size(160, 40),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnUse.Click += (s, e) => UseSelectedFavorite();

            Button btnDelete = new Button
            {
                Text = "حذف المحدد",
                Location = new Point(200, 465),
                Size = new Size(160, 40),
                BackColor = Color.FromArgb(190, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnDelete.Click += (s, e) =>
            {
                if (dgvFavorites.SelectedRows.Count > 0)
                {
                    var row = dgvFavorites.SelectedRows[0];
                    _service.RemoveFavorite(row.Cells["From"].Value.ToString(), row.Cells["To"].Value.ToString());
                    RefreshFavoritesView();
                }
            };

            viewFavorites.Controls.AddRange(new Control[] { lblTitle, dgvFavorites, btnUse, btnDelete });
            pnlContent.Controls.Add(viewFavorites);
        }

        private void RefreshFavoritesView()
        {
            dgvFavorites.Rows.Clear();
            foreach (var fav in _service.Favorites)
                dgvFavorites.Rows.Add(fav.From, fav.To);
        }

        private void UseSelectedFavorite()
        {
            if (dgvFavorites.SelectedRows.Count == 0) return;
            var row = dgvFavorites.SelectedRows[0];
            string from = row.Cells["From"].Value.ToString();
            string to = row.Cells["To"].Value.ToString();
            RefreshConvertCurrencies(from, to);
            ShowView(viewConvert);
        }

        // =================== 5. شاشة التحليل التاريخي ===================
        private void BuildAnalysisView()
        {
            viewAnalysis = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblTitle = new Label { Text = "التحليل التاريخي مقابل الدولار (USD)", Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };

            Label lblF = new Label { Text = "من:", Location = new Point(20, 62), AutoSize = true };
            dtpFrom = new DateTimePicker { Location = new Point(55, 58), Width = 130, Format = DateTimePickerFormat.Short, Value = new DateTime(2026, 12, 1) };

            Label lblT = new Label { Text = "إلى:", Location = new Point(200, 62), AutoSize = true };
            dtpTo = new DateTimePicker { Location = new Point(235, 58), Width = 130, Format = DateTimePickerFormat.Short, Value = new DateTime(2026, 12, 5) };

            Label lblCur = new Label { Text = "العملة:", Location = new Point(380, 62), AutoSize = true };
            cmbAnalysisCurrency = new ComboBox { Location = new Point(440, 58), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };

            Button btnDraw = new Button
            {
                Text = "عرض الرسم",
                Location = new Point(580, 55),
                Size = new Size(130, 34),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnDraw.Click += (s, e) => DrawAnalysis();

            lblStats = new Label { Location = new Point(20, 105), Size = new Size(740, 30), Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.FromArgb(28, 46, 74) };

            pnlChart = new Panel
            {
                Location = new Point(20, 145),
                Size = new Size(740, 420),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlChart.Paint += PnlChart_Paint;

            viewAnalysis.Controls.AddRange(new Control[] { lblTitle, lblF, dtpFrom, lblT, dtpTo, lblCur, cmbAnalysisCurrency, btnDraw, lblStats, pnlChart });
            pnlContent.Controls.Add(viewAnalysis);
        }

        private void RefreshAnalysisCurrencies()
        {
            var latest = _service.GetLatestDate();
            if (latest == null) return;

            var currencies = _service.Archive[latest.Value].rates.Keys.Where(c => c != "USD").ToList();
            cmbAnalysisCurrency.DataSource = currencies;
            if (currencies.Contains("ILS")) cmbAnalysisCurrency.SelectedItem = "ILS";
        }

        private void DrawAnalysis()
        {
            if (dtpFrom.Value.Date > dtpTo.Value.Date)
            {
                MessageBox.Show("تاريخ البداية يجب أن يكون قبل أو يساوي تاريخ النهاية.", "تنبيه");
                return;
            }
            if (cmbAnalysisCurrency.SelectedItem == null) return;

            string cur = cmbAnalysisCurrency.SelectedItem.ToString();
            _chartData = _service.Archive
                .Where(kv => kv.Key.Date >= dtpFrom.Value.Date && kv.Key.Date <= dtpTo.Value.Date && kv.Value.rates.ContainsKey(cur))
                .Select(kv => (kv.Key.Date, kv.Value.rates[cur]))
                .ToList();

            if (_chartData.Count == 0)
            {
                lblStats.Text = "لا توجد بيانات متوفرة ضمن الفترة المحددة.";
                pnlChart.Invalidate();
                return;
            }

            decimal min = _chartData.Min(p => p.Rate);
            decimal max = _chartData.Max(p => p.Rate);
            decimal avg = _chartData.Average(p => p.Rate);

            lblStats.Text = $"عدد الأيام: {_chartData.Count}   |   أدنى سعر: {min:F4}   |   أعلى سعر: {max:F4}   |   المتوسط الحسابي: {avg:F4}";
            pnlChart.Invalidate();
        }

        private void PnlChart_Paint(object sender, PaintEventArgs e)
        {
            if (_chartData == null || _chartData.Count == 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int padLeft = 75, padRight = 40, padTop = 40, padBottom = 60;
            int w = pnlChart.Width - padLeft - padRight;
            int h = pnlChart.Height - padTop - padBottom;

            Pen axisPen = new Pen(Color.Gray, 2);
            g.DrawLine(axisPen, padLeft, padTop, padLeft, padTop + h);
            g.DrawLine(axisPen, padLeft, padTop + h, padLeft + w, padTop + h);

            decimal min = _chartData.Min(p => p.Rate);
            decimal max = _chartData.Max(p => p.Rate);
            decimal range = max - min;
            if (range == 0) range = 0.01m;

            Font lblFont = new Font("Segoe UI", 8.5f);
            PointF[] pts = new PointF[_chartData.Count];

            for (int i = 0; i < _chartData.Count; i++)
            {
                float x = padLeft + (_chartData.Count == 1 ? w / 2f : (i * w / (float)(_chartData.Count - 1)));
                float y = padTop + h - (float)((_chartData[i].Rate - min) / range) * h;
                pts[i] = new PointF(x, y);

                // تسمية التاريخ
                g.DrawString(_chartData[i].Date.ToString("MM-dd"), lblFont, Brushes.Black, x - 18, padTop + h + 10);
                // تسمية السعر فوق النقطة
                g.DrawString(_chartData[i].Rate.ToString("F4"), lblFont, Brushes.DarkBlue, x - 20, y - 22);
            }

            if (pts.Length > 1)
                g.DrawLines(new Pen(Color.FromArgb(0, 120, 215), 3), pts);

            foreach (var p in pts)
                g.FillEllipse(Brushes.DarkRed, p.X - 5, p.Y - 5, 10, 10);
        }
    }
}