namespace Identity.API.Configurations;

// Tiện ích nạp các biến môi trường từ file .env cục bộ khi chạy ứng dụng
public static class EnvLoader
{
    // Tìm file .env theo các đường dẫn ứng viên và nạp file đầu tiên tìm thấy
    public static void Load()
    {
        // Thử tìm file .env ở thư mục hiện tại, thư mục API hoặc thư mục gốc của service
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

    // Đọc từng dòng key=value trong file .env và gán vào biến môi trường của tiến trình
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

            // Loại bỏ cặp dấu nháy đơn hoặc nháy kép bao quanh giá trị nếu có
            if ((value.StartsWith('"') && value.EndsWith('"')) || (value.StartsWith('\'') && value.EndsWith('\'')))
            {
                value = value[1..^1];
            }

            // Chỉ gán khi biến môi trường chưa tồn tại (tránh ghi đè cấu hình từ Docker/Kubernetes)
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
