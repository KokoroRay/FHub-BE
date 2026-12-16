using System.Threading;
using System.Threading.Tasks;

namespace Content.Application.Interfaces;

// Kết quả kiểm duyệt hình ảnh bằng AI (OpenAI omni-moderation-latest hoặc fallback heuristic)
public sealed record ImageModerationResult(
    bool IsFlagged,
    string? ViolationCategory,
    string? Reason,
    string Provider
);

// Giao diện dịch vụ kiểm duyệt hình ảnh vi phạm Tiêu chuẩn cộng đồng
public interface IImageModerationService
{
    Task<ImageModerationResult> ModerateImageAsync(
        byte[] imageBytes,
        string? contentType,
        string fileName,
        CancellationToken ct = default);
}
