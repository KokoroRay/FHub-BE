namespace Profile.API;

// Tiện ích nạp các biến môi trường từ file .env cục bộ vào Environment
public static class EnvLoader
{
    // Tìm kiếm file .env ở các thư mục ứng viên (từ thư mục hiện tại trở lên) và nạp file đầu tiên tìm thấy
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

        foreach (var path in candidates)
        {
            var fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
            {
                LoadFile(fullPath);
                break;
            }
        }
    }

    // Đọc từng dòng KEY=VALUE trong file .env và gán vào biến môi trường nếu chưa tồn tại
    private static void LoadFile(string path)
    {
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            // Bỏ qua dòng trống hoặc dòng comment bắt đầu bằng '#'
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

            // Không ghi đè biến môi trường đã được thiết lập sẵn từ hệ thống
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
