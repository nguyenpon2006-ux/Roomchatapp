using System;
using System.Drawing;
using System.Windows.Forms;

namespace GroupChatApp
{
    public partial class FormJoinRoom : Form
    {
        public string RoomCode { get; private set; } = "";
        public string? RoomPassword { get; private set; } = null;

        public FormJoinRoom()
        {
            InitializeComponent();
        }

        private void BtnJoin_Click(object sender, EventArgs e)
        {
            string code = txtRoomCode.Text.Trim().ToUpper();
            if (string.IsNullOrEmpty(code) || code.Length < 4)
            {
                lblError.Text = "Vui lòng nhập mã phòng hợp lệ!";
                lblError.ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER);
                return;
            }

            RoomCode = code;
            RoomPassword = string.IsNullOrWhiteSpace(txtPassword.Text)
                ? null : txtPassword.Text;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void TxtRoomCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
                BtnJoin_Click(sender, e);
        }

        private void InitializeComponent()
        {
            Color bg = FormLogin.ColorFromHex(AppConfig.COLOR_PRIMARY);
            Color secondary = FormLogin.ColorFromHex(AppConfig.COLOR_SECONDARY);
            Color accent2 = FormLogin.ColorFromHex(AppConfig.COLOR_ACCENT2);
            Color textColor = FormLogin.ColorFromHex(AppConfig.COLOR_TEXT);
            Color mutedColor = FormLogin.ColorFromHex(AppConfig.COLOR_TEXT_MUTED);

            this.Text = "Tham Gia Phòng Chat";
            this.Size = new Size(420, 360);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = bg;
            this.Font = new Font("Segoe UI", 9.5f);

            // Header
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 55,
                BackColor = accent2,
                Padding = new Padding(15, 12, 15, 8)
            };
            var lblHeader = new Label
            {
                Text = "🚪 Tham Gia Phòng Chat",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            pnlHeader.Controls.Add(lblHeader);

            // Room Code input
            var lblCodeHint = new Label
            {
                Text = "MÃ PHÒNG *",
                Location = new Point(20, 78),
                Size = new Size(370, 20),
                ForeColor = mutedColor,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };

            txtRoomCode = new TextBox
            {
                Location = new Point(20, 101),
                Size = new Size(370, 45),
                BackColor = secondary,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                MaxLength = 10,
                CharacterCasing = CharacterCasing.Upper,
                PlaceholderText = "XXXXXX",
                TextAlign = HorizontalAlignment.Center
            };
            txtRoomCode.KeyPress += TxtRoomCode_KeyPress;

            var lblInfo = new Label
            {
                Text = "💡 Nhập mã 6 ký tự được chia sẻ từ chủ phòng",
                Location = new Point(20, 155),
                Size = new Size(370, 22),
                ForeColor = mutedColor,
                Font = new Font("Segoe UI", 9f, FontStyle.Italic)
            };

            // Password (optional)
            var lblPwHint = new Label
            {
                Text = "MẬT KHẨU PHÒNG (nếu có)",
                Location = new Point(20, 190),
                Size = new Size(370, 20),
                ForeColor = mutedColor,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };

            txtPassword = new TextBox
            {
                Location = new Point(20, 213),
                Size = new Size(370, 36),
                BackColor = secondary,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                UseSystemPasswordChar = true,
                PlaceholderText = "Để trống nếu phòng không có mật khẩu"
            };

            // Error
            lblError = new Label
            {
                Location = new Point(20, 258),
                Size = new Size(370, 25),
                ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER),
                Font = new Font("Segoe UI", 9f),
                Text = ""
            };

            // Buttons
            btnJoin = new Button
            {
                Text = "⚡  THAM GIA PHÒNG",
                Location = new Point(20, 278),
                Size = new Size(175, 42),
                BackColor = accent2,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnJoin.FlatAppearance.BorderSize = 0;
            btnJoin.Click += BtnJoin_Click;

            btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(215, 278),
                Size = new Size(175, 42),
                BackColor = secondary,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 80);
            btnCancel.Click += BtnCancel_Click;

            this.Controls.AddRange(new Control[]
            {
                pnlHeader, lblCodeHint, txtRoomCode, lblInfo,
                lblPwHint, txtPassword, lblError, btnJoin, btnCancel
            });
        }

        // Controls
        private TextBox txtRoomCode = null!;
        private TextBox txtPassword = null!;
        private Label lblError = null!;
        private Button btnJoin = null!;
        private Button btnCancel = null!;
    }
}
