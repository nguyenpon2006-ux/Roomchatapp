using Newtonsoft.Json;
using System;

namespace GroupChatApp.Models
{
    // ── User Model ─────────────
    public class User
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("username")]
        public string Username { get; set; } = "";

        [JsonProperty("password_hash")]
        public string PasswordHash { get; set; } = "";

        [JsonProperty("display_name")]
        public string DisplayName { get; set; } = "";

        [JsonProperty("avatar_color")]
        public string AvatarColor { get; set; } = "#4A90D9";

        [JsonProperty("is_online")]
        public bool IsOnline { get; set; } = false;

        [JsonProperty("last_seen")]
        public DateTime LastSeen { get; set; } = DateTime.Now;

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // ── Room Model ────────
    public class Room
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("room_name")]
        public string RoomName { get; set; } = "";

        [JsonProperty("room_code")]
        public string RoomCode { get; set; } = "";

        [JsonProperty("description")]
        public string Description { get; set; } = "";

        [JsonProperty("owner_id")]
        public string? OwnerId { get; set; }

        [JsonProperty("is_private")]
        public bool IsPrivate { get; set; } = false;

        [JsonProperty("password_hash")]
        public string? PasswordHash { get; set; }

        [JsonProperty("max_members")]
        public int MaxMembers { get; set; } = 100;

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Computed
        public string DisplayName => IsPrivate ? $"🔒 {RoomName}" : $"💬 {RoomName}";
        public string CodeDisplay => $"[{RoomCode}]";
    }

    // ── Room Member Model ────────────
    public class RoomMember
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("room_id")]
        public string RoomId { get; set; } = "";

        [JsonProperty("user_id")]
        public string UserId { get; set; } = "";

        [JsonProperty("role")]
        public string Role { get; set; } = "member";

        [JsonProperty("joined_at")]
        public DateTime JoinedAt { get; set; } = DateTime.Now;
    }

    // ── Message Model ───
    public class ChatMessage
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("room_id")]
        public string RoomId { get; set; } = "";

        [JsonProperty("sender_id")]
        public string? SenderId { get; set; }

        [JsonProperty("sender_name")]
        public string SenderName { get; set; } = "";

        [JsonProperty("content")]
        public string Content { get; set; } = "";

        [JsonProperty("message_type")]
        public string MessageType { get; set; } = "text";

        [JsonProperty("sent_at")]
        public DateTime SentAt { get; set; } = DateTime.Now;

        // Computed
        public bool IsSystem => MessageType == "system";
        public string TimeDisplay => SentAt.ToString("HH:mm");
        public string DateDisplay => SentAt.Date == DateTime.Today
            ? "Hôm nay"
            : SentAt.ToString("dd/MM/yyyy");
    }

    // ── Private Message Model ─────────
    public class PrivateMessage
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("sender_id")]
        public string? SenderId { get; set; }

        [JsonProperty("receiver_id")]
        public string? ReceiverId { get; set; }

        [JsonProperty("sender_name")]
        public string SenderName { get; set; } = "";

        [JsonProperty("receiver_name")]
        public string ReceiverName { get; set; } = "";

        [JsonProperty("content")]
        public string Content { get; set; } = "";

        [JsonProperty("is_read")]
        public bool IsRead { get; set; } = false;

        [JsonProperty("sent_at")]
        public DateTime SentAt { get; set; } = DateTime.Now;

        public string TimeDisplay => SentAt.ToString("HH:mm");
    }

    // ── Session (lưu trữ user hiện tại) ─────────
    public static class Session
    {
        public static User? CurrentUser { get; set; }
        public static bool IsLoggedIn => CurrentUser != null;

        public static void Clear()
        {
            CurrentUser = null;
        }
    }
}
