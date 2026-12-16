using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Storage;

// Dịch vụ lưu trữ đối tượng trên AWS S3 (đọc cấu hình AWS_ACCESS_KEY_ID, AWS_SECRET_ACCESS_KEY, AWS_S3_BUCKET_NAME, AWS_REGION)
public sealed class AwsS3StorageService : IFileStorageService, IDisposable
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly string _publicUrl;
    private readonly ILogger<AwsS3StorageService> _logger;
    private readonly bool _ownsClient;

    public AwsS3StorageService(
        IConfiguration configuration,
        ILogger<AwsS3StorageService> logger)
    {
        _logger = logger;

        var accessKeyId = configuration["AWS_ACCESS_KEY_ID"]
            ?? configuration["AWS:AccessKeyId"]
            ?? throw new InvalidOperationException("Configure AWS_ACCESS_KEY_ID or AWS:AccessKeyId for AWS S3 storage.");

        var secretAccessKey = configuration["AWS_SECRET_ACCESS_KEY"]
            ?? configuration["AWS:SecretAccessKey"]
            ?? throw new InvalidOperationException("Configure AWS_SECRET_ACCESS_KEY or AWS:SecretAccessKey for AWS S3 storage.");

        _bucketName = configuration["AWS_S3_BUCKET_NAME"]
            ?? configuration["AWS:S3:BucketName"]
            ?? throw new InvalidOperationException("Configure AWS_S3_BUCKET_NAME or AWS:S3:BucketName for AWS S3 storage.");

        var region = configuration["AWS_REGION"]
            ?? configuration["AWS:Region"]
            ?? "ap-southeast-1";

        _publicUrl = configuration["AWS_S3_PUBLIC_URL"]
            ?? configuration["AWS:S3:PublicUrl"]
            ?? $"https://{_bucketName}.s3.{region}.amazonaws.com";

        if (string.IsNullOrWhiteSpace(_publicUrl))
        {
            _publicUrl = "/api/content/media";
        }

        var s3Config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region)
        };

        var credentials = new BasicAWSCredentials(accessKeyId, secretAccessKey);
        _s3Client = new AmazonS3Client(credentials, s3Config);
        _ownsClient = true;
    }

    public AwsS3StorageService(
        IAmazonS3 s3Client,
        string bucketName,
        string publicUrl,
        ILogger<AwsS3StorageService> logger)
    {
        _s3Client = s3Client;
        _bucketName = bucketName;
        _publicUrl = publicUrl;
        _logger = logger;
        _ownsClient = false;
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
                AutoCloseStream = false
            };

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

            await _s3Client.PutObjectAsync(putRequest, ct);

            long fileSizeBytes = 0;
            if (stream.CanSeek)
            {
                fileSizeBytes = stream.Length;
            }

            var publicUrl = GetPublicUrl(storageKey);
            var cleanFileName = Path.GetFileName(storageKey);

            _logger.LogInformation("Uploaded file successfully to AWS S3 bucket {Bucket}: {Key} ({Size} bytes)",
                _bucketName, storageKey, fileSizeBytes);

            return new StorageUploadResult(storageKey, publicUrl, fileSizeBytes, mime, cleanFileName);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file to AWS S3 bucket {Bucket}: {Key}", _bucketName, storageKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to upload file to AWS S3: {ex.Message}");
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
            _logger.LogError(ex, "Failed to read file from AWS S3 bucket {Bucket}: {Key}", _bucketName, cleanKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to retrieve file from AWS S3: {ex.Message}");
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
            _logger.LogWarning(ex, "Error checking existence of {Key} in AWS S3 bucket {Bucket}", cleanKey, _bucketName);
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
            _logger.LogInformation("Deleted file from AWS S3 bucket {Bucket}: {Key}", _bucketName, cleanKey);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file from AWS S3 bucket {Bucket}: {Key}", _bucketName, storageKey);
            throw new StudyMaterialException("STORAGE_ERROR", $"Failed to delete file from AWS S3: {ex.Message}");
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
        if (_ownsClient)
        {
            _s3Client.Dispose();
        }
    }
}
