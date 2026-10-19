using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Xunit.Abstractions;

namespace Content.Tests;

public class R2LiveIntegrationTests
{
    private readonly ITestOutputHelper _output;

    public R2LiveIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task VerifyUploadDownloadAndDeleteOnFhubStorage()
    {
        var accountId = Environment.GetEnvironmentVariable("R2_ACCOUNT_ID");
        var accessKeyId = Environment.GetEnvironmentVariable("R2_ACCESS_KEY_ID");
        var secretAccessKey = Environment.GetEnvironmentVariable("R2_SECRET_ACCESS_KEY");
        var bucketName = Environment.GetEnvironmentVariable("R2_BUCKET_NAME") ?? "fhub-storage";

        if (string.IsNullOrWhiteSpace(accountId) ||
            string.IsNullOrWhiteSpace(accessKeyId) ||
            string.IsNullOrWhiteSpace(secretAccessKey))
        {
            _output.WriteLine("Skipping live R2 integration test because R2 environment variables are not set.");
            return;
        }

        var s3Config = new AmazonS3Config
        {
            ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
            AuthenticationRegion = "auto",
            ForcePathStyle = true
        };

        var credentials = new BasicAWSCredentials(accessKeyId, secretAccessKey);
        using var client = new AmazonS3Client(credentials, s3Config);

        var testKey = $"test-connectivity/{DateTime.UtcNow:yyyyMMdd_HHmmss}_ping.txt";
        var testContent = "Hello from FHub backend Cloudflare R2 live test!";

        // 1. Upload
        using var uploadStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(testContent));
        var putResp = await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucketName,
            Key = testKey,
            InputStream = uploadStream,
            ContentType = "text/plain",
            DisablePayloadSigning = true,
            DisableDefaultChecksumValidation = true
        });
        _output.WriteLine($"1. PutObject status: {putResp.HttpStatusCode}, Key: {testKey}");
        Assert.Equal(System.Net.HttpStatusCode.OK, putResp.HttpStatusCode);

        // 2. Read back
        var getResp = await client.GetObjectAsync(new GetObjectRequest
        {
            BucketName = bucketName,
            Key = testKey
        });
        using var reader = new StreamReader(getResp.ResponseStream);
        var readContent = await reader.ReadToEndAsync();
        _output.WriteLine($"2. GetObject content: '{readContent}'");
        Assert.Equal(testContent, readContent);

        // 3. Delete
        var delResp = await client.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = bucketName,
            Key = testKey
        });
        _output.WriteLine($"3. DeleteObject status: {delResp.HttpStatusCode}");

        _output.WriteLine($"ALL LIVE TESTS PASSED ON R2 BUCKET '{bucketName}'!");
    }
}
