-- 1. Bảng Users (người dùng)
CREATE TABLE IF NOT EXISTS users (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    display_name VARCHAR(100) NOT NULL,
    avatar_color VARCHAR(20) DEFAULT '#4A90D9',
    is_online BOOLEAN DEFAULT false,
    last_seen TIMESTAMPTZ DEFAULT NOW(),
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- 2. Bảng Rooms (phòng chat)
CREATE TABLE IF NOT EXISTS rooms (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    room_name VARCHAR(100) NOT NULL,
    room_code VARCHAR(20) UNIQUE NOT NULL,
    description TEXT DEFAULT '',
    owner_id UUID REFERENCES users(id) ON DELETE SET NULL,
    is_private BOOLEAN DEFAULT false,
    password_hash VARCHAR(255) DEFAULT NULL,
    max_members INT DEFAULT 100,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- 3. Bảng Room Members (thành viên phòng)
CREATE TABLE IF NOT EXISTS room_members (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    room_id UUID REFERENCES rooms(id) ON DELETE CASCADE,
    user_id UUID REFERENCES users(id) ON DELETE CASCADE,
    role VARCHAR(20) DEFAULT 'member', -- 'owner', 'admin', 'member'
    joined_at TIMESTAMPTZ DEFAULT NOW(),
    UNIQUE(room_id, user_id)
);

-- 4. Bảng Messages (tin nhắn phòng)
CREATE TABLE IF NOT EXISTS messages (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    room_id UUID REFERENCES rooms(id) ON DELETE CASCADE,
    sender_id UUID REFERENCES users(id) ON DELETE SET NULL,
    sender_name VARCHAR(100) NOT NULL,
    content TEXT NOT NULL,
    message_type VARCHAR(20) DEFAULT 'text', -- 'text', 'system', 'image'
    sent_at TIMESTAMPTZ DEFAULT NOW()
);

-- 5. Bảng Private Messages (tin nhắn riêng)
CREATE TABLE IF NOT EXISTS private_messages (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    sender_id UUID REFERENCES users(id) ON DELETE SET NULL,
    receiver_id UUID REFERENCES users(id) ON DELETE SET NULL,
    sender_name VARCHAR(100) NOT NULL,
    receiver_name VARCHAR(100) NOT NULL,
    content TEXT NOT NULL,
    is_read BOOLEAN DEFAULT false,
    sent_at TIMESTAMPTZ DEFAULT NOW()
);

-- ============================================================
-- ENABLE REALTIME (Bật realtime cho các bảng)
-- ============================================================
ALTER TABLE messages REPLICA IDENTITY FULL;
ALTER TABLE private_messages REPLICA IDENTITY FULL;
ALTER TABLE room_members REPLICA IDENTITY FULL;
ALTER TABLE users REPLICA IDENTITY FULL;

-- ============================================================
-- ROW LEVEL SECURITY (RLS) - Tắt để dễ demo, bật trong production
-- ============================================================
ALTER TABLE users DISABLE ROW LEVEL SECURITY;
ALTER TABLE rooms DISABLE ROW LEVEL SECURITY;
ALTER TABLE room_members DISABLE ROW LEVEL SECURITY;
ALTER TABLE messages DISABLE ROW LEVEL SECURITY;
ALTER TABLE private_messages DISABLE ROW LEVEL SECURITY;

-- ============================================================
-- INDEXES (Tăng hiệu năng truy vấn)
-- ============================================================
CREATE INDEX IF NOT EXISTS idx_messages_room_id ON messages(room_id);
CREATE INDEX IF NOT EXISTS idx_messages_sent_at ON messages(sent_at DESC);
CREATE INDEX IF NOT EXISTS idx_private_messages_sender ON private_messages(sender_id);
CREATE INDEX IF NOT EXISTS idx_private_messages_receiver ON private_messages(receiver_id);
CREATE INDEX IF NOT EXISTS idx_room_members_room ON room_members(room_id);
CREATE INDEX IF NOT EXISTS idx_room_members_user ON room_members(user_id);

-- ============================================================
-- SAMPLE DATA (Dữ liệu mẫu)
-- ============================================================
-- Tạo phòng General mặc định (không cần mật khẩu)
INSERT INTO rooms (room_name, room_code, description, is_private)
VALUES 
    ('General', 'GENERAL', 'Phòng chat chung cho mọi người', false),
    ('Lập Trình', 'CODING01', 'Thảo luận về lập trình và công nghệ', false),
    ('Giải Trí', 'FUN2024', 'Phòng vui vẻ, chia sẻ meme', false)
ON CONFLICT (room_code) DO NOTHING;

-- ============================================================
-- FUNCTION: Lấy tin nhắn mới nhất của phòng
-- ============================================================
CREATE OR REPLACE FUNCTION get_room_messages(p_room_id UUID, p_limit INT DEFAULT 50)
RETURNS TABLE(
    id UUID,
    sender_name VARCHAR,
    content TEXT,
    message_type VARCHAR,
    sent_at TIMESTAMPTZ
) AS $$
BEGIN
    RETURN QUERY
    SELECT m.id, m.sender_name, m.content, m.message_type, m.sent_at
    FROM messages m
    WHERE m.room_id = p_room_id
    ORDER BY m.sent_at ASC
    LIMIT p_limit;
END;
$$ LANGUAGE plpgsql;

DO $$
BEGIN
    -- Thêm bảng vào realtime publication nếu chưa có
    IF NOT EXISTS (
        SELECT 1 FROM pg_publication_tables 
        WHERE pubname = 'supabase_realtime' AND tablename = 'messages'
    ) THEN
        ALTER PUBLICATION supabase_realtime ADD TABLE messages;
    END IF;
    
    IF NOT EXISTS (
        SELECT 1 FROM pg_publication_tables 
        WHERE pubname = 'supabase_realtime' AND tablename = 'private_messages'
    ) THEN
        ALTER PUBLICATION supabase_realtime ADD TABLE private_messages;
    END IF;
    
    IF NOT EXISTS (
        SELECT 1 FROM pg_publication_tables 
        WHERE pubname = 'supabase_realtime' AND tablename = 'room_members'
    ) THEN
        ALTER PUBLICATION supabase_realtime ADD TABLE room_members;
    END IF;
EXCEPTION WHEN OTHERS THEN
    RAISE NOTICE 'Publication already configured or error: %', SQLERRM;
END $$;

SELECT table_name FROM information_schema.tables 
WHERE table_schema = 'public' 
ORDER BY table_name;
