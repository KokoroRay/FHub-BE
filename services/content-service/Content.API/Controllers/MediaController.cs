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

[ApiController]
[Route("api/content/media")]
public sealed class MediaController(IFileStorageService storageService) : ControllerBase
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"
    };

    private static readonly HashSet<string> AllowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip", ".rar", ".7z", ".txt"
    };

    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new StudyMaterialException("UNAUTHORIZED", "A valid subject claim is required.");

    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    [HttpPost("upload")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(52_428_800)] // 50MB max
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

        // 1. Check file name for 18+ sensitive terms
        var (isFlaggedName, nameReason) = FastHeuristicScanner.ScanFileName(file.FileName);
        if (isFlaggedName)
        {
            return BadRequest(new ApiResponse<object>(
                false,
                nameReason ?? "Tên tệp vi phạm Tiêu chuẩn cộng đồng.",
                null,
                Code: "CONTENT_VIOLATION_SEVERE"));
        }

        // Security check: If uploading avatars or question/answer images, enforce image extension
        var isImageUpload = type is "avatars" or "avatar" or "questions" or "question" or "answers" or "answer" or "articles" or "article" || AllowedImageExtensions.Contains(ext);
        if (isImageUpload)
        {
            if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            {
                throw new StudyMaterialException("VALIDATION_ERROR",
                    $"Invalid image format '{ext}'. Allowed image extensions are: {string.Join(", ", AllowedImageExtensions)}");
            }

            if (file.Length > 10_485_760) // 10 MB for images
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

        // 2. Validate image signature & magic bytes
        if (isImageUpload)
        {
            var (isValidBytes, byteError) = FastHeuristicScanner.ValidateImageBytes(fileBytes, file.FileName);
            if (!isValidBytes)
            {
                return BadRequest(new ApiResponse<object>(false, byteError ?? "Tệp hình ảnh không hợp lệ.", null, Code: "INVALID_IMAGE"));
            }

            // 3. Scan Image NSFW / Skin-tone heuristic
            memoryStream.Position = 0;
            var (isNsfw, skinRatio, nsfwReason) = FastHeuristicScanner.DetectNsfwSkinTone(memoryStream);
            // Hard reject when skinRatio >= 60% (severe 18+ / extreme nudity)
            if (isNsfw && skinRatio >= 0.60)
            {
                return BadRequest(new ApiResponse<object>(
                    false,
                    nsfwReason ?? "Hình ảnh vi phạm nghiêm trọng Tiêu chuẩn cộng đồng (chứa nội dung mang tính chất 18+, khiêu dâm hoặc khỏa thân). Tệp bị hệ thống từ chối tải lên.",
                    null,
                    Code: "CONTENT_VIOLATION_SEVERE"));
            }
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

    [HttpGet("{*storageKey}")]
    [AllowAnonymous]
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

    public sealed record DeleteMediaRequest(string? StorageKey = null, string? MediaUrl = null);

    [HttpDelete]
    [Authorize]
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
