namespace Taxonomy.API.Configurations;

// Tiện ích tìm và nạp các biến môi trường từ tệp .env cục bộ
public static class EnvLoader
{
    // Tìm tệp .env đầu tiên tồn tại theo danh sách đường dẫn ứng viên và nạp vào tiến trình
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

    // Đọc từng dòng KEY=VALUE trong tệp .env và chỉ gán nếu biến môi trường chưa tồn tại
    private static void LoadFile(string path)
    {
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            // Bỏ qua dòng trống hoặc dòng chú thích bắt đầu bằng '#'
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            // Loại bỏ cặp dấu nháy đơn hoặc nháy kép bao quanh giá trị nếu có
            if ((value.StartsWith('"') && value.EndsWith('"')) || (value.StartsWith('\'') && value.EndsWith('\'')))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
