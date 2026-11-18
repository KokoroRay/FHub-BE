using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Storage;

public sealed class CloudflareR2StorageService : IFileStorageService, IDisposable
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly string _publicUrl;
    private readonly ILogger<CloudflareR2StorageService> _logger;

    public CloudflareR2StorageService(
        IConfiguration configuration,
        ILogger<CloudflareR2StorageService> logger)
    {
        _logger = logger;

        var accountId = configuration["R2_ACCOUNT_ID"]
            ?? configuration["R2:AccountId"]
            ?? throw new InvalidOperationException("Configure R2_ACCOUNT_ID or R2:AccountId for Cloudflare R2 storage.");

        var accessKeyId = configuration["R2_ACCESS_KEY_ID"]
            ?? configuration["R2:AccessKeyId"]
            ?? throw new InvalidOperationException("Configure R2_ACCESS_KEY_ID or R2:AccessKeyId for Cloudflare R2 storage.");

        var secretAccessKey = configuration["R2_SECRET_ACCESS_KEY"]
            ?? configuration["R2:SecretAccessKey"]
            ?? throw new InvalidOperationException("Configure R2_SECRET_ACCESS_KEY or R2:SecretAccessKey for Cloudflare R2 storage.");

        _bucketName = configuration["R2_BUCKET_NAME"]
            ?? configuration["R2:BucketName"]
            ?? "fhub-storage";

        _publicUrl = configuration["R2_PUBLIC_URL"]
            ?? configuration["R2:PublicUrl"]
            ?? $"https://{_bucketName}.{accountId}.r2.dev";

        if (string.IsNullOrWhiteSpace(_publicUrl) || _publicUrl.Contains(".r2.cloudflarestorage.com", StringComparison.OrdinalIgnoreCase))
        {
            _publicUrl = "/api/content/media";
        }

        var s3Config = new AmazonS3Config
        {
            ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
            AuthenticationRegion = "auto",
            ForcePathStyle = true
        };

        var credentials = new BasicAWSCredentials(accessKeyId, secretAccessKey);
        _s3Client = new AmazonS3Client(credentials, s3Config);
    }

    public async Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct)
    {
        var result = await UploadAsync(stream, originalFileName, "materials", null, null, ct);
        return (result.StorageKey, result.FileSizeBytes);
    }

    public async Task<StorageUploadResult> UploadAsync(
        Stream stream,
        string originalFileName,
        string resourceType,
        string? scopeId = null,
        string? contentType = null,
        CancellationToken ct = default)
    {
        var storageKey = StoragePathResolver.GenerateStorageKey(resourceType, originalFileName, scopeId);
        var mime = StoragePathResolver.ResolveContentType(originalFileName, contentType);

        try
        {
            var putRequest = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = storageKey.TrimStart('/'),
                InputStream = stream,
                ContentType = mime,
                AutoCloseStream = false,
                DisablePayloadSigning = true,
                DisableDefaultChecksumValidation = true
            };

            // Publicly accessible media assets benefit from long-lived cache headers
            if (resourceType.Contains("avatar", StringComparison.OrdinalIgnoreCase) ||
                resourceType.Contains("question", StringComparison.OrdinalIgnoreCase) ||
                resourceType.Contains("answer", StringComparison.OrdinalIgnoreCase) ||
                resourceType.Contains("article", StringComparison.OrdinalIgnoreCase))
            {
                putRequest.Headers.CacheControl = "public, max-age=31536000, immutable";
            }
            else
            {
                putRequest.Headers.CacheControl = "private, no-cache";
            }

            var response = await _s3Client.PutObjectAsync(putRequest, ct);

            long fileSizeBytes = 0;
            if (stream.CanSeek)
            {
                fileSizeBytes = stream.Length;
            }

            var publicUrl = GetPublicUrl(storageKey);
            var cleanFileName = Path.GetFileName(storageKey);

            _logger.LogInformation("Uploaded file successfully to R2 bucket {Bucket}: {Key} ({Size} bytes)",
                _bucketName, storageKey, fileSizeBytes);

            return new StorageUploadResult(storageKey, publicUrl, fileSizeBytes, mime, cleanFileName);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file to Cloudflare R2 bucket {Bucket}: {Key}", _bucketName, storageKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to upload file to Cloudflare R2: {ex.Message}");
        }
    }

    public async Task<Stream> OpenReadStreamAsync(string storageKey, CancellationToken ct)
    {
        var cleanKey = storageKey?.Trim().TrimStart('/') ?? string.Empty;
        try
        {
            var getRequest = new GetObjectRequest
            {
                BucketName = _bucketName,
                Key = cleanKey
            };

            var response = await _s3Client.GetObjectAsync(getRequest, ct);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound || ex.ErrorCode == "NoSuchKey")
        {
            throw new StudyMaterialException("NOT_FOUND", "The requested file was not found in storage.");
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Failed to read file from Cloudflare R2 bucket {Bucket}: {Key}", _bucketName, cleanKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to retrieve file from Cloudflare R2: {ex.Message}");
        }
    }

    public async Task<bool> ExistsAsync(string storageKey, CancellationToken ct)
    {
        var cleanKey = storageKey?.Trim().TrimStart('/') ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanKey)) return false;

        try
        {
            var metadataRequest = new GetObjectMetadataRequest
            {
                BucketName = _bucketName,
                Key = cleanKey
            };

            await _s3Client.GetObjectMetadataAsync(metadataRequest, ct);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound || ex.ErrorCode == "NoSuchKey")
        {
            return false;
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogWarning(ex, "Error checking existence of {Key} in R2 bucket {Bucket}", cleanKey, _bucketName);
            return false;
        }
    }

    public async Task DeleteFileAsync(string storageKey, CancellationToken ct)
    {
        var cleanKey = storageKey?.Trim().TrimStart('/') ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanKey)) return;

        try
        {
            var deleteRequest = new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = cleanKey
            };

            await _s3Client.DeleteObjectAsync(deleteRequest, ct);
            _logger.LogInformation("Deleted file from R2 bucket {Bucket}: {Key}", _bucketName, cleanKey);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file from Cloudflare R2 bucket {Bucket}: {Key}", _bucketName, storageKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to delete file from Cloudflare R2: {ex.Message}");
        }
    }

    public string GetPublicUrl(string storageKey)
    {
        var trimmedBase = _publicUrl.TrimEnd('/');
        var trimmedKey = storageKey.TrimStart('/');
        return $"{trimmedBase}/{trimmedKey}";
    }

    public void Dispose()
    {
        _s3Client.Dispose();
    }
}
