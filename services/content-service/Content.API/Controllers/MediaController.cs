using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Articles;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Content.Infrastructure.Moderation;
using Content.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller quản lý tải lên, truy xuất và xóa tệp phương tiện (ảnh, tài liệu) trên hệ thống lưu trữ
[ApiController]
[Route("api/content/media")]
public sealed class MediaController(
    IFileStorageService storageService,
    IImageModerationService? imageModerationService = null) : ControllerBase
{
    // Danh sách phần mở rộng tệp hình ảnh được phép tải lên
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"
    };

    // Danh sách phần mở rộng tài liệu được phép tải lên
    private static readonly HashSet<string> AllowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip", ".rar", ".7z", ".txt"
    };

    // Lấy UserId bắt buộc từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new StudyMaterialException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn nếu người dùng có đăng nhập
    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    // Tải tệp phương tiện lên bộ lưu trữ sau khi kiểm tra định dạng, chữ ký byte và nội dung nhạy cảm
    [HttpPost("upload")]
    [Authorize] // Yêu cầu đăng nhập khi tải tệp lên
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(52_428_800)] // Giới hạn dung lượng request tối đa 50MB
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] string? resourceType = "media",
        [FromForm] string? scopeId = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new StudyMaterialException("VALIDATION_ERROR", "A non-empty file must be provided.");
        }

        var ext = Path.GetExtension(file.FileName);
        var type = resourceType?.ToLowerInvariant() ?? "media";

        // 1. Kiểm tra tên tệp nhằm chặn sớm các từ khóa nhạy cảm 18+
        var (isFlaggedName, nameReason) = FastHeuristicScanner.ScanFileName(file.FileName);
        if (isFlaggedName)
        {
            return BadRequest(new ApiResponse<object>(
                false,
                nameReason ?? "Tên tệp vi phạm Tiêu chuẩn cộng đồng.",
                null,
                Code: "CONTENT_VIOLATION_SEVERE"));
        }

        // Kiểm tra bảo mật phần mở rộng: bắt buộc định dạng ảnh đối với avatar, câu hỏi, câu trả lời hoặc bài viết
        var isImageUpload = type is "avatars" or "avatar" or "questions" or "question" or "answers" or "answer" or "articles" or "article" || AllowedImageExtensions.Contains(ext);
        if (isImageUpload)
        {
            if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            {
                throw new StudyMaterialException("VALIDATION_ERROR",
                    $"Invalid image format '{ext}'. Allowed image extensions are: {string.Join(", ", AllowedImageExtensions)}");
            }

            if (file.Length > 10_485_760) // Giới hạn tối đa 10 MB đối với tệp hình ảnh
            {
                throw new StudyMaterialException("FILE_TOO_LARGE", "Image size must not exceed 10 MB.");
            }
        }
        else
        {
            var isAllowedDoc = !string.IsNullOrEmpty(ext) && (AllowedImageExtensions.Contains(ext) || AllowedDocumentExtensions.Contains(ext));
            if (!isAllowedDoc)
            {
                throw new StudyMaterialException("VALIDATION_ERROR", $"Disallowed file extension '{ext}'.");
            }
        }

        var effectiveScope = !string.IsNullOrWhiteSpace(scopeId) ? scopeId : UserId.ToString();
        await using var sourceStream = file.OpenReadStream();
        await using var memoryStream = new MemoryStream();
        await sourceStream.CopyToAsync(memoryStream, ct);
        var fileBytes = memoryStream.ToArray();

        // 2. Xác thực chữ ký nhị phân (magic bytes) để đảm bảo tệp hợp lệ
        if (isImageUpload)
        {
            var (isValidBytes, byteError) = FastHeuristicScanner.ValidateImageBytes(fileBytes, file.FileName);
            if (!isValidBytes)
            {
                return BadRequest(new ApiResponse<object>(false, byteError ?? "Tệp hình ảnh không hợp lệ.", null, Code: "INVALID_IMAGE"));
            }

            // 3. Kiểm duyệt hình ảnh bằng AI (OpenAI omni-moderation-latest, fallback heuristic nếu chưa cấu hình key)
            if (imageModerationService is not null)
            {
                var modResult = await imageModerationService.ModerateImageAsync(fileBytes, file.ContentType, file.FileName, ct);
                if (modResult.IsFlagged)
                {
                    return BadRequest(new ApiResponse<object>(
                        false,
                        modResult.Reason ?? "Hình ảnh vi phạm nghiêm trọng Tiêu chuẩn cộng đồng. Tệp bị hệ thống từ chối tải lên.",
                        null,
                        Code: "CONTENT_VIOLATION_SEVERE"));
                }
            }
            else
            {
                memoryStream.Position = 0;
                var (isNsfw, skinRatio, nsfwReason) = FastHeuristicScanner.DetectNsfwSkinTone(memoryStream);
                if (isNsfw && skinRatio >= 0.60)
                {
                    return BadRequest(new ApiResponse<object>(
                        false,
                        nsfwReason ?? "Hình ảnh vi phạm nghiêm trọng Tiêu chuẩn cộng đồng (chứa nội dung mang tính chất 18+, khiêu dâm hoặc khỏa thân). Tệp bị hệ thống từ chối tải lên.",
                        null,
                        Code: "CONTENT_VIOLATION_SEVERE"));
                }
            }
        }
        else if (!global::Content.Application.Validators.StudyMaterials.StudyMaterialTextRules.ValidateFileMagicBytes(fileBytes, ext))
        {
            throw new StudyMaterialException("INVALID_FILE_CONTENT", $"File '{file.FileName}' content does not match its declared extension '{ext}'.");
        }

        memoryStream.Position = 0;
        var result = await storageService.UploadAsync(
            memoryStream,
            file.FileName,
            type,
            effectiveScope,
            file.ContentType,
            ct);

        return Ok(new ApiResponse<StorageUploadResult>(true, "File uploaded successfully.", result));
    }

    // Truy xuất và trả về luồng tệp theo storageKey
    [HttpGet("{*storageKey}")]
    public async Task<IActionResult> Get(string storageKey, CancellationToken ct)
    {
        var cleanKey = storageKey?.Trim().TrimStart('/');
        if (string.IsNullOrWhiteSpace(cleanKey))
        {
            return NotFound(new ApiResponse<object>(false, "Storage key is required.", null));
        }

        var exists = await storageService.ExistsAsync(cleanKey, ct);
        if (!exists)
        {
            return NotFound(new ApiResponse<object>(false, "The requested file was not found.", null));
        }

        var stream = await storageService.OpenReadStreamAsync(cleanKey, ct);
        var contentType = StoragePathResolver.ResolveContentType(cleanKey, null);
        var fileName = Path.GetFileName(cleanKey);

        return File(stream, contentType, fileName);
    }

    // DTO nhận thông tin khóa lưu trữ hoặc URL cần xóa
    public sealed record DeleteMediaRequest(string? StorageKey = null, string? MediaUrl = null);

    // Xóa tệp phương tiện khỏi hệ thống lưu trữ theo storageKey hoặc mediaUrl
    [HttpDelete]
    [Authorize] // Yêu cầu đăng nhập khi xóa tệp
    public async Task<IActionResult> DeleteMedia(
        [FromQuery] string? storageKey = null,
        [FromQuery] string? mediaUrl = null,
        [FromBody] DeleteMediaRequest? body = null,
        CancellationToken ct = default)
    {
        var raw = body?.StorageKey ?? body?.MediaUrl ?? storageKey ?? mediaUrl;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return BadRequest(new ApiResponse<object>(false, "Storage key or media URL is required.", null));
        }

        var key = StoragePathResolver.ExtractStorageKey(raw);
        if (string.IsNullOrWhiteSpace(key))
        {
            return BadRequest(new ApiResponse<object>(false, "Invalid storage key format.", null));
        }

        try
        {
            var exists = await storageService.ExistsAsync(key, ct);
            if (exists)
            {
                await storageService.DeleteFileAsync(key, ct);
            }
            return Ok(new ApiResponse<bool>(true, "Media deleted from storage successfully.", true));
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResponse<object>(false, $"Failed to delete media: {ex.Message}", null));
        }
    }
}
