using System;
using System.Drawing;
using System.Windows.Forms;
using GroupChatApp.Models;

namespace GroupChatApp
{
    partial class FormMain
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlSidebar;
        private Panel pnlUserInfo;
        private Panel pnlAvatar;
        private Label lblUserName;
        private Label lblUserStatus;
        private Button btnLogout;
        private TabControl tabControl;
        private TabPage tabMyRooms;
        private TabPage tabDiscover;
        private ListView listMyRooms;
        private ListView listAllRooms;
        private Panel pnlRoomActions;
        private Button btnCreateRoom;
        private Button btnJoinRoom;
        private Button btnRefreshRooms;
        private Button btnLeaveRoom;
        private Button btnQuickJoin;

        private Panel pnlChatArea;
        private Panel pnlChatHeader;
        private Label lblChatTitle;
        private Label lblChatSubtitle;
        private Panel panelChat;
        private RichTextBox rtbChat;
        private Panel pnlInputArea;
        private TextBox txtMessage;
        private Button btnSend;
        private Button btnSendImage;
        private Button btnSendFile;
        private Button btnSendPrivate;
        private Label lblCharCount;

        private Panel pnlMemberSidebar;
        private Label lblMembersTitle;
        private ListView listMembers;
        private Button btnPrivateChat;
        private Button btnRefreshMembers;

        private Panel pnlStatusBar;
        private Label lblStatus;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            Color bg        = ColorFromHex(AppConfig.COLOR_PRIMARY);
            Color secondary = ColorFromHex(AppConfig.COLOR_SECONDARY);
            Color accent    = ColorFromHex(AppConfig.COLOR_ACCENT);
            Color accent2   = ColorFromHex(AppConfig.COLOR_ACCENT2);
            Color textColor = ColorFromHex(AppConfig.COLOR_TEXT);
            Color mutedColor= ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
            Color success   = ColorFromHex(AppConfig.COLOR_SUCCESS);

            this.SuspendLayout();

            // STATUS BAR
            pnlStatusBar = new Panel { Dock = DockStyle.Bottom, Height = 28,
                BackColor = ColorFromHex("#111320"), Padding = new Padding(10, 0, 10, 0) };
            lblStatus = new Label { Text = "Đang khởi động...", Dock = DockStyle.Fill,
                ForeColor = mutedColor, Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleLeft };
            pnlStatusBar.Controls.Add(lblStatus);

            // LEFT SIDEBAR
            pnlSidebar = new Panel { Dock = DockStyle.Left, Width = 260, BackColor = secondary };

            pnlUserInfo = new Panel { Dock = DockStyle.Top, Height = 70,
                BackColor = ColorFromHex("#1E2035"), Padding = new Padding(10) };

            pnlAvatar = new Panel { Size = new Size(42, 42), Location = new Point(10, 14), BackColor = accent };
            pnlAvatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(new SolidBrush(pnlAvatar.BackColor), 0, 0, pnlAvatar.Width - 1, pnlAvatar.Height - 1);
                string initial = (Session.CurrentUser?.DisplayName ?? "?").Substring(0, 1).ToUpper();
                var font = new Font("Segoe UI", 16f, FontStyle.Bold);
                var size = e.Graphics.MeasureString(initial, font);
                e.Graphics.DrawString(initial, font, Brushes.White,
                    (pnlAvatar.Width - size.Width) / 2, (pnlAvatar.Height - size.Height) / 2);
            };

            lblUserName = new Label { Text = "", Location = new Point(60, 12), Size = new Size(150, 22),
                ForeColor = textColor, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            lblUserStatus = new Label { Text = "● Online", Location = new Point(60, 35), Size = new Size(150, 18),
                ForeColor = success, Font = new Font("Segoe UI", 8f) };

            btnLogout = new Button { Text = "⏻", Location = new Point(220, 20), Size = new Size(30, 30),
                FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = mutedColor,
                Font = new Font("Segoe UI", 11f), Cursor = Cursors.Hand };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += BtnLogout_Click;

            pnlUserInfo.Controls.AddRange(new Control[] { pnlAvatar, lblUserName, lblUserStatus, btnLogout });

            pnlRoomActions = new Panel { Dock = DockStyle.Bottom, Height = 90,
                BackColor = secondary, Padding = new Padding(8) };

            btnCreateRoom = MakeButton("➕ Tạo Phòng", accent, Color.White, new Point(8, 8), new Size(115, 35));
            btnCreateRoom.Click += BtnCreateRoom_Click;
            btnJoinRoom = MakeButton("🚪 Vào Phòng", accent2, Color.Black, new Point(131, 8), new Size(115, 35));
            btnJoinRoom.Click += BtnJoinRoom_Click;
            btnLeaveRoom = MakeButton("❌ Rời Phòng", ColorFromHex(AppConfig.COLOR_DANGER), Color.White, new Point(8, 50), new Size(115, 32));
            btnLeaveRoom.Click += BtnLeaveRoom_Click;
            btnRefreshRooms = MakeButton("🔄 Làm Mới", ColorFromHex("#2D3052"), textColor, new Point(131, 50), new Size(115, 32));
            btnRefreshRooms.Click += BtnRefreshRooms_Click;
            pnlRoomActions.Controls.AddRange(new Control[] { btnCreateRoom, btnJoinRoom, btnLeaveRoom, btnRefreshRooms });

            tabControl = new TabControl { Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed,
                Font = new Font("Segoe UI", 9f), Padding = new Point(8, 4) };
            tabControl.DrawItem += (s, e) =>
            {
                bool sel = e.Index == tabControl.SelectedIndex;
                e.Graphics.FillRectangle(new SolidBrush(sel ? accent : secondary), e.Bounds);
                e.Graphics.DrawString(tabControl.TabPages[e.Index].Text,
                    new Font("Segoe UI", 9f, sel ? FontStyle.Bold : FontStyle.Regular),
                    new SolidBrush(sel ? Color.White : mutedColor), e.Bounds.X + 6, e.Bounds.Y + 5);
            };

            tabMyRooms = new TabPage("  💬 Phòng Của Tôi  ") { BackColor = secondary };
            listMyRooms = new ListView { Dock = DockStyle.Fill, View = View.Details,
                FullRowSelect = true, GridLines = false, HeaderStyle = ColumnHeaderStyle.None,
                BackColor = secondary, ForeColor = textColor, BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f) };
            listMyRooms.Columns.Add("Phòng", 175);
            listMyRooms.Columns.Add("Mã", 60);
            listMyRooms.SelectedIndexChanged += ListMyRooms_SelectedIndexChanged;
            tabMyRooms.Controls.Add(listMyRooms);

            tabDiscover = new TabPage("  🌐 Khám Phá  ") { BackColor = secondary };
            var pnlDiscAct = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = secondary, Padding = new Padding(5) };
            btnQuickJoin = MakeButton("⚡ Tham Gia Ngay", ColorFromHex(AppConfig.COLOR_SUCCESS), Color.White, new Point(0,0), new Size(0,0));
            btnQuickJoin.Dock = DockStyle.Fill;
            btnQuickJoin.Click += BtnQuickJoin_Click;
            pnlDiscAct.Controls.Add(btnQuickJoin);

            listAllRooms = new ListView { Dock = DockStyle.Fill, View = View.Details,
                FullRowSelect = true, GridLines = false, BackColor = secondary,
                ForeColor = textColor, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5f) };
            listAllRooms.Columns.Add("Tên phòng", 100);
            listAllRooms.Columns.Add("Mã", 60);
            listAllRooms.Columns.Add("Mô tả", 80);
            tabDiscover.Controls.Add(listAllRooms);
            tabDiscover.Controls.Add(pnlDiscAct);

            tabControl.TabPages.Add(tabMyRooms);
            tabControl.TabPages.Add(tabDiscover);

            pnlSidebar.Controls.Add(tabControl);
            pnlSidebar.Controls.Add(pnlRoomActions);
            pnlSidebar.Controls.Add(pnlUserInfo);

            var splitterLeft = new Splitter { Dock = DockStyle.Left, Width = 3, BackColor = ColorFromHex("#111320") };

            // RIGHT SIDEBAR
            pnlMemberSidebar = new Panel { Dock = DockStyle.Right, Width = 200, BackColor = secondary };
            lblMembersTitle = new Label { Text = "THÀNH VIÊN", Dock = DockStyle.Top, Height = 35,
                BackColor = ColorFromHex("#1E2035"), ForeColor = mutedColor,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };

            listMembers = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
                GridLines = false, HeaderStyle = ColumnHeaderStyle.None, BackColor = secondary,
                ForeColor = textColor, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9f) };
            listMembers.Columns.Add("Thành viên", 190);
            listMembers.DoubleClick += ListMembers_DoubleClick;

            var pnlMemberActions = new Panel { Dock = DockStyle.Bottom, Height = 75, BackColor = secondary, Padding = new Padding(8) };
            btnPrivateChat = MakeButton("💌 Nhắn Tin Riêng", ColorFromHex("#EC4899"), Color.White, new Point(0,0), new Size(0,0));
            btnPrivateChat.Dock = DockStyle.Top;
            btnPrivateChat.Height = 33;
            btnPrivateChat.Click += BtnPrivateChat_Click;

            btnRefreshMembers = MakeButton("🔄 Làm Mới", ColorFromHex("#2D3052"), textColor, new Point(0,0), new Size(0,0));
            btnRefreshMembers.Dock = DockStyle.Bottom;
            btnRefreshMembers.Height = 30;
            btnRefreshMembers.Click += BtnRefreshMembers_Click;

            pnlMemberActions.Controls.Add(btnPrivateChat);
            pnlMemberActions.Controls.Add(btnRefreshMembers);
            pnlMemberSidebar.Controls.Add(listMembers);
            pnlMemberSidebar.Controls.Add(pnlMemberActions);
            pnlMemberSidebar.Controls.Add(lblMembersTitle);

            var splitterRight = new Splitter { Dock = DockStyle.Right, Width = 3, BackColor = ColorFromHex("#111320") };

            // CENTER CHAT AREA
            pnlChatArea = new Panel { Dock = DockStyle.Fill, BackColor = bg };

            pnlChatHeader = new Panel { Dock = DockStyle.Top, Height = 60,
                BackColor = ColorFromHex("#1A1D35"), Padding = new Padding(15, 10, 15, 5) };
            lblChatTitle = new Label { Text = "Chọn một phòng để bắt đầu chat",
                Dock = DockStyle.Top, Height = 28, ForeColor = textColor,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold) };
            lblChatSubtitle = new Label { Text = "", Dock = DockStyle.Bottom, Height = 20,
                ForeColor = mutedColor, Font = new Font("Segoe UI", 8.5f) };
            pnlChatHeader.Controls.Add(lblChatTitle);
            pnlChatHeader.Controls.Add(lblChatSubtitle);

            panelChat = new Panel { Dock = DockStyle.Fill, BackColor = bg };
            rtbChat = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = bg,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 10f),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Padding = new Padding(10)
            };
            rtbChat.MouseUp += RtbChat_MouseUp;
            panelChat.Controls.Add(rtbChat);

            // INPUT AREA
            pnlInputArea = new Panel { Dock = DockStyle.Bottom, Height = 60,
                BackColor = secondary, Padding = new Padding(8, 10, 8, 10) };

            btnSendImage = new Button
            {
                Text = "🖼️",
                Size = new Size(40, 38),
                BackColor = ColorFromHex("#2D3052"),
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 13f),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnSendImage.FlatAppearance.BorderSize = 0;
            btnSendImage.Click += BtnSendImage_Click;
            btnSendImage.MouseEnter += (s, e) => btnSendImage.BackColor = ColorFromHex("#3D4070");
            btnSendImage.MouseLeave += (s, e) => btnSendImage.BackColor = ColorFromHex("#2D3052");
            var tip = new ToolTip();
            tip.SetToolTip(btnSendImage, "Gửi ảnh (JPG, PNG, GIF...)");

            btnSendFile = new Button
            {
                Text = "📎",
                Size = new Size(40, 38),
                BackColor = ColorFromHex("#2D3052"),
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 13f),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnSendFile.FlatAppearance.BorderSize = 0;
            btnSendFile.Click += BtnSendFile_Click;
            btnSendFile.MouseEnter += (s, e) => btnSendFile.BackColor = ColorFromHex("#3D4070");
            btnSendFile.MouseLeave += (s, e) => btnSendFile.BackColor = ColorFromHex("#2D3052");
            tip.SetToolTip(btnSendFile, "Gửi file (PDF, Word, ZIP...)");

            btnSendPrivate = new Button { Visible = false, Size = new Size(0, 0) };

            txtMessage = new TextBox
            {
                BackColor = ColorFromHex("#1A1D35"),
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                MaxLength = AppConfig.MAX_MESSAGE_LENGTH,
                PlaceholderText = "Nhập tin nhắn... (Enter để gửi)",
                Enabled = false
            };
            txtMessage.KeyPress += TxtMessage_KeyPress;

            btnSend = new Button
            {
                Text = "📨",
                Size = new Size(50, 38),
                BackColor = accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 14f),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnSend.FlatAppearance.BorderSize = 0;
            btnSend.Click += BtnSend_Click;
            btnSend.MouseEnter += (s, e) => btnSend.BackColor = Color.FromArgb(109, 40, 217);
            btnSend.MouseLeave += (s, e) => btnSend.BackColor = accent;

            lblCharCount = new Label
            {
                Text = "0/500", Size = new Size(48, 38), ForeColor = mutedColor,
                Font = new Font("Segoe UI", 8f), TextAlign = ContentAlignment.MiddleCenter
            };
            txtMessage.TextChanged += (s, e) =>
            {
                int len = txtMessage.Text.Length;
                lblCharCount.Text = $"{len}/{AppConfig.MAX_MESSAGE_LENGTH}";
                lblCharCount.ForeColor = len > 450 ? ColorFromHex(AppConfig.COLOR_DANGER) : mutedColor;
            };

            pnlInputArea.SizeChanged += (s, e) =>
            {
                int pad = 8;
                int h = 38;
                int top = (pnlInputArea.Height - h) / 2;
                int btnW = 42;
                int sendW = 52;
                int charW = 48;
                int totalW = pnlInputArea.Width - pad * 2;

                btnSendImage.Location = new Point(pad, top);
                btnSendImage.Size = new Size(btnW, h);
                btnSendFile.Location = new Point(pad + btnW + 4, top);
                btnSendFile.Size = new Size(btnW, h);

                int leftEdge = pad + btnW * 2 + 8;
                int txtW = totalW - btnW * 2 - 8 - charW - sendW - 12;
                txtMessage.Location = new Point(leftEdge, top);
                txtMessage.Size = new Size(txtW, h);
                lblCharCount.Location = new Point(leftEdge + txtW + 4, top);
                lblCharCount.Size = new Size(charW, h);
                btnSend.Location = new Point(leftEdge + txtW + 4 + charW + 4, top);
                btnSend.Size = new Size(sendW, h);
            };

            pnlInputArea.Controls.AddRange(new Control[]
                { btnSendImage, btnSendFile, txtMessage, lblCharCount, btnSend, btnSendPrivate });

            pnlChatArea.Controls.Add(panelChat);
            pnlChatArea.Controls.Add(pnlInputArea);
            pnlChatArea.Controls.Add(pnlChatHeader);

            this.Controls.Add(pnlChatArea);
            this.Controls.Add(splitterRight);
            this.Controls.Add(pnlMemberSidebar);
            this.Controls.Add(splitterLeft);
            this.Controls.Add(pnlSidebar);
            this.Controls.Add(pnlStatusBar);

            this.ResumeLayout(false);
        }

        private static Button MakeButton(string text, Color bg, Color fg, Point loc, Size sz)
        {
            var btn = new Button
            {
                Text = text, Location = loc, Size = sz,
                BackColor = bg, ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }
    }
}
