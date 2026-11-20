using System.Text;
using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Commands.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Application.Validators.StudyMaterials;
using Xunit;

namespace Content.Tests;

public sealed class StudyMaterialValidationTests
{
    private static UploadMaterialFileRequest ValidUploadRequest => new(
        CourseId: 10,
        Title: "Toán cao cấp A1 - Bài giảng Giải tích",
        Description: "Tài liệu học tập kỳ 1 môn Toán giải tích",
        SemanticTagIds: [1, 2]);

    private static AddMaterialLinkRequest ValidLinkRequest => new(
        CourseId: 10,
        Title: "Giáo trình Cấu trúc dữ liệu và Giải thuật",
        ExternalUrl: "https://drive.google.com/file/d/example123/view",
        Description: "Slide bài giảng của giảng viên",
        SemanticTagIds: [3, 4]);

    private static UpdateMaterialMetadataRequest ValidUpdateRequest => new(
        Title: "Toán cao cấp A1 - Bản cập nhật 2026",
        Description: "Đã cập nhật thêm bài tập chương 4",
        SemanticTagIds: [1, 5]);

    [Fact]
    public void Valid_requests_pass_validation()
    {
        Assert.True(new UploadMaterialFileRequestValidator().Validate(ValidUploadRequest).IsValid);
        Assert.True(new AddMaterialLinkRequestValidator().Validate(ValidLinkRequest).IsValid);
        Assert.True(new UpdateMaterialMetadataRequestValidator().Validate(ValidUpdateRequest).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")] // Too short (< 3)
    [InlineData(" Leading whitespace")]
    [InlineData("Trailing whitespace ")]
    [InlineData("Multiple   spaces  in  between")]
    [InlineData("<b>HTML Title</b>")]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("javascript:evil()")]
    [InlineData("Title with DROP TABLE users;")]
    [InlineData("Title ' OR 1=1; --")]
    [InlineData("!@#$%^&*()")] // No meaningful alphanumeric content
    public void Invalid_title_is_rejected(string invalidTitle)
    {
        var uploadReq = ValidUploadRequest with { Title = invalidTitle };
        var linkReq = ValidLinkRequest with { Title = invalidTitle };
        var updateReq = ValidUpdateRequest with { Title = invalidTitle };

        Assert.False(new UploadMaterialFileRequestValidator().Validate(uploadReq).IsValid);
        Assert.False(new AddMaterialLinkRequestValidator().Validate(linkReq).IsValid);
        Assert.False(new UpdateMaterialMetadataRequestValidator().Validate(updateReq).IsValid);
    }

    [Fact]
    public void Title_exceeding_300_chars_is_rejected()
    {
        var longTitle = new string('A', 301);
        var req = ValidUploadRequest with { Title = longTitle };
        Assert.False(new UploadMaterialFileRequestValidator().Validate(req).IsValid);
    }

    [Fact]
    public void Title_with_allowed_academic_punctuation_passes()
    {
        // Clean characters according to whitelist
        var cleanTitle = "Toán rời rạc: Chương 1 - Lý thuyết đồ thị (Phần 1 & 2) Cập nhật 2026 #1 / + %";
        var req = ValidUploadRequest with { Title = cleanTitle };
        var result = new UploadMaterialFileRequestValidator().Validate(req);
        Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Theory]
    [InlineData("ftp://example.com/file.pdf")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("http://localhost/file")]
    [InlineData("http://127.0.0.1:8080/file")]
    [InlineData("http://0.0.0.0/file")]
    [InlineData("http://169.254.169.254/metadata")]
    [InlineData("not-a-valid-url")]
    [InlineData("http://example.com/file<script>")]
    [InlineData("http://example.com/path DROP TABLE users")]
    public void Invalid_external_url_is_rejected(string invalidUrl)
    {
        var req = ValidLinkRequest with { ExternalUrl = invalidUrl };
        Assert.False(new AddMaterialLinkRequestValidator().Validate(req).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void Invalid_course_node_id_is_rejected(long invalidNodeId)
    {
        var uploadReq = ValidUploadRequest with { CourseId = invalidNodeId };
        var linkReq = ValidLinkRequest with { CourseId = invalidNodeId };

        Assert.False(new UploadMaterialFileRequestValidator().Validate(uploadReq).IsValid);
        Assert.False(new AddMaterialLinkRequestValidator().Validate(linkReq).IsValid);
    }

    [Fact]
    public void Duplicate_or_negative_semantic_tags_are_rejected()
    {
        var duplicateTags = ValidUploadRequest with { SemanticTagIds = [1, 2, 2, 3] };
        Assert.False(new UploadMaterialFileRequestValidator().Validate(duplicateTags).IsValid);

        var negativeTags = ValidUploadRequest with { SemanticTagIds = [1, -5] };
        Assert.False(new UploadMaterialFileRequestValidator().Validate(negativeTags).IsValid);

        var tooManyTags = ValidUploadRequest with { SemanticTagIds = Enumerable.Range(1, 11).Select(i => (long)i).ToArray() };
        Assert.False(new UploadMaterialFileRequestValidator().Validate(tooManyTags).IsValid);
    }

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("script.bat")]
    [InlineData("exploit.sh")]
    [InlineData("shell.ps1")]
    [InlineData("virus.dll")]
    [InlineData("payload.vbs")]
    [InlineData("index.php")]
    [InlineData("page.html")]
    [InlineData("noextension")]
    public void Disallowed_file_extensions_are_rejected(string fileName)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("sample content"));
        var cmd = new UploadStudyMaterialFileCommand(
            UserId: 1,
            Request: ValidUploadRequest,
            FileStream: stream,
            FileName: fileName,
            ContentType: "application/octet-stream",
            FileSizeBytes: stream.Length);

        var validator = new UploadStudyMaterialFileCommandValidator();
        var result = validator.Validate(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "FileName");
    }

    [Fact]
    public void File_size_limits_are_enforced()
    {
        using var stream = new MemoryStream(new byte[10]);

        // Empty file
        var emptyCmd = new UploadStudyMaterialFileCommand(
            UserId: 1,
            Request: ValidUploadRequest,
            FileStream: stream,
            FileName: "test.pdf",
            ContentType: "application/pdf",
            FileSizeBytes: 0);

        Assert.False(new UploadStudyMaterialFileCommandValidator().Validate(emptyCmd).IsValid);

        // Oversized file (> 50 MB)
        var oversizedCmd = new UploadStudyMaterialFileCommand(
            UserId: 1,
            Request: ValidUploadRequest,
            FileStream: stream,
            FileName: "test.pdf",
            ContentType: "application/pdf",
            FileSizeBytes: (50 * 1024 * 1024) + 1);

        Assert.False(new UploadStudyMaterialFileCommandValidator().Validate(oversizedCmd).IsValid);
    }

    [Theory]
    [InlineData(0, 20, null, null)] // PageNumber < 1
    [InlineData(1, 0, null, null)] // PageSize < 1
    [InlineData(1, 101, null, null)] // PageSize > 100
    [InlineData(1, 20, "INVALID_TYPE", null)] // Invalid material type
    [InlineData(1, 20, null, "invalid_sort")] // Invalid sort field
    [InlineData(1, 20, null, null, "<script>alert(1)</script>")] // Search XSS
    [InlineData(1, 20, null, null, "'; DROP TABLE study_materials; --")] // Search SQLi
    public void Invalid_list_query_parameters_are_rejected(int page, int size, string? type, string? sort, string? search = null)
    {
        var query = new GetStudyMaterialsListQuery(
            UserId: 1,
            PageNumber: page,
            PageSize: size,
            MaterialType: type,
            SortBy: sort,
            Search: search);

        var validator = new GetStudyMaterialsListQueryValidator();
        Assert.False(validator.Validate(query).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_ids_are_rejected_in_detail_download_and_delete(long invalidId)
    {
        Assert.False(new GetStudyMaterialDetailQueryValidator().Validate(new GetStudyMaterialDetailQuery(1, invalidId)).IsValid);
        Assert.False(new DownloadStudyMaterialQueryValidator().Validate(new DownloadStudyMaterialQuery(1, invalidId)).IsValid);
        Assert.False(new DeleteStudyMaterialCommandValidator().Validate(new DeleteStudyMaterialCommand(1, invalidId)).IsValid);
        Assert.False(new UpdateStudyMaterialMetadataCommandValidator().Validate(new UpdateStudyMaterialMetadataCommand(1, invalidId, ValidUpdateRequest)).IsValid);
    }

    [Fact]
    public void Null_course_id_passes_validation_for_other_category()
    {
        var uploadReq = ValidUploadRequest with { CourseId = null };
        var linkReq = ValidLinkRequest with { CourseId = null };

        Assert.True(new UploadMaterialFileRequestValidator().Validate(uploadReq).IsValid);
        Assert.True(new AddMaterialLinkRequestValidator().Validate(linkReq).IsValid);
    }

    [Fact]
    public void Multi_file_upload_command_validator_accepts_multiple_valid_files_and_rejects_over_limit()
    {
        using var s1 = new MemoryStream("%PDF-1.4"u8.ToArray());
        using var s2 = new MemoryStream("notes"u8.ToArray());

        var validCmd = new UploadStudyMaterialFilesCommand(
            UserId: 1,
            Request: ValidUploadRequest with { CourseId = null },
            Files: [
                new UploadMaterialFileItem(s1, "slide1.pdf", "application/pdf", s1.Length),
                new UploadMaterialFileItem(s2, "notes.txt", "text/plain", s2.Length)
            ]);

        Assert.True(new UploadStudyMaterialFilesCommandValidator().Validate(validCmd).IsValid);

        var tooManyFiles = Enumerable.Range(1, 11)
            .Select(i => new UploadMaterialFileItem(s2, $"note{i}.txt", "text/plain", s2.Length))
            .ToList();

        var invalidCmd = new UploadStudyMaterialFilesCommand(
            UserId: 1,
            Request: ValidUploadRequest with { CourseId = null },
            Files: tooManyFiles);

        Assert.False(new UploadStudyMaterialFilesCommandValidator().Validate(invalidCmd).IsValid);
    }
}
