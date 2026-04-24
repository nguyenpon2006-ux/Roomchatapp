using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using GroupChatApp.Models;
using BCrypt.Net;
using ChatMessage = GroupChatApp.Models.ChatMessage;

namespace GroupChatApp.Services
{
    public class SupabaseService
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl;
        private readonly string _apiKey;

        // Tên bucket Supabase Storage (tạo trong Dashboard > Storage)
        private const string BUCKET_NAME = "chat-files";

        public SupabaseService()
        {
            _baseUrl = AppConfig.SUPABASE_URL;
            _apiKey = AppConfig.SUPABASE_ANON_KEY;

            _http = new HttpClient();
            _http.DefaultRequestHeaders.Add("apikey", _apiKey);
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
            _http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            _http.Timeout = TimeSpan.FromSeconds(60);
        }

        
        private string RestUrl(string table, string? query = null)
            => $"{_baseUrl}/rest/v1/{table}{(query != null ? "?" + query : "")}";

        private string StorageUrl(string path)
            => $"{_baseUrl}/storage/v1/object/{BUCKET_NAME}/{path}";

        private string StoragePublicUrl(string path)
            => $"{_baseUrl}/storage/v1/object/public/{BUCKET_NAME}/{path}";

        private async Task<string> GetAsync(string table, string query)
        {
            var response = await _http.GetAsync(RestUrl(table, query));
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        private async Task<string> PostAsync(string table, object data)
        {
            var json = JsonConvert.SerializeObject(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var request = new HttpRequestMessage(HttpMethod.Post, RestUrl(table));
            request.Headers.Add("Prefer", "return=representation");
            request.Content = content;
            var response = await _http.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        private async Task<bool> PatchAsync(string table, string query, object data)
        {
            var json = JsonConvert.SerializeObject(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var request = new HttpRequestMessage(new HttpMethod("PATCH"), RestUrl(table, query));
            request.Content = content;
            var response = await _http.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        private async Task<bool> DeleteAsync(string table, string query)
        {
            var response = await _http.DeleteAsync(RestUrl(table, query));
            return response.IsSuccessStatusCode;
        }


        public async Task<(bool success, string url, string error)> UploadFileAsync(string localPath)
        {
            try
            {
                var fi = new FileInfo(localPath);
                if (!fi.Exists)
                    return (false, "", "File không tồn tại!");

                string userId = Session.CurrentUser?.Id ?? "anon";
                string timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
                string safeName = SanitizeFileName(fi.Name);
                string storagePath = $"{userId}/{timestamp}_{safeName}";

                byte[] fileBytes = await File.ReadAllBytesAsync(localPath);
                string mimeType = GetMimeType(localPath);

                using var uploadClient = new HttpClient();
                uploadClient.DefaultRequestHeaders.Add("apikey", _apiKey);
                uploadClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
                uploadClient.Timeout = TimeSpan.FromSeconds(120);

                var uploadContent = new ByteArrayContent(fileBytes);
                uploadContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);

                var uploadResponse = await uploadClient.PostAsync(
                    StorageUrl(storagePath), uploadContent);

                if (!uploadResponse.IsSuccessStatusCode)
                {
                    string errBody = await uploadResponse.Content.ReadAsStringAsync();
                    return (false, "", $"Upload lỗi {uploadResponse.StatusCode}: {errBody}");
                }

                string publicUrl = StoragePublicUrl(storagePath);
                return (true, publicUrl, "");
            }
            catch (Exception ex)
            {
                return (false, "", ex.Message);
            }
        }

        public static bool IsImageFile(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLower();
            return ext is ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp";
        }

        public static string GetMimeType(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLower();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png"  => "image/png",
                ".gif"  => "image/gif",
                ".webp" => "image/webp",
                ".bmp"  => "image/bmp",
                ".pdf"  => "application/pdf",
                ".doc"  => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls"  => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".zip"  => "application/zip",
                ".rar"  => "application/x-rar-compressed",
                ".mp4"  => "video/mp4",
                ".txt"  => "text/plain",
                _ => "application/octet-stream"
            };
        }

        public static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
            return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }

        public async Task<(bool success, ChatMessage? msg)> SendRoomFileAsync(
            string roomId, string senderId, string senderName,
            string fileUrl, string fileName, long fileSize, string mimeType)
        {
            try
            {
                bool isImage = mimeType.StartsWith("image/");
                string msgType = isImage ? "image" : "file";
                var fileInfo = new { url = fileUrl, name = fileName, size = fileSize, mime = mimeType, is_image = isImage };
                string content = JsonConvert.SerializeObject(fileInfo);

                var result = await PostAsync("messages", new
                {
                    room_id = roomId,
                    sender_id = senderId,
                    sender_name = senderName,
                    content = content,
                    message_type = msgType
                });

                var msgs = JsonConvert.DeserializeObject<List<ChatMessage>>(result);
                return (true, msgs?.Count > 0 ? msgs[0] : null);
            }
            catch { return (false, null); }
        }

        public async Task<(bool success, PrivateMessage? msg)> SendPrivateFileAsync(
            string senderId, string receiverId,
            string senderName, string receiverName,
            string fileUrl, string fileName, long fileSize, string mimeType)
        {
            try
            {
                bool isImage = mimeType.StartsWith("image/");
                var fileInfo = new { url = fileUrl, name = fileName, size = fileSize, mime = mimeType, is_image = isImage };
                string content = JsonConvert.SerializeObject(fileInfo);

                var result = await PostAsync("private_messages", new
                {
                    sender_id = senderId,
                    receiver_id = receiverId,
                    sender_name = senderName,
                    receiver_name = receiverName,
                    content = content
                });

                var msgs = JsonConvert.DeserializeObject<List<PrivateMessage>>(result);
                return (true, msgs?.Count > 0 ? msgs[0] : null);
            }
            catch { return (false, null); }
        }



        public async Task<(bool success, string message, User? user)> RegisterAsync(
            string username, string password, string displayName)
        {
            try
            {
                var existing = await GetAsync("users",
                    $"username=eq.{Uri.EscapeDataString(username)}&select=id");
                if (JArray.Parse(existing).Count > 0)
                    return (false, "Tên đăng nhập đã được sử dụng!", null);

                string hash = BCrypt.Net.BCrypt.HashPassword(password, 12);
                string[] colors = { "#7C3AED", "#06B6D4", "#10B981", "#F59E0B",
                                    "#EF4444", "#EC4899", "#8B5CF6", "#3B82F6" };
                string color = colors[new Random().Next(colors.Length)];

                var result = await PostAsync("users", new
                {
                    username = username.ToLower().Trim(),
                    password_hash = hash,
                    display_name = displayName.Trim(),
                    avatar_color = color,
                    is_online = true
                });

                var users = JsonConvert.DeserializeObject<List<User>>(result);
                if (users != null && users.Count > 0)
                    return (true, "Đăng ký thành công!", users[0]);

                return (false, "Lỗi không xác định!", null);
            }
            catch (Exception ex) { return (false, $"Lỗi kết nối: {ex.Message}", null); }
        }

        public async Task<(bool success, string message, User? user)> LoginAsync(
            string username, string password)
        {
            try
            {
                var result = await GetAsync("users",
                    $"username=eq.{Uri.EscapeDataString(username.ToLower().Trim())}&select=*");
                var users = JsonConvert.DeserializeObject<List<User>>(result);

                if (users == null || users.Count == 0)
                    return (false, "Tên đăng nhập không tồn tại!", null);

                var user = users[0];
                if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                    return (false, "Mật khẩu không chính xác!", null);

                await PatchAsync("users", $"id=eq.{user.Id}",
                    new { is_online = true, last_seen = DateTime.UtcNow });

                return (true, "Đăng nhập thành công!", user);
            }
            catch (Exception ex) { return (false, $"Lỗi kết nối: {ex.Message}", null); }
        }

        public async Task SetUserOnlineAsync(string userId, bool isOnline)
        {
            try
            {
                await PatchAsync("users", $"id=eq.{userId}",
                    new { is_online = isOnline, last_seen = DateTime.UtcNow });
            }
            catch { }
        }

        public async Task<List<User>> GetOnlineUsersInRoomAsync(string roomId)
        {
            try
            {
                var membersJson = await GetAsync("room_members",
                    $"room_id=eq.{roomId}&select=user_id");
                var members = JArray.Parse(membersJson);
                var userIds = new List<string>();
                foreach (var m in members)
                    userIds.Add(m["user_id"]?.ToString() ?? "");

                if (userIds.Count == 0) return new List<User>();

                var inClause = string.Join(",", userIds);
                var usersJson = await GetAsync("users",
                    $"id=in.({inClause})&select=id,display_name,avatar_color,is_online,username");
                return JsonConvert.DeserializeObject<List<User>>(usersJson) ?? new List<User>();
            }
            catch { return new List<User>(); }
        }



        public async Task<List<Room>> GetAllPublicRoomsAsync()
        {
            try
            {
                var result = await GetAsync("rooms",
                    "is_private=eq.false&select=*&order=created_at.asc");
                return JsonConvert.DeserializeObject<List<Room>>(result) ?? new List<Room>();
            }
            catch { return new List<Room>(); }
        }

        public async Task<List<Room>> GetUserRoomsAsync(string userId)
        {
            try
            {
                var membersJson = await GetAsync("room_members",
                    $"user_id=eq.{userId}&select=room_id");
                var members = JArray.Parse(membersJson);
                var roomIds = new List<string>();
                foreach (var m in members)
                    roomIds.Add(m["room_id"]?.ToString() ?? "");

                if (roomIds.Count == 0) return new List<Room>();

                var inClause = string.Join(",", roomIds);
                var result = await GetAsync("rooms",
                    $"id=in.({inClause})&select=*&order=created_at.asc");
                return JsonConvert.DeserializeObject<List<Room>>(result) ?? new List<Room>();
            }
            catch { return new List<Room>(); }
        }

        public async Task<(bool success, string message, Room? room)> CreateRoomAsync(
            string roomName, string description, string ownerId,
            bool isPrivate, string? password = null)
        {
            try
            {
                string roomCode = GenerateRoomCode();
                for (int i = 0; i < 5; i++)
                {
                    var check = await GetAsync("rooms", $"room_code=eq.{roomCode}&select=id");
                    if (JArray.Parse(check).Count == 0) break;
                    roomCode = GenerateRoomCode();
                }

                string? pwHash = null;
                if (isPrivate && !string.IsNullOrEmpty(password))
                    pwHash = BCrypt.Net.BCrypt.HashPassword(password);

                var result = await PostAsync("rooms", new
                {
                    room_name = roomName.Trim(),
                    room_code = roomCode,
                    description = description.Trim(),
                    owner_id = ownerId,
                    is_private = isPrivate,
                    password_hash = pwHash,
                    max_members = 100
                });

                var rooms = JsonConvert.DeserializeObject<List<Room>>(result);
                if (rooms == null || rooms.Count == 0)
                    return (false, "Không thể tạo phòng!", null);

                var room = rooms[0];
                await PostAsync("room_members", new { room_id = room.Id, user_id = ownerId, role = "owner" });
                await SendSystemMessageAsync(room.Id, $"Phòng '{roomName}' đã được tạo! Mã: {roomCode}");
                return (true, $"Tạo phòng thành công! Mã: {roomCode}", room);
            }
            catch (Exception ex) { return (false, $"Lỗi: {ex.Message}", null); }
        }

        public async Task<(bool success, string message, Room? room)> JoinRoomByCodeAsync(
            string roomCode, string userId, string? password = null)
        {
            try
            {
                var result = await GetAsync("rooms",
                    $"room_code=eq.{Uri.EscapeDataString(roomCode.ToUpper().Trim())}&select=*");
                var rooms = JsonConvert.DeserializeObject<List<Room>>(result);

                if (rooms == null || rooms.Count == 0)
                    return (false, "Mã phòng không tồn tại!", null);

                var room = rooms[0];
                var memberCheck = await GetAsync("room_members",
                    $"room_id=eq.{room.Id}&user_id=eq.{userId}&select=id");
                if (JArray.Parse(memberCheck).Count > 0)
                    return (false, "Bạn đã là thành viên phòng này!", room);

                if (room.IsPrivate && !string.IsNullOrEmpty(room.PasswordHash))
                {
                    if (string.IsNullOrEmpty(password))
                        return (false, "Phòng này yêu cầu mật khẩu!", null);
                    if (!BCrypt.Net.BCrypt.Verify(password, room.PasswordHash))
                        return (false, "Mật khẩu phòng không đúng!", null);
                }

                await PostAsync("room_members", new { room_id = room.Id, user_id = userId, role = "member" });

                var userResult = await GetAsync("users", $"id=eq.{userId}&select=display_name");
                var userArr = JArray.Parse(userResult);
                string userName = userArr.Count > 0 ? userArr[0]["display_name"]?.ToString() ?? "Ai đó" : "Ai đó";
                await SendSystemMessageAsync(room.Id, $"👋 {userName} vừa tham gia phòng!");
                return (true, $"Tham gia phòng '{room.RoomName}' thành công!", room);
            }
            catch (Exception ex) { return (false, $"Lỗi: {ex.Message}", null); }
        }

        public async Task<bool> LeaveRoomAsync(string roomId, string userId)
        {
            try { await DeleteAsync("room_members", $"room_id=eq.{roomId}&user_id=eq.{userId}"); return true; }
            catch { return false; }
        }

        public async Task<int> GetRoomMemberCountAsync(string roomId)
        {
            try { var r = await GetAsync("room_members", $"room_id=eq.{roomId}&select=id"); return JArray.Parse(r).Count; }
            catch { return 0; }
        }



        public async Task<List<ChatMessage>> GetRoomMessagesAsync(string roomId, int limit = 50)
        {
            try
            {
                var result = await GetAsync("messages",
                    $"room_id=eq.{roomId}&select=*&order=sent_at.asc&limit={limit}");
                return JsonConvert.DeserializeObject<List<ChatMessage>>(result) ?? new List<ChatMessage>();
            }
            catch { return new List<ChatMessage>(); }
        }

        public async Task<List<ChatMessage>> GetNewMessagesAsync(string roomId, DateTime after)
        {
            try
            {
                var afterStr = after.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
                var result = await GetAsync("messages",
                    $"room_id=eq.{roomId}&sent_at=gt.{afterStr}&select=*&order=sent_at.asc");
                return JsonConvert.DeserializeObject<List<ChatMessage>>(result) ?? new List<ChatMessage>();
            }
            catch { return new List<ChatMessage>(); }
        }

        public async Task<(bool success, ChatMessage? msg)> SendRoomMessageAsync(
            string roomId, string senderId, string senderName, string content)
        {
            try
            {
                var result = await PostAsync("messages", new
                {
                    room_id = roomId,
                    sender_id = senderId,
                    sender_name = senderName,
                    content = content,
                    message_type = "text"
                });
                var msgs = JsonConvert.DeserializeObject<List<ChatMessage>>(result);
                return (true, msgs?.Count > 0 ? msgs[0] : null);
            }
            catch { return (false, null); }
        }

        private async Task SendSystemMessageAsync(string roomId, string content)
        {
            try
            {
                await PostAsync("messages", new
                {
                    room_id = roomId,
                    sender_name = "System",
                    content = content,
                    message_type = "system"
                });
            }
            catch { }
        }


        public async Task<List<PrivateMessage>> GetPrivateMessagesAsync(
            string userId1, string userId2, int limit = 50)
        {
            try
            {
                var result = await GetAsync("private_messages",
                    $"or=(and(sender_id.eq.{userId1},receiver_id.eq.{userId2})," +
                    $"and(sender_id.eq.{userId2},receiver_id.eq.{userId1}))" +
                    $"&select=*&order=sent_at.asc&limit={limit}");
                return JsonConvert.DeserializeObject<List<PrivateMessage>>(result) ?? new List<PrivateMessage>();
            }
            catch { return new List<PrivateMessage>(); }
        }

        public async Task<List<PrivateMessage>> GetNewPrivateMessagesAsync(
            string userId1, string userId2, DateTime after)
        {
            try
            {
                var afterStr = after.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
                var result = await GetAsync("private_messages",
                    $"or=(and(sender_id.eq.{userId1},receiver_id.eq.{userId2})," +
                    $"and(sender_id.eq.{userId2},receiver_id.eq.{userId1}))" +
                    $"&sent_at=gt.{afterStr}&select=*&order=sent_at.asc");
                return JsonConvert.DeserializeObject<List<PrivateMessage>>(result) ?? new List<PrivateMessage>();
            }
            catch { return new List<PrivateMessage>(); }
        }

        public async Task<(bool success, PrivateMessage? msg)> SendPrivateMessageAsync(
            string senderId, string receiverId, string senderName, string receiverName, string content)
        {
            try
            {
                var result = await PostAsync("private_messages", new
                {
                    sender_id = senderId,
                    receiver_id = receiverId,
                    sender_name = senderName,
                    receiver_name = receiverName,
                    content = content
                });
                var msgs = JsonConvert.DeserializeObject<List<PrivateMessage>>(result);
                return (true, msgs?.Count > 0 ? msgs[0] : null);
            }
            catch { return (false, null); }
        }

        public async Task<int> GetUnreadPrivateCountAsync(string receiverId)
        {
            try
            {
                var result = await GetAsync("private_messages",
                    $"receiver_id=eq.{receiverId}&is_read=eq.false&select=id");
                return JArray.Parse(result).Count;
            }
            catch { return 0; }
        }



        private static string GenerateRoomCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rng = new Random();
            var code = new char[6];
            for (int i = 0; i < 6; i++)
                code[i] = chars[rng.Next(chars.Length)];
            return new string(code);
        }

        public async Task<bool> TestConnectionAsync()
        {
            try { await GetAsync("rooms", "select=id&limit=1"); return true; }
            catch { return false; }
        }

        public void Dispose() => _http.Dispose();
    }
}
