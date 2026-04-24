namespace GroupChatApp
{
    public static class AppConfig
    {
        public const string SUPABASE_URL = "https://lgcaaqxpwcxowmzliqim.supabase.co";
        public const string SUPABASE_ANON_KEY = "sb_publishable_lZj8M-zHtZ4KzS4RKy_zQQ_Uo-OKKd1";

        // Tên App
        public const string APP_NAME = "RoomChat Pon";
        public const string APP_VERSION = "1.0.0";

        // Màu sắc giao diện
        public const string COLOR_PRIMARY = "#1A1D2E";
        public const string COLOR_SECONDARY = "#252840";
        public const string COLOR_ACCENT = "#7C3AED";
        public const string COLOR_ACCENT2 = "#06B6D4";
        public const string COLOR_SUCCESS = "#10B981";
        public const string COLOR_DANGER = "#EF4444";
        public const string COLOR_TEXT = "#E2E8F0";
        public const string COLOR_TEXT_MUTED = "#94A3B8";

        // Cài đặt chat
        public const int MAX_MESSAGE_LENGTH = 500;
        public const int MESSAGES_LOAD_COUNT = 50;
        public const int POLL_INTERVAL_MS = 2000; 
    }
}
