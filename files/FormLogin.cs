using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using GroupChatApp.Models;
using GroupChatApp.Services;

namespace GroupChatApp
{
    public partial class FormLogin : Form
    {
        private readonly SupabaseService _service;
        private bool _isLoginMode = true;

        public FormLogin()
        {
            _service = new SupabaseService();
            InitializeComponent();
            SetupForm();
        }

        private void SetupForm()
        {
            this.Text = AppConfig.APP_NAME + " - Đăng nhập";
            this.Size = new Size(460, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = ColorFromHex(AppConfig.COLOR_PRIMARY);
            this.Font = new Font("Segoe UI", 9.5f);

            // Test kết nối
            _ = TestConnectionAsync();
        }

        private async Task TestConnectionAsync()
        {
            bool ok = await _service.TestConnectionAsync();
            if (!ok)
            {
                lblStatus.Text = "⚠️ Không thể kết nối Supabase. Kiểm tra AppConfig.cs!";
                lblStatus.ForeColor = ColorFromHex(AppConfig.COLOR_DANGER);
            }
            else
            {
                lblStatus.Text = "✅ Kết nối Supabase thành công!";
                lblStatus.ForeColor = ColorFromHex(AppConfig.COLOR_SUCCESS);
            }
        }

        // ── Đăng nhập ──
        private async void BtnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowStatus("Vui lòng nhập đầy đủ thông tin!", false);
                return;
            }

            SetLoading(true);
            var (success, message, user) = await _service.LoginAsync(username, password);
            SetLoading(false);

            if (success && user != null)
            {
                Session.CurrentUser = user;
                ShowStatus("Đăng nhập thành công!", true);

                // Mở MainForm
                await Task.Delay(500);
                var mainForm = new FormMain(_service);
                mainForm.Show();
                this.Hide();
                mainForm.FormClosed += (s, args) =>
                {
                    _ = _service.SetUserOnlineAsync(user.Id, false);
                    Application.Exit();
                };
            }
            else
            {
                ShowStatus(message, false);
            }
        }

        // ── Đăng ký ──
        private async void BtnRegister_Click(object sender, EventArgs e)
        {
            if (_isLoginMode)
            {
               
                SwitchMode(false);
                return;
            }

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string displayName = txtDisplayName.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)
                || string.IsNullOrEmpty(displayName))
            {
                ShowStatus("Vui lòng nhập đầy đủ thông tin!", false);
                return;
            }

            if (username.Length < 3 || username.Length > 30)
            {
                ShowStatus("Tên đăng nhập phải từ 3-30 ký tự!", false);
                return;
            }

            if (password.Length < 6)
            {
                ShowStatus("Mật khẩu phải ít nhất 6 ký tự!", false);
                return;
            }

            SetLoading(true);
            var (success, message, user) = await _service.RegisterAsync(
                username, password, displayName);
            SetLoading(false);

            if (success && user != null)
            {
                ShowStatus("Đăng ký thành công! Đang đăng nhập...", true);
                Session.CurrentUser = user;
                await Task.Delay(800);
                var mainForm = new FormMain(_service);
                mainForm.Show();
                this.Hide();
                mainForm.FormClosed += (s, args) =>
                {
                    _ = _service.SetUserOnlineAsync(user.Id, false);
                    Application.Exit();
                };
            }
            else
            {
                ShowStatus(message, false);
            }
        }

        private void BtnBackToLogin_Click(object sender, EventArgs e)
        {
            SwitchMode(true);
        }

        private void SwitchMode(bool loginMode)
        {
            _isLoginMode = loginMode;
            pnlDisplayName.Visible = !loginMode;
            btnBackToLogin.Visible = !loginMode;

            if (loginMode)
            {
                lblTitle.Text = "Đăng nhập";
                btnLogin.Text = "🔐  ĐĂNG NHẬP";
                btnRegister.Text = "📝  TẠO TÀI KHOẢN MỚI";
                this.Size = new Size(460, 580);
            }
            else
            {
                lblTitle.Text = "Tạo tài khoản";
                btnLogin.Text = "✅  HOÀN TẤT ĐĂNG KÝ";
                btnRegister.Text = "Đăng ký";
                this.Size = new Size(460, 640);
            }

            lblStatus.Text = "";
            txtPassword.Clear();
        }

        private void TxtPassword_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (_isLoginMode) BtnLogin_Click(sender, e);
                else BtnRegister_Click(sender, e);
            }
        }

        private void ShowStatus(string message, bool success)
        {
            lblStatus.Text = message;
            lblStatus.ForeColor = success
                ? ColorFromHex(AppConfig.COLOR_SUCCESS)
                : ColorFromHex(AppConfig.COLOR_DANGER);
        }

        private void SetLoading(bool loading)
        {
            btnLogin.Enabled = !loading;
            btnRegister.Enabled = !loading;
            txtUsername.Enabled = !loading;
            txtPassword.Enabled = !loading;
            if (loading)
                lblStatus.Text = "⏳ Đang xử lý...";
            lblStatus.ForeColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
        }

        public static Color ColorFromHex(string hex)
        {
            hex = hex.TrimStart('#');
            return Color.FromArgb(
                Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }
    }
}
