using System;
using System.Drawing;
using System.Windows.Forms;

namespace CurrencyConverter
{
    public class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;

        public LoginForm()
        {
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "تسجيل الدخول - نظام تحويل العملات";
            this.Size = new Size(380, 270);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.Font = new Font("Segoe UI", 10);
            this.BackColor = Color.White;

            Label lblTitle = new Label
            {
                Text = "تسجيل الدخول للنظام",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 102, 204),
                Location = new Point(20, 20),
                Size = new Size(320, 35),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblUser = new Label
            {
                Text = "اسم المستخدم:",
                Location = new Point(230, 75),
                AutoSize = true
            };

            txtUsername = new TextBox
            {
                Location = new Point(40, 72),
                Width = 180
            };

            Label lblPass = new Label
            {
                Text = "كلمة المرور:",
                Location = new Point(230, 120),
                AutoSize = true
            };

            txtPassword = new TextBox
            {
                Location = new Point(40, 117),
                Width = 180,
                UseSystemPasswordChar = true // إخفاء الأحرف أثناء الكتابة
            };

            btnLogin = new Button
            {
                Text = "تسجيل الدخول",
                Location = new Point(100, 168),
                Size = new Size(160, 40),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnLogin.Click += BtnLogin_Click;

            // السماح بالضغط على Enter لتسجيل الدخول مباشرة
            this.AcceptButton = btnLogin;

            this.Controls.AddRange(new Control[] { lblTitle, lblUser, txtUsername, lblPass, txtPassword, btnLogin });
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (username == "Admin" && password == "123")
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة!", "خطأ في الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Clear();
                txtPassword.Focus();
            }
        }
    }
}
