using System.Net;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Content.Domain.Exceptions;
using Content.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class AwsS3StorageServiceTests
{
    [Fact]
    public async Task UploadAsync_puts_object_and_returns_public_url()
    {
        var mockS3 = new Mock<IAmazonS3>();
        PutObjectRequest? captured = null;
        mockS3.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PutObjectRequest, CancellationToken>((req, _) => captured = req)
            .ReturnsAsync(new PutObjectResponse { HttpStatusCode = HttpStatusCode.OK });

        using var service = new AwsS3StorageService(
            mockS3.Object,
            "fhub-storage",
            "https://fhub-storage.s3.ap-southeast-1.amazonaws.com",
            NullLogger<AwsS3StorageService>.Instance);

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("hello s3"));
        var res = await service.UploadAsync(ms, "notes.pdf", "materials", "12", "application/pdf");

        Assert.NotNull(captured);
        Assert.Equal("fhub-storage", captured!.BucketName);
        Assert.Equal("private, no-cache", captured.Headers.CacheControl);
        Assert.StartsWith("https://fhub-storage.s3.ap-southeast-1.amazonaws.com/", res.PublicUrl);
        Assert.Equal(8, res.FileSizeBytes);
    }

    [Fact]
    public async Task OpenReadStreamAsync_throws_not_found_when_s3_returns_404()
    {
        var mockS3 = new Mock<IAmazonS3>();
        mockS3.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("Not found") { StatusCode = HttpStatusCode.NotFound, ErrorCode = "NoSuchKey" });

        using var service = new AwsS3StorageService(
            mockS3.Object,
            "fhub-storage",
            "https://fhub-storage.s3.ap-southeast-1.amazonaws.com",
            NullLogger<AwsS3StorageService>.Instance);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() => service.OpenReadStreamAsync("missing.pdf", CancellationToken.None));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task ExistsAsync_and_DeleteFileAsync_interact_with_s3()
    {
        var mockS3 = new Mock<IAmazonS3>();
        mockS3.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetObjectMetadataResponse { HttpStatusCode = HttpStatusCode.OK });
        mockS3.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteObjectResponse { HttpStatusCode = HttpStatusCode.NoContent });

        using var service = new AwsS3StorageService(
            mockS3.Object,
            "fhub-storage",
            "https://fhub-storage.s3.ap-southeast-1.amazonaws.com",
            NullLogger<AwsS3StorageService>.Instance);

        Assert.True(await service.ExistsAsync("materials/test.pdf", CancellationToken.None));
        await service.DeleteFileAsync("materials/test.pdf", CancellationToken.None);
        mockS3.Verify(s => s.DeleteObjectAsync(It.Is<DeleteObjectRequest>(r => r.Key == "materials/test.pdf"), It.IsAny<CancellationToken>()), Times.Once);
    }
}
