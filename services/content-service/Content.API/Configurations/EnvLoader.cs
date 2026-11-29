namespace Content.API.Configurations;

// Tiện ích nạp biến môi trường từ các file .env cục bộ khi chạy ứng dụng
public static class EnvLoader
{
    // Quét danh sách đường dẫn ứng viên và nạp các file .env tìm thấy
    public static void Load()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), ".env"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", ".env"),
            Path.Combine(AppContext.BaseDirectory, ".env"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".env"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".env")
        };

        // Nạp từ thư mục gốc trước để file .env ở gần hơn có thể bổ sung biến còn thiếu
        for (var i = candidates.Length - 1; i >= 0; i--)
        {
            var fullPath = Path.GetFullPath(candidates[i]);
            if (File.Exists(fullPath))
            {
                LoadFile(fullPath);
            }
        }
    }

    // Đọc từng dòng KEY=VALUE trong file .env và gán vào biến môi trường nếu chưa tồn tại
    private static void LoadFile(string path)
    {
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            // Loại bỏ cặp dấu nháy đơn hoặc nháy kép bao quanh giá trị
            if ((value.StartsWith('"') && value.EndsWith('"')) || (value.StartsWith('\'') && value.EndsWith('\'')))
            {
                value = value[1..^1];
            }

            // Không ghi đè biến môi trường đã được hệ thống thiết lập sẵn
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
