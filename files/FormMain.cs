using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using GroupChatApp.Models;
using GroupChatApp.Services;
using Newtonsoft.Json.Linq;
using ChatMessage = GroupChatApp.Models.ChatMessage;

namespace GroupChatApp
{
    public partial class FormMain : Form
    {
        private readonly SupabaseService _service;
        private List<Room> _myRooms = new();
        private Room? _currentRoom;
        private List<User> _roomMembers = new();
        private DateTime _lastMessageTime = DateTime.UtcNow.AddMinutes(-5);
        private System.Windows.Forms.Timer _pollTimer = null!;

        private User? _privateChatTarget;
        private DateTime _lastPrivateMsgTime = DateTime.UtcNow.AddMinutes(-5);
        private bool _isPrivateChatMode = false;

        private HashSet<string> _displayedMessageIds = new();
        private readonly List<(string url, string name, bool isImage)> _urlTags = new();

        public FormMain(SupabaseService service)
        {
            _service = service;
            InitializeComponent();
            SetupForm();
        }

        private void SetupForm()
        {
            this.Text = $"{AppConfig.APP_NAME} - {Session.CurrentUser?.DisplayName}";
            this.Size = new Size(1200, 750);
            this.MinimumSize = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ColorFromHex(AppConfig.COLOR_PRIMARY);

            lblUserName.Text = Session.CurrentUser?.DisplayName ?? "";
            lblUserStatus.Text = "● Đang online";
            lblUserStatus.ForeColor = ColorFromHex(AppConfig.COLOR_SUCCESS);
            if (Session.CurrentUser != null)
                pnlAvatar.BackColor = ColorFromHex(Session.CurrentUser.AvatarColor);

            _ = LoadInitialDataAsync();

            _pollTimer = new System.Windows.Forms.Timer
            {
                Interval = AppConfig.POLL_INTERVAL_MS,
                Enabled = false
            };
            _pollTimer.Tick += PollTimer_Tick;
            this.FormClosing += FormMain_FormClosing;
        }

        private async Task LoadInitialDataAsync()
        {
            ShowStatus("Đang tải dữ liệu...");
            await RefreshMyRoomsAsync();
            await RefreshAllRoomsAsync();
            ShowStatus("Sẵn sàng.");
        }

        private async Task RefreshMyRoomsAsync()
        {
            if (Session.CurrentUser == null) return;
            _myRooms = await _service.GetUserRoomsAsync(Session.CurrentUser.Id);
            if (this.IsDisposed) return;
            this.Invoke(() =>
            {
                listMyRooms.Items.Clear();
                foreach (var room in _myRooms)
                {
                    var item = new ListViewItem(room.DisplayName);
                    item.SubItems.Add(room.RoomCode);
                    item.Tag = room;
                    item.ForeColor = ColorFromHex(AppConfig.COLOR_TEXT);
                    item.BackColor = ColorFromHex(AppConfig.COLOR_SECONDARY);
                    listMyRooms.Items.Add(item);
                }
            });
        }

        private async Task RefreshAllRoomsAsync()
        {
            var allRooms = await _service.GetAllPublicRoomsAsync();
            if (this.IsDisposed) return;
            this.Invoke(() =>
            {
                listAllRooms.Items.Clear();
                foreach (var room in allRooms)
                {
                    var item = new ListViewItem(room.RoomName);
                    item.SubItems.Add(room.RoomCode);
                    item.SubItems.Add(room.Description);
                    item.Tag = room;
                    item.ForeColor = ColorFromHex(AppConfig.COLOR_TEXT);
                    item.BackColor = ColorFromHex(AppConfig.COLOR_SECONDARY);
                    listAllRooms.Items.Add(item);
                }
            });
        }

        private async void ListMyRooms_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listMyRooms.SelectedItems.Count == 0) return;
            var room = listMyRooms.SelectedItems[0].Tag as Room;
            if (room != null) await EnterRoomAsync(room);
        }

        private async Task EnterRoomAsync(Room room)
        {
            _pollTimer.Stop();
            _isPrivateChatMode = false;
            _privateChatTarget = null;
            _currentRoom = room;
            _displayedMessageIds.Clear();
            _lastMessageTime = DateTime.UtcNow.AddMinutes(-60);

            lblChatTitle.Text = $"💬 {room.RoomName}  [{room.RoomCode}]";
            lblChatSubtitle.Text = room.Description;
            txtMessage.Enabled = true;
            btnSend.Enabled = true;
            btnSendImage.Enabled = true;
            btnSendFile.Enabled = true;
            tabControl.SelectedTab = tabMyRooms;

            ClearChat();
            ShowStatus("Đang tải tin nhắn...");
            var messages = await _service.GetRoomMessagesAsync(room.Id, 50);
            foreach (var msg in messages)
            {
                _displayedMessageIds.Add(msg.Id);
                AppendMessage(msg);
            }
            if (messages.Count > 0) _lastMessageTime = messages[^1].SentAt;

            await RefreshMembersAsync();
            _pollTimer.Start();
            ShowStatus($"Phòng: {room.RoomName} • {_roomMembers.Count} thành viên");
        }

        private async Task RefreshMembersAsync()
        {
            if (_currentRoom == null) return;
            _roomMembers = await _service.GetOnlineUsersInRoomAsync(_currentRoom.Id);
            if (this.IsDisposed) return;
            this.Invoke(() =>
            {
                listMembers.Items.Clear();
                foreach (var member in _roomMembers)
                {
                    string status = member.IsOnline ? "●" : "○";
                    var item = new ListViewItem($"{status} {member.DisplayName}");
                    item.Tag = member;
                    item.ForeColor = member.IsOnline
                        ? ColorFromHex(AppConfig.COLOR_SUCCESS)
                        : ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
                    item.BackColor = ColorFromHex(AppConfig.COLOR_SECONDARY);
                    listMembers.Items.Add(item);
                }
            });
        }

        private async void BtnCreateRoom_Click(object sender, EventArgs e)
        {
            var dialog = new FormCreateRoom();
            if (dialog.ShowDialog() != DialogResult.OK) return;
            if (Session.CurrentUser == null) return;

            ShowStatus("Đang tạo phòng...");
            var (success, message, room) = await _service.CreateRoomAsync(
                dialog.RoomName, dialog.RoomDescription, Session.CurrentUser.Id,
                dialog.IsPrivate, dialog.RoomPassword);

            if (success && room != null)
            {
                MessageBox.Show($"✅ Tạo phòng thành công!\n\nMã phòng: {room.RoomCode}",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await RefreshMyRoomsAsync();
                await RefreshAllRoomsAsync();
                await EnterRoomAsync(room);
            }
            else MessageBox.Show(message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private async void BtnJoinRoom_Click(object sender, EventArgs e)
        {
            var dialog = new FormJoinRoom();
            if (dialog.ShowDialog() != DialogResult.OK) return;
            if (Session.CurrentUser == null) return;

            ShowStatus("Đang tham gia phòng...");
            var (success, message, room) = await _service.JoinRoomByCodeAsync(
                dialog.RoomCode, Session.CurrentUser.Id, dialog.RoomPassword);

            if (success && room != null)
            {
                MessageBox.Show($"✅ Tham gia phòng '{room.RoomName}' thành công!",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await RefreshMyRoomsAsync();
                await EnterRoomAsync(room);
            }
            else if (message.Contains("đã là thành viên") && room != null)
                await EnterRoomAsync(room);
            else
                MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private async void BtnQuickJoin_Click(object sender, EventArgs e)
        {
            if (listAllRooms.SelectedItems.Count == 0) return;
            var room = listAllRooms.SelectedItems[0].Tag as Room;
            if (room == null || Session.CurrentUser == null) return;

            var (success, message, joinedRoom) = await _service.JoinRoomByCodeAsync(
                room.RoomCode, Session.CurrentUser.Id);

            if ((success || message.Contains("đã là thành viên")) && joinedRoom != null)
            {
                await RefreshMyRoomsAsync();
                await EnterRoomAsync(joinedRoom);
            }
            else MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async void BtnLeaveRoom_Click(object sender, EventArgs e)
        {
            if (_currentRoom == null || Session.CurrentUser == null) return;
            var result = MessageBox.Show($"Bạn có chắc muốn rời phòng '{_currentRoom.RoomName}'?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;

            _pollTimer.Stop();
            await _service.LeaveRoomAsync(_currentRoom.Id, Session.CurrentUser.Id);
            _currentRoom = null;
            ClearChat();
            txtMessage.Enabled = false;
            btnSend.Enabled = false;
            btnSendImage.Enabled = false;
            btnSendFile.Enabled = false;
            lblChatTitle.Text = "Chọn một phòng để bắt đầu chat";
            lblChatSubtitle.Text = "";
            await RefreshMyRoomsAsync();
            ShowStatus("Đã rời phòng.");
        }

        
        private async void BtnSend_Click(object sender, EventArgs e) => await SendMessageAsync();

        private async void TxtMessage_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter && !ModifierKeys.HasFlag(Keys.Shift))
            {
                e.Handled = true;
                await SendMessageAsync();
            }
        }

        private async Task SendMessageAsync()
        {
            string content = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(content)) return;
            if (content.Length > AppConfig.MAX_MESSAGE_LENGTH)
            {
                ShowStatus($"Tin nhắn quá dài (tối đa {AppConfig.MAX_MESSAGE_LENGTH} ký tự)");
                return;
            }
            if (Session.CurrentUser == null) return;

            txtMessage.Clear();
            btnSend.Enabled = false;

            if (_isPrivateChatMode && _privateChatTarget != null)
            {
                var (success, msg) = await _service.SendPrivateMessageAsync(
                    Session.CurrentUser.Id, _privateChatTarget.Id,
                    Session.CurrentUser.DisplayName, _privateChatTarget.DisplayName, content);
                if (success && msg != null)
                {
                    _displayedMessageIds.Add(msg.Id);
                    AppendPrivateMessage(msg);
                    _lastPrivateMsgTime = msg.SentAt;
                }
            }
            else if (_currentRoom != null)
            {
                var (success, msg) = await _service.SendRoomMessageAsync(
                    _currentRoom.Id, Session.CurrentUser.Id,
                    Session.CurrentUser.DisplayName, content);
                if (success && msg != null)
                {
                    _displayedMessageIds.Add(msg.Id);
                    AppendMessage(msg);
                    _lastMessageTime = msg.SentAt;
                }
            }

            btnSend.Enabled = true;
            txtMessage.Focus();
        }

        
        private async void BtnSendImage_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Chọn ảnh để gửi",
                Filter = "Ảnh|*.jpg;*.jpeg;*.png;*.gif;*.webp;*.bmp|Tất cả|*.*"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                await SendFileInternalAsync(dlg.FileName);
        }

        private async void BtnSendFile_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Chọn file để gửi",
                Filter = "Tất cả file|*.*|PDF|*.pdf|Word|*.doc;*.docx|Excel|*.xls;*.xlsx|ZIP|*.zip;*.rar|Text|*.txt"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                await SendFileInternalAsync(dlg.FileName);
        }

        private async Task SendFileInternalAsync(string filePath)
        {
            if (Session.CurrentUser == null) return;
            if (_currentRoom == null && !_isPrivateChatMode)
            {
                MessageBox.Show("Vui lòng vào một phòng chat trước!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var fi = new FileInfo(filePath);
            if (fi.Length > 50 * 1024 * 1024)
            {
                MessageBox.Show("File quá lớn! Tối đa 50MB.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetSendButtonsEnabled(false);
            ShowStatus($"⏳ Đang upload {fi.Name} ({SupabaseService.FormatFileSize(fi.Length)})...");

            var (ok, url, err) = await _service.UploadFileAsync(filePath);
            if (!ok)
            {
                MessageBox.Show(
                    $"Upload thất bại!\n\n{err}\n\nKiểm tra bucket 'chat-files' trong Supabase Storage.",
                    "Lỗi Upload", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ShowStatus("❌ Upload thất bại.");
                SetSendButtonsEnabled(true);
                return;
            }

            string mimeType = SupabaseService.GetMimeType(filePath);

            if (_isPrivateChatMode && _privateChatTarget != null)
            {
                var (s, msg) = await _service.SendPrivateFileAsync(
                    Session.CurrentUser.Id, _privateChatTarget.Id,
                    Session.CurrentUser.DisplayName, _privateChatTarget.DisplayName,
                    url, fi.Name, fi.Length, mimeType);
                if (s && msg != null)
                {
                    _displayedMessageIds.Add(msg.Id);
                    AppendPrivateMessage(msg);
                    _lastPrivateMsgTime = msg.SentAt;
                }
            }
            else if (_currentRoom != null)
            {
                var (s, msg) = await _service.SendRoomFileAsync(
                    _currentRoom.Id, Session.CurrentUser.Id,
                    Session.CurrentUser.DisplayName,
                    url, fi.Name, fi.Length, mimeType);
                if (s && msg != null)
                {
                    _displayedMessageIds.Add(msg.Id);
                    AppendMessage(msg);
                    _lastMessageTime = msg.SentAt;
                }
            }

            ShowStatus($"✅ Đã gửi: {fi.Name}");
            SetSendButtonsEnabled(true);
            txtMessage.Focus();
        }

        private void SetSendButtonsEnabled(bool enabled)
        {
            btnSend.Enabled = enabled;
            btnSendImage.Enabled = enabled;
            btnSendFile.Enabled = enabled;
        }

      
        private void ListMembers_DoubleClick(object sender, EventArgs e)
        {
            if (listMembers.SelectedItems.Count == 0) return;
            var user = listMembers.SelectedItems[0].Tag as User;
            if (user == null || user.Id == Session.CurrentUser?.Id) return;
            OpenPrivateChat(user);
        }

        private void BtnPrivateChat_Click(object sender, EventArgs e)
        {
            if (listMembers.SelectedItems.Count == 0)
            {
                MessageBox.Show("Hãy chọn một thành viên trước!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var user = listMembers.SelectedItems[0].Tag as User;
            if (user == null || user.Id == Session.CurrentUser?.Id)
            {
                MessageBox.Show("Không thể chat riêng với chính mình!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenPrivateChat(user);
        }

        private async void OpenPrivateChat(User targetUser)
        {
            _pollTimer.Stop();
            _isPrivateChatMode = true;
            _privateChatTarget = targetUser;
            _displayedMessageIds.Clear();
            _lastPrivateMsgTime = DateTime.UtcNow.AddMinutes(-60);

            lblChatTitle.Text = $"💌 Chat riêng với {targetUser.DisplayName}";
            lblChatSubtitle.Text = $"@{targetUser.Username}";
            txtMessage.Enabled = true;
            btnSend.Enabled = true;
            btnSendImage.Enabled = true;
            btnSendFile.Enabled = true;

            ClearChat();
            AppendSystemLine($"─── Trò chuyện riêng với {targetUser.DisplayName} ───");

            if (Session.CurrentUser == null) return;

            var messages = await _service.GetPrivateMessagesAsync(
                Session.CurrentUser.Id, targetUser.Id, 50);
            foreach (var msg in messages)
            {
                _displayedMessageIds.Add(msg.Id);
                AppendPrivateMessage(msg);
            }
            if (messages.Count > 0) _lastPrivateMsgTime = messages[^1].SentAt;

            _pollTimer.Start();
            ShowStatus($"Chat riêng với {targetUser.DisplayName}");
        }

        private async void PollTimer_Tick(object? sender, EventArgs e)
        {
            _pollTimer.Stop();
            try
            {
                if (_isPrivateChatMode && _privateChatTarget != null && Session.CurrentUser != null)
                {
                    var newMsgs = await _service.GetNewPrivateMessagesAsync(
                        Session.CurrentUser.Id, _privateChatTarget.Id, _lastPrivateMsgTime);
                    foreach (var msg in newMsgs)
                    {
                        if (_displayedMessageIds.Contains(msg.Id)) continue;
                        _displayedMessageIds.Add(msg.Id);
                        this.Invoke(() => AppendPrivateMessage(msg));
                        _lastPrivateMsgTime = msg.SentAt;
                    }
                }
                else if (_currentRoom != null)
                {
                    var newMsgs = await _service.GetNewMessagesAsync(_currentRoom.Id, _lastMessageTime);
                    foreach (var msg in newMsgs)
                    {
                        if (_displayedMessageIds.Contains(msg.Id)) continue;
                        _displayedMessageIds.Add(msg.Id);
                        this.Invoke(() => AppendMessage(msg));
                        _lastMessageTime = msg.SentAt;
                    }
                }
            }
            catch { }
            finally { if (!this.IsDisposed) _pollTimer.Start(); }
        }

       
        private void AppendMessage(ChatMessage msg)
        {
            bool isMe = msg.SenderId == Session.CurrentUser?.Id;

            rtbChat.SelectionStart = rtbChat.TextLength;
            rtbChat.SelectionLength = 0;

            if (msg.IsSystem)
            {
                rtbChat.SelectionAlignment = HorizontalAlignment.Center;
                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
                rtbChat.SelectionFont = new Font("Segoe UI", 8.5f, FontStyle.Italic);
                rtbChat.AppendText($"\n── {msg.Content} ──\n");
                return;
            }

            // Header
            rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            rtbChat.SelectionColor = isMe
                ? ColorFromHex(AppConfig.COLOR_ACCENT2)
                : ColorFromHex(AppConfig.COLOR_ACCENT);
            rtbChat.SelectionFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            rtbChat.AppendText($"\n{(isMe ? "Bạn" : msg.SenderName)}  {msg.TimeDisplay}\n");

            if (msg.MessageType == "image")
                AppendImageMessage(msg.Content, isMe);
            else if (msg.MessageType == "file")
                AppendFileMessage(msg.Content, isMe);
            else
            {
                rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT);
                rtbChat.SelectionFont = new Font("Segoe UI", 10f);
                rtbChat.AppendText($"{msg.Content}\n");
            }

            rtbChat.ScrollToCaret();
        }

        private void AppendPrivateMessage(PrivateMessage msg)
        {
            bool isMe = msg.SenderId == Session.CurrentUser?.Id;

            rtbChat.SelectionStart = rtbChat.TextLength;
            rtbChat.SelectionLength = 0;
            rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;

            rtbChat.SelectionColor = isMe ? ColorFromHex("#F59E0B") : ColorFromHex("#EC4899");
            rtbChat.SelectionFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            rtbChat.AppendText($"\n{(isMe ? "Bạn" : msg.SenderName)}  {msg.TimeDisplay}\n");

            bool isFileMeta = false;
            try
            {
                var j = JObject.Parse(msg.Content);
                if (j["url"] != null)
                {
                    isFileMeta = true;
                    bool isImg = j["is_image"]?.Value<bool>() ?? false;
                    if (isImg) AppendImageMessage(msg.Content, isMe);
                    else AppendFileMessage(msg.Content, isMe);
                }
            }
            catch { }

            if (!isFileMeta)
            {
                rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT);
                rtbChat.SelectionFont = new Font("Segoe UI", 10f);
                rtbChat.AppendText($"{msg.Content}\n");
            }

            rtbChat.ScrollToCaret();
        }

        private void AppendImageMessage(string jsonContent, bool isMe)
        {
            try
            {
                var j = JObject.Parse(jsonContent);
                string url = j["url"]?.ToString() ?? "";
                string name = j["name"]?.ToString() ?? "ảnh";
                long size = j["size"]?.Value<long>() ?? 0;

                rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                rtbChat.SelectionColor = ColorFromHex("#06B6D4");
                rtbChat.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Underline);
                rtbChat.AppendText($"🖼️ {name}");

                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
                rtbChat.SelectionFont = new Font("Segoe UI", 8f);
                rtbChat.AppendText($"  ({SupabaseService.FormatFileSize(size)})\n");

                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
                rtbChat.SelectionFont = new Font("Segoe UI", 8f, FontStyle.Italic);
                rtbChat.AppendText("  [Click phải → Mở ảnh]\n");

                _urlTags.Add((url, name, true));
            }
            catch
            {
                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT);
                rtbChat.SelectionFont = new Font("Segoe UI", 10f);
                rtbChat.AppendText("🖼️ [Ảnh]\n");
            }
        }

        private void AppendFileMessage(string jsonContent, bool isMe)
        {
            try
            {
                var j = JObject.Parse(jsonContent);
                string url = j["url"]?.ToString() ?? "";
                string name = j["name"]?.ToString() ?? "file";
                long size = j["size"]?.Value<long>() ?? 0;
                string mime = j["mime"]?.ToString() ?? "";

                string icon = GetFileIcon(mime, name);

                rtbChat.SelectionAlignment = isMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                rtbChat.SelectionColor = ColorFromHex("#F59E0B");
                rtbChat.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                rtbChat.AppendText($"{icon} {name}\n");

                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
                rtbChat.SelectionFont = new Font("Segoe UI", 8.5f);
                rtbChat.AppendText($"  📦 {SupabaseService.FormatFileSize(size)}\n");

                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_ACCENT2);
                rtbChat.SelectionFont = new Font("Segoe UI", 8.5f, FontStyle.Underline);
                rtbChat.AppendText("  [Click phải → Tải xuống]\n");

                _urlTags.Add((url, name, false));
            }
            catch
            {
                rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT);
                rtbChat.SelectionFont = new Font("Segoe UI", 10f);
                rtbChat.AppendText("📎 [File]\n");
            }
        }

        private void RtbChat_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || _urlTags.Count == 0) return;

            var ctxMenu = new ContextMenuStrip();
            ctxMenu.BackColor = ColorFromHex(AppConfig.COLOR_SECONDARY);
            ctxMenu.ForeColor = ColorFromHex(AppConfig.COLOR_TEXT);

            int start = Math.Max(0, _urlTags.Count - 5);
            for (int i = _urlTags.Count - 1; i >= start; i--)
            {
                var (url, name, isImage) = _urlTags[i];
                string label = isImage ? $"🖼️ Mở ảnh: {name}" : $"⬇️ Tải file: {name}";
                var cu = url; var cn = name; var ci = isImage;
                var item = new ToolStripMenuItem(label);
                item.Click += (s, ev) => OpenOrDownloadFile(cu, cn, ci);
                ctxMenu.Items.Add(item);
            }

            ctxMenu.Items.Add(new ToolStripSeparator());
            var copyItem = new ToolStripMenuItem("📋 Copy text");
            copyItem.Click += (s, ev) =>
            {
                if (!string.IsNullOrEmpty(rtbChat.SelectedText))
                    Clipboard.SetText(rtbChat.SelectedText);
            };
            ctxMenu.Items.Add(copyItem);
            ctxMenu.Show(rtbChat, e.Location);
        }

        private void OpenOrDownloadFile(string url, string name, bool isImage)
        {
            try
            {
                if (isImage)
                    new FormImageViewer(url, name).Show();
                else
                {
                    using var dlg = new SaveFileDialog { FileName = name, Title = "Lưu file" };
                    if (dlg.ShowDialog() == DialogResult.OK)
                        _ = DownloadFileAsync(url, dlg.FileName, name);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task DownloadFileAsync(string url, string savePath, string name)
        {
            try
            {
                ShowStatus($"⏳ Đang tải {name}...");
                using var client = new System.Net.Http.HttpClient();
                var bytes = await client.GetByteArrayAsync(url);
                await File.WriteAllBytesAsync(savePath, bytes);
                ShowStatus($"✅ Đã tải: {name}");
                MessageBox.Show($"Đã lưu file tại:\n{savePath}", "Tải xuống thành công",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ShowStatus("❌ Tải thất bại.");
                MessageBox.Show($"Lỗi tải file: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GetFileIcon(string mime, string name)
        {
            if (mime.Contains("pdf")) return "📄";
            if (mime.Contains("word") || name.EndsWith(".doc") || name.EndsWith(".docx")) return "📝";
            if (mime.Contains("excel") || name.EndsWith(".xls") || name.EndsWith(".xlsx")) return "📊";
            if (mime.Contains("zip") || mime.Contains("rar")) return "🗜️";
            if (mime.Contains("video")) return "🎬";
            if (mime.Contains("audio")) return "🎵";
            if (mime.Contains("text")) return "📃";
            return "📎";
        }

        private void AppendSystemLine(string text)
        {
            rtbChat.SelectionStart = rtbChat.TextLength;
            rtbChat.SelectionAlignment = HorizontalAlignment.Center;
            rtbChat.SelectionColor = ColorFromHex(AppConfig.COLOR_TEXT_MUTED);
            rtbChat.SelectionFont = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            rtbChat.AppendText($"\n{text}\n");
        }

        private void ClearChat()
        {
            rtbChat.Clear();
            _urlTags.Clear();
            rtbChat.BackColor = ColorFromHex(AppConfig.COLOR_PRIMARY);
            rtbChat.ForeColor = ColorFromHex(AppConfig.COLOR_TEXT);
        }

        private void ShowStatus(string msg)
        {
            if (!this.IsDisposed)
            {
                try
                {
                    if (this.InvokeRequired) this.Invoke(() => lblStatus.Text = msg);
                    else lblStatus.Text = msg;
                }
                catch { }
            }
        }

        private void BtnRefreshRooms_Click(object sender, EventArgs e)
        {
            _ = RefreshMyRoomsAsync();
            _ = RefreshAllRoomsAsync();
        }

        private void BtnRefreshMembers_Click(object sender, EventArgs e) => _ = RefreshMembersAsync();

        private void FormMain_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _pollTimer.Stop();
            if (Session.CurrentUser != null)
                _ = _service.SetUserOnlineAsync(Session.CurrentUser.Id, false);
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _pollTimer.Stop();
            if (Session.CurrentUser != null)
                _ = _service.SetUserOnlineAsync(Session.CurrentUser.Id, false);
            Session.Clear();
            new FormLogin().Show();
            this.Close();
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
