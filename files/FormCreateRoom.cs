using System;
using System.Drawing;
using System.Windows.Forms;

namespace GroupChatApp
{
    public partial class FormCreateRoom : Form
    {
        public string RoomName { get; private set; } = "";
        public string RoomDescription { get; private set; } = "";
        public bool IsPrivate { get; private set; } = false;
        public string? RoomPassword { get; private set; } = null;

        public FormCreateRoom()
        {
            InitializeComponent();
        }

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRoomName.Text))
            {
                lblError.Text = "Vui lòng nhập tên phòng!";
                lblError.ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER);
                return;
            }

            if (txtRoomName.Text.Length < 2 || txtRoomName.Text.Length > 50)
            {
                lblError.Text = "Tên phòng phải từ 2-50 ký tự!";
                lblError.ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER);
                return;
            }

            IsPrivate = chkPrivate.Checked;
            if (IsPrivate && string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblError.Text = "Phòng riêng tư cần có mật khẩu!";
                lblError.ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER);
                return;
            }

            RoomName = txtRoomName.Text.Trim();
            RoomDescription = txtDescription.Text.Trim();
            RoomPassword = IsPrivate ? txtPassword.Text : null;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void ChkPrivate_CheckedChanged(object sender, EventArgs e)
        {
            pnlPassword.Visible = chkPrivate.Checked;
            this.Height = chkPrivate.Checked ? 420 : 380;
        }

        private void InitializeComponent()
        {
            Color bg = FormLogin.ColorFromHex(AppConfig.COLOR_PRIMARY);
            Color secondary = FormLogin.ColorFromHex(AppConfig.COLOR_SECONDARY);
            Color accent = FormLogin.ColorFromHex(AppConfig.COLOR_ACCENT);
            Color textColor = FormLogin.ColorFromHex(AppConfig.COLOR_TEXT);
            Color mutedColor = FormLogin.ColorFromHex(AppConfig.COLOR_TEXT_MUTED);

            this.Text = "Tạo Phòng Chat Mới";
            this.Size = new Size(420, 380);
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
                BackColor = accent,
                Padding = new Padding(15, 12, 15, 8)
            };
            var lblHeader = new Label
            {
                Text = "➕ Tạo Phòng Chat Mới",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            pnlHeader.Controls.Add(lblHeader);

            // Room Name
            var lblNameHint = CreateLabel("TÊN PHÒNG *", mutedColor, new Point(20, 75));
            txtRoomName = CreateTextBox(secondary, textColor, new Point(20, 98), new Size(370, 36));
            txtRoomName.MaxLength = 50;
            txtRoomName.PlaceholderText = "VD: Nhóm Học Lập Trình...";

            // Description
            var lblDescHint = CreateLabel("MÔ TẢ PHÒNG", mutedColor, new Point(20, 148));
            txtDescription = CreateTextBox(secondary, textColor, new Point(20, 171), new Size(370, 36));
            txtDescription.MaxLength = 200;
            txtDescription.PlaceholderText = "Mô tả ngắn về phòng này...";

            // Private checkbox
            chkPrivate = new CheckBox
            {
                Text = "🔒 Phòng riêng tư (yêu cầu mật khẩu)",
                Location = new Point(20, 225),
                Size = new Size(370, 28),
                ForeColor = textColor,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand
            };
            chkPrivate.CheckedChanged += ChkPrivate_CheckedChanged;

            // Password panel (ẩn ban đầu)
            pnlPassword = new Panel
            {
                Location = new Point(20, 255),
                Size = new Size(370, 65),
                BackColor = bg,
                Visible = false
            };
            var lblPwHint = CreateLabel("MẬT KHẨU PHÒNG", mutedColor, new Point(0, 0));
            txtPassword = CreateTextBox(secondary, textColor, new Point(0, 23), new Size(370, 36));
            txtPassword.UseSystemPasswordChar = true;
            txtPassword.PlaceholderText = "Mật khẩu để vào phòng...";
            pnlPassword.Controls.Add(lblPwHint);
            pnlPassword.Controls.Add(txtPassword);

            // Error label
            lblError = new Label
            {
                Location = new Point(20, 260),
                Size = new Size(370, 25),
                ForeColor = FormLogin.ColorFromHex(AppConfig.COLOR_DANGER),
                Font = new Font("Segoe UI", 9f),
                Text = ""
            };

            // Buttons
            btnCreate = new Button
            {
                Text = "✅  TẠO PHÒNG",
                Location = new Point(20, 295),
                Size = new Size(175, 40),
                BackColor = accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCreate.FlatAppearance.BorderSize = 0;
            btnCreate.Click += BtnCreate_Click;

            btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(215, 295),
                Size = new Size(175, 40),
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
                pnlHeader, lblNameHint, txtRoomName,
                lblDescHint, txtDescription,
                chkPrivate, pnlPassword, lblError,
                btnCreate, btnCancel
            });
        }

        private static Label CreateLabel(string text, Color color, Point location)
            => new Label
            {
                Text = text,
                Location = location,
                Size = new Size(370, 20),
                ForeColor = color,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };

        private static TextBox CreateTextBox(Color bg, Color fg, Point location, Size size)
            => new TextBox
            {
                Location = location,
                Size = size,
                BackColor = bg,
                ForeColor = fg,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10.5f)
            };

        // Controls
        private TextBox txtRoomName = null!;
        private TextBox txtDescription = null!;
        private CheckBox chkPrivate = null!;
        private Panel pnlPassword = null!;
        private TextBox txtPassword = null!;
        private Label lblError = null!;
        private Button btnCreate = null!;
        private Button btnCancel = null!;
    }
}
