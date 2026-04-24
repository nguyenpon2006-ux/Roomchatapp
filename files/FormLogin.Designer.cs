using System;
using System.Drawing;
using System.Windows.Forms;

namespace GroupChatApp
{
    partial class FormLogin
    {
        private System.ComponentModel.IContainer components = null;

        // Controls
        private Panel pnlHeader;
        private Label lblAppName;
        private Label lblSubtitle;
        private Panel pnlBody;
        private Label lblTitle;
        private Label lblUsernameHint;
        private TextBox txtUsername;
        private Label lblPasswordHint;
        private TextBox txtPassword;
        private Panel pnlDisplayName;
        private Label lblDisplayNameHint;
        private TextBox txtDisplayName;
        private Button btnLogin;
        private Button btnRegister;
        private Button btnBackToLogin;
        private Label lblStatus;
        private Panel pnlDivider;
        private Label lblVersion;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            Color bg = ColorFromHex(AppConfig.COLOR_PRIMARY);
            Color secondary = ColorFromHex(AppConfig.COLOR_SECONDARY);
            Color accent = ColorFromHex(AppConfig.COLOR_ACCENT);
            Color textColor = ColorFromHex(AppConfig.COLOR_TEXT);
            Color mutedColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
            Color success = ColorFromHex(AppConfig.COLOR_SUCCESS);

            // ── Header Panel ───
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                BackColor = accent,
                Padding = new Padding(30, 20, 30, 20)
            };

            lblAppName = new Label
            {
                Text = "💬 " + AppConfig.APP_NAME,
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.BottomLeft
            };

            lblSubtitle = new Label
            {
                Text = "Kết nối - Chia sẻ - Trò chuyện",
                Font = new Font("Segoe UI", 10f, FontStyle.Italic),
                ForeColor = Color.FromArgb(200, 255, 255, 255),
                AutoSize = false,
                Dock = DockStyle.Bottom,
                Height = 30,
                TextAlign = ContentAlignment.TopLeft
            };

            pnlHeader.Controls.Add(lblAppName);
            pnlHeader.Controls.Add(lblSubtitle);

            // ── Body Panel ───
            pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = bg,
                Padding = new Padding(40, 20, 40, 20)
            };

            lblTitle = new Label
            {
                Text = "Đăng nhập",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = textColor,
                AutoSize = false,
                Location = new Point(40, 20),
                Size = new Size(380, 40)
            };

            // Username
            lblUsernameHint = new Label
            {
                Text = "TÊN ĐĂNG NHẬP",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = mutedColor,
                AutoSize = false,
                Location = new Point(40, 75),
                Size = new Size(380, 20)
            };

            txtUsername = new TextBox
            {
                Location = new Point(40, 98),
                Size = new Size(380, 35),
                BackColor = secondary,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                MaxLength = 50
            };

            // Password
            lblPasswordHint = new Label
            {
                Text = "MẬT KHẨU",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = mutedColor,
                AutoSize = false,
                Location = new Point(40, 148),
                Size = new Size(380, 20)
            };

            txtPassword = new TextBox
            {
                Location = new Point(40, 171),
                Size = new Size(380, 35),
                BackColor = secondary,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                UseSystemPasswordChar = true,
                MaxLength = 100
            };
            txtPassword.KeyPress += TxtPassword_KeyPress;

            // Display Name (chỉ hiện khi đăng ký)
            pnlDisplayName = new Panel
            {
                Location = new Point(40, 220),
                Size = new Size(380, 70),
                BackColor = bg,
                Visible = false
            };

            lblDisplayNameHint = new Label
            {
                Text = "TÊN HIỂN THỊ",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = mutedColor,
                AutoSize = false,
                Location = new Point(0, 0),
                Size = new Size(380, 20)
            };

            txtDisplayName = new TextBox
            {
                Location = new Point(0, 23),
                Size = new Size(380, 35),
                BackColor = secondary,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                MaxLength = 100
            };

            pnlDisplayName.Controls.Add(lblDisplayNameHint);
            pnlDisplayName.Controls.Add(txtDisplayName);

            // Divider
            pnlDivider = new Panel
            {
                Location = new Point(40, 230),
                Size = new Size(380, 1),
                BackColor = secondary
            };

            // Buttons
            btnLogin = new Button
            {
                Text = "🔐  ĐĂNG NHẬP",
                Location = new Point(40, 255),
                Size = new Size(380, 45),
                BackColor = accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;
            btnLogin.MouseEnter += (s, e) => btnLogin.BackColor = Color.FromArgb(109, 40, 217);
            btnLogin.MouseLeave += (s, e) => btnLogin.BackColor = accent;

            btnRegister = new Button
            {
                Text = "📝  TẠO TÀI KHOẢN MỚI",
                Location = new Point(40, 310),
                Size = new Size(380, 45),
                BackColor = secondary,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f),
                Cursor = Cursors.Hand
            };
            btnRegister.FlatAppearance.BorderSize = 1;
            btnRegister.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 80);
            btnRegister.Click += BtnRegister_Click;
            btnRegister.MouseEnter += (s, e) => btnRegister.BackColor = Color.FromArgb(45, 45, 65);
            btnRegister.MouseLeave += (s, e) => btnRegister.BackColor = secondary;

            btnBackToLogin = new Button
            {
                Text = "← Quay lại đăng nhập",
                Location = new Point(40, 365),
                Size = new Size(380, 32),
                BackColor = bg,
                ForeColor = mutedColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnBackToLogin.FlatAppearance.BorderSize = 0;
            btnBackToLogin.Click += BtnBackToLogin_Click;

            // Status label
            lblStatus = new Label
            {
                Text = "🔌 Đang kiểm tra kết nối...",
                Location = new Point(40, 410),
                Size = new Size(380, 40),
                ForeColor = mutedColor,
                Font = new Font("Segoe UI", 9f),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };

            // Version label
            lblVersion = new Label
            {
                Text = $"v{AppConfig.APP_VERSION} - Môn Lập Trình Mạng",
                Location = new Point(40, 460),
                Size = new Size(380, 25),
                ForeColor = Color.FromArgb(60, 100, 100, 100),
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false
            };

            // Add controls to body
            pnlBody.Controls.Add(lblTitle);
            pnlBody.Controls.Add(lblUsernameHint);
            pnlBody.Controls.Add(txtUsername);
            pnlBody.Controls.Add(lblPasswordHint);
            pnlBody.Controls.Add(txtPassword);
            pnlBody.Controls.Add(pnlDisplayName);
            pnlBody.Controls.Add(pnlDivider);
            pnlBody.Controls.Add(btnLogin);
            pnlBody.Controls.Add(btnRegister);
            pnlBody.Controls.Add(btnBackToLogin);
            pnlBody.Controls.Add(lblStatus);
            pnlBody.Controls.Add(lblVersion);

            // Add to form
            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlHeader);

            this.ResumeLayout(false);
        }
    }
}
