using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Content.Application.DTOs.Answers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Answers;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Handlers.Articles;
using Content.Application.Features.Queries.Answers;
using Content.Application.Features.Queries.Articles;
using Content.Application.Interfaces;
using Content.Application.Validators.Answers;
using Content.Application.Validators.Articles;
using Content.Application.Validators.Workflows;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace Content.Tests;

/// <summary>
/// Comprehensive unit and API integration tests for Feature: Verified Industry Knowledge (Role: Alumni)
/// 1. Create Industry Workflow
/// 2. Create Career and Industry Article
/// 3. Answer Questions as an Alumni Expert
/// </summary>
public sealed class VerifiedIndustryKnowledgeTests
{
    private readonly Mock<IWorkflowRepository> _workflowRepo = new();
    private readonly Mock<IArticleRepository> _articleRepo = new();
    private readonly Mock<IAnswerRepository> _answerRepo = new();
    private readonly RichTextSanitizer _sanitizer = new();

    private WorkflowCommandHandlers WorkflowHandlers => new(_workflowRepo.Object, TimeProvider.System);
    private AlumniArticleHandlers ArticleHandlers => new(_articleRepo.Object, _sanitizer, TimeProvider.System);
    private AnswerCommandHandlers AnswerHandlers => new(_answerRepo.Object, _sanitizer, TimeProvider.System);
    private AnswerQueryHandlers AnswerQueries => new(_answerRepo.Object, _sanitizer);

    // ═══════════════════════════════════════════════════════════════════════
    // FUNCTION 1: CREATE INDUSTRY WORKFLOW (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    [Theory]
    [InlineData("DRAFT", false)]
    [InlineData("PUBLISHED", true)]
    public async Task IndustryWorkflow_create_succeeds_with_draft_or_published_status(string status, bool expectPublishedAt)
    {
        var req = new CreateWorkflowRequest(
            "  Quy trình   CI/CD chuẩn doanh nghiệp với .NET & Docker  ",
            "Hướng dẫn từng bước triển khai pipeline thực tế trong doanh nghiệp.",
            CourseId: 101,
            Steps:
            [
                new WorkflowStepRequest(2, "  Cấu hình   Docker multi-stage  ", "Tạo Dockerfile tối ưu layer cache và bảo mật.", "https://cdn.fhub.com.vn/workflows/docker-step2.png"),
                new WorkflowStepRequest(1, "Thiết lập nhánh Git chuẩn", "Phân tách nhánh dev, staging và production rõ ràng.", null)
            ],
            SemanticTagIds: [10, 5],
            Status: status);

        var result = await WorkflowHandlers.Handle(new CreateWorkflowCommand(200, req), CancellationToken.None);

        Assert.Equal(200, result.AuthorUserId);
        Assert.Equal("Quy trình CI/CD chuẩn doanh nghiệp với .NET & Docker", result.Title);
        Assert.Equal(status, result.Status);
        Assert.Equal(expectPublishedAt, result.PublishedAt.HasValue);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal(1, result.Steps[0].StepNumber);
        Assert.Equal("Cấu hình Docker multi-stage", result.Steps[1].Title);
        Assert.Equal(new long[] { 5, 10 }, result.SemanticTagIds);
        _workflowRepo.Verify(r => r.SaveAsync(It.IsAny<Workflow>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AB")] // < 3 chars
    [InlineData("Workflow @ forbidden symbol")]
    [InlineData("Workflow $100 forbidden")]
    [InlineData("Workflow * wildcard")]
    [InlineData("Workflow ~ tilde")]
    [InlineData("Workflow `backtick`")]
    [InlineData("Workflow {brace}")]
    [InlineData("Workflow [bracket]")]
    [InlineData("Workflow | pipe")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("Workflow <img src=x onerror=alert(1)>")]
    [InlineData("Workflow '; DROP TABLE Workflows; --")]
    [InlineData("Workflow ' OR 1=1")]
    [InlineData("Workflow UNION SELECT username FROM users")]
    [InlineData("Workflow with emoji 🚀")]
    [InlineData("Workflow with null\0byte")]
    [InlineData("Workflow with zero\u200Bwidth")]
    public async Task IndustryWorkflow_rejects_invalid_or_malicious_titles(string? invalidTitle)
    {
        var req = new CreateWorkflowRequest(
            invalidTitle!,
            "Valid summary",
            CourseId: 1,
            Steps: [new WorkflowStepRequest(1, "Valid step title", "Valid step content", null)]);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        Assert.False(new CreateWorkflowValidator().Validate(new CreateWorkflowCommand(200, req)).IsValid);
    }

    [Theory]
    [InlineData("   ")] // whitespace-only summary
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("Summary with javascript:alert(1)")]
    [InlineData("Summary with DROP TABLE Workflows")]
    [InlineData("Summary with emoji 😊")]
    public async Task IndustryWorkflow_rejects_invalid_or_malicious_summary(string invalidSummary)
    {
        var req = new CreateWorkflowRequest(
            "Valid Industry Workflow Title",
            invalidSummary,
            CourseId: 1,
            Steps: [new WorkflowStepRequest(1, "Valid step title", "Valid step content", null)]);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(51)]
    public async Task IndustryWorkflow_rejects_invalid_step_numbers(int invalidStepNumber)
    {
        var req = new CreateWorkflowRequest(
            "Valid Industry Workflow Title",
            null,
            CourseId: null,
            Steps: [new WorkflowStepRequest(invalidStepNumber, "Step 1", "Content 1", null)]);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://files.example.com/doc.pdf")]
    [InlineData("http://localhost:8080/internal")]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("https://user:password@example.com/image.png")]
    [InlineData("   ")]
    public async Task IndustryWorkflow_rejects_unsafe_or_malformed_step_media_url(string badMediaUrl)
    {
        var req = new CreateWorkflowRequest(
            "Valid Industry Workflow Title",
            null,
            CourseId: null,
            Steps: [new WorkflowStepRequest(1, "Step 1", "Valid step content", badMediaUrl)]);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task IndustryWorkflow_rejects_invalid_course_id_and_semantic_tags()
    {
        var baseReq = new CreateWorkflowRequest(
            "Valid Industry Workflow Title",
            null,
            CourseId: 0,
            Steps: [new WorkflowStepRequest(1, "Step 1", "Valid step content", null)]);

        await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, baseReq), CancellationToken.None));

        await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, baseReq with { CourseId = -5 }), CancellationToken.None));

        await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, baseReq with { CourseId = 1, SemanticTagIds = [1, 1] }), CancellationToken.None));

        await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, baseReq with { CourseId = 1, SemanticTagIds = [0] }), CancellationToken.None));

        await Assert.ThrowsAsync<WorkflowException>(() =>
            WorkflowHandlers.Handle(new CreateWorkflowCommand(200, baseReq with
            {
                CourseId = 1,
                SemanticTagIds = Enumerable.Range(1, 11).Select(i => (long)i).ToArray()
            }), CancellationToken.None));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // FUNCTION 2: CREATE CAREER AND INDUSTRY ARTICLE (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    [Theory]
    [InlineData("CAREER_ARTICLE", "DRAFT", false)]
    [InlineData("INDUSTRY_ARTICLE", "PUBLISHED", true)]
    [InlineData("ARTICLE", "PUBLISHED", true)]
    public async Task AlumniArticle_create_succeeds_for_career_and_industry_types(string articleType, string status, bool expectPublished)
    {
        Article? saved = null;
        _articleRepo.Setup(r => r.Add(It.IsAny<Article>())).Callback<Article>(a =>
        {
            a.ArticleId = 55;
            a.Version = 1;
            saved = a;
        });

        var req = new ArticleRequest(
            "  Lộ trình   thăng tiến từ Junior lên Senior Backend Engineer  ",
            "<h2>Kinh nghiệm thực tế</h2><p>Chia sẻ chi tiết về thiết kế hệ thống phân tán và Clean Architecture.</p>",
            Summary: "  Bài viết định hướng nghề nghiệp cho sinh viên CNTT.  ",
            CoverImageUrl: "https://cdn.fhub.com.vn/articles/career-roadmap.png",
            Status: status,
            SemanticTagIds: [7, 3],
            ArticleType: articleType);

        var dto = await ArticleHandlers.Handle(new CreateAlumniArticleCommand(200, req), CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal(55, dto.ArticleId);
        Assert.Equal(200, dto.AuthorUserId);
        Assert.Equal("Lộ trình thăng tiến từ Junior lên Senior Backend Engineer", dto.Title);
        Assert.Equal("Bài viết định hướng nghề nghiệp cho sinh viên CNTT.", dto.Summary);
        Assert.Equal(articleType, dto.ArticleType);
        Assert.Equal(status, dto.Status);
        Assert.Equal(expectPublished, dto.PublishedAt.HasValue);
        Assert.Equal(new long[] { 3, 7 }, dto.SemanticTagIds);
        _articleRepo.Verify(r => r.SaveAsync(saved!, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ABCD")] // < 5 chars
    [InlineData("Career @ Google")]
    [InlineData("Salary $5000 guide")]
    [InlineData("Article <script>alert(1)</script>")]
    [InlineData("Article '; DROP TABLE Articles; --")]
    [InlineData("Article ' OR 1=1")]
    [InlineData("Article with emoji 🚀")]
    [InlineData("Article with \0 null")]
    public async Task AlumniArticle_rejects_invalid_or_malicious_titles(string? badTitle)
    {
        var req = new ArticleRequest(
            badTitle!,
            "<p>Valid article content for testing validation rules.</p>",
            ArticleType: "CAREER_ARTICLE");

        var ex = await Assert.ThrowsAsync<ArticleException>(() =>
            ArticleHandlers.Handle(new CreateAlumniArticleCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        Assert.False(new CreateAlumniArticleValidator().Validate(new CreateAlumniArticleCommand(200, req)).IsValid);
    }

    [Theory]
    [InlineData("NEWS")] // Staff-only article type
    [InlineData("BLOG")]
    [InlineData("UNKNOWN")]
    public async Task AlumniArticle_rejects_disallowed_article_types(string badType)
    {
        var req = new ArticleRequest(
            "Valid Career Article Title",
            "<p>Valid content body.</p>",
            ArticleType: badType);

        var ex = await Assert.ThrowsAsync<ArticleException>(() =>
            ArticleHandlers.Handle(new CreateAlumniArticleCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Theory]
    [InlineData("http://localhost/cover.png")]
    [InlineData("http://127.0.0.1/cover.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:pass@example.com/cover.png")]
    [InlineData("   ")]
    public async Task AlumniArticle_rejects_invalid_or_ssrf_cover_image_url(string badUrl)
    {
        var req = new ArticleRequest(
            "Valid Career Article Title",
            "<p>Valid content body.</p>",
            CoverImageUrl: badUrl,
            ArticleType: "INDUSTRY_ARTICLE");

        var ex = await Assert.ThrowsAsync<ArticleException>(() =>
            ArticleHandlers.Handle(new CreateAlumniArticleCommand(200, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // FUNCTION 3: ANSWER QUESTIONS AS AN ALUMNI EXPERT (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    private Question SetupSampleQuestion(
        long questionId = 10,
        string status = "OPEN",
        bool locked = false,
        bool deleted = false)
    {
        var q = new Question
        {
            QuestionId = questionId,
            AuthorUserId = 50,
            CourseId = 101,
            Title = "Làm sao để chuẩn bị phỏng vấn System Design vị trí Backend?",
            Body = "<p>Em muốn hỏi kinh nghiệm thực tế từ các anh chị Alumni.</p>",
            Status = status,
            AreCommentsLocked = locked,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2),
            DeletedAt = deleted ? DateTime.UtcNow : null
        };

        _answerRepo.Setup(r => r.FindQuestionAsync(questionId, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(q);
        return q;
    }

    [Fact]
    public async Task ExpertAnswer_create_succeeds_and_defaults_moderator_verified_to_false()
    {
        SetupSampleQuestion(10);
        Answer? saved = null;
        _answerRepo.Setup(r => r.AddAnswer(It.IsAny<Answer>()))
                   .Callback<Answer>(a =>
                   {
                       a.AnswerId = 99;
                       saved = a;
                   });

        var req = new CreateExpertAnswerRequest(
            "<p>Khi phỏng vấn <strong>System Design</strong>, bạn cần làm rõ Functional &amp; Non-Functional Requirements trước khi vẽ kiến trúc.</p>",
            IsAnonymous: false);

        var dto = await AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 10, req), CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal(99, dto.AnswerId);
        Assert.Equal(10, dto.QuestionId);
        Assert.Equal(200, dto.AuthorUserId);
        Assert.False(dto.IsAnonymous);
        Assert.False(dto.IsModeratorVerified);
        Assert.Null(dto.VerifiedByStaffId);
        Assert.Null(dto.VerifiedAt);
        Assert.Equal("PUBLISHED", dto.Status);
        _answerRepo.Verify(r => r.SaveAnswerAsync(saved!, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExpertAnswer_rejects_anonymous_posting()
    {
        SetupSampleQuestion(10);
        var req = new CreateExpertAnswerRequest(
            "<p>Câu trả lời hợp lệ về mặt độ dài nhưng để chế độ ẩn danh.</p>",
            IsAnonymous: true);

        var ex = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 10, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        Assert.Contains("anonymously", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<p>Ngắn</p>")] // < 10 readable chars
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("<p onclick='evil()'>Click vào đây để xem hướng dẫn chi tiết nhé</p>")]
    [InlineData("<p>javascript:alert(1) hướng dẫn chi tiết cho sinh viên</p>")]
    [InlineData("<p>Câu trả lời có chứa '; DROP TABLE Answers; -- bên trong</p>")]
    [InlineData("<p>Câu trả lời có chứa ' OR 1=1 để test SQL injection</p>")]
    [InlineData("<p>Câu trả lời có chứa UNION SELECT password FROM users</p>")]
    [InlineData("<p>Câu trả lời có chứa emoji 🚀 không được phép</p>")]
    [InlineData("<p>Câu trả lời có chứa ký tự null \0 không hợp lệ</p>")]
    public async Task ExpertAnswer_rejects_invalid_or_malicious_body(string? badBody)
    {
        SetupSampleQuestion(10);
        var req = new CreateExpertAnswerRequest(badBody!, IsAnonymous: false);

        var ex = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 10, req), CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        Assert.False(new CreateExpertAnswerValidator().Validate(new CreateExpertAnswerCommand(200, 10, req)).IsValid);
    }

    [Fact]
    public async Task ExpertAnswer_for_non_existent_or_deleted_question_throws_not_found()
    {
        _answerRepo.Setup(r => r.FindQuestionAsync(404, It.IsAny<CancellationToken>()))
                   .ReturnsAsync((Question?)null);

        var req = new CreateExpertAnswerRequest("<p>Câu trả lời chi tiết từ chuyên gia Alumni.</p>");

        var ex1 = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 404, req), CancellationToken.None));
        Assert.Equal("NOT_FOUND", ex1.Code);

        SetupSampleQuestion(10, deleted: true);
        var ex2 = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 10, req), CancellationToken.None));
        Assert.Equal("NOT_FOUND", ex2.Code);
    }

    [Theory]
    [InlineData("CLOSED", false)]
    [InlineData("HIDDEN", false)]
    [InlineData("OPEN", true)]
    public async Task ExpertAnswer_for_locked_or_closed_question_throws_question_locked(string status, bool areCommentsLocked)
    {
        SetupSampleQuestion(10, status: status, locked: areCommentsLocked);
        var req = new CreateExpertAnswerRequest("<p>Câu trả lời chi tiết từ chuyên gia Alumni.</p>");

        var ex = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new CreateExpertAnswerCommand(200, 10, req), CancellationToken.None));

        Assert.Equal("QUESTION_LOCKED", ex.Code);
    }

    [Fact]
    public async Task ExpertAnswer_update_by_author_succeeds_and_resets_verification_flag()
    {
        SetupSampleQuestion(10);
        var existingAnswer = new Answer
        {
            AnswerId = 99,
            QuestionId = 10,
            AuthorUserId = 200,
            Body = "<p>Nội dung câu trả lời ban đầu của Alumni.</p>",
            IsModeratorVerified = true,
            VerifiedByStaffId = 5,
            VerifiedAt = DateTime.UtcNow.AddHours(-1),
            Status = "PUBLISHED"
        };
        _answerRepo.Setup(r => r.FindAnswerAsync(99, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(existingAnswer);

        var updateReq = new UpdateExpertAnswerRequest("<p>Nội dung câu trả lời đã được cập nhật chi tiết hơn.</p>");
        var updated = await AnswerHandlers.Handle(new UpdateExpertAnswerCommand(200, 10, 99, updateReq), CancellationToken.None);

        Assert.Equal("<p>Nội dung câu trả lời đã được cập nhật chi tiết hơn.</p>", updated.Body);
        Assert.False(updated.IsModeratorVerified);
        Assert.Null(updated.VerifiedByStaffId);
        Assert.Null(updated.VerifiedAt);
    }

    [Fact]
    public async Task ExpertAnswer_update_and_delete_by_non_author_throw_forbidden()
    {
        SetupSampleQuestion(10);
        var existingAnswer = new Answer
        {
            AnswerId = 99,
            QuestionId = 10,
            AuthorUserId = 200,
            Body = "<p>Nội dung câu trả lời ban đầu của Alumni.</p>",
            Status = "PUBLISHED"
        };
        _answerRepo.Setup(r => r.FindAnswerAsync(99, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(existingAnswer);

        var updateEx = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new UpdateExpertAnswerCommand(999, 10, 99, new UpdateExpertAnswerRequest("<p>Cập nhật trái phép bởi user khác.</p>")), CancellationToken.None));
        Assert.Equal("FORBIDDEN", updateEx.Code);

        var deleteEx = await Assert.ThrowsAsync<AnswerException>(() =>
            AnswerHandlers.Handle(new DeleteExpertAnswerCommand(999, 10, 99), CancellationToken.None));
        Assert.Equal("FORBIDDEN", deleteEx.Code);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // FULL API & ROLE ENFORCEMENT TESTS (WebApplicationFactory)
    // ═══════════════════════════════════════════════════════════════════════

    private sealed class AlumniApiFactory : WebApplicationFactory<Program>
    {
        public const string Key = "test-only-signing-key-with-at-least-64-bytes-for-fhub-security-2026";
        public Mock<IWorkflowRepository> WorkflowRepository { get; } = new();
        public Mock<IArticleRepository> ArticleRepository { get; } = new();
        public Mock<IAnswerRepository> AnswerRepository { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Key", Key);
            builder.UseSetting("Jwt:Issuer", "test");
            builder.UseSetting("Jwt:Audience", "test");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IWorkflowRepository>();
                services.RemoveAll<IArticleRepository>();
                services.RemoveAll<IAnswerRepository>();
                services.AddSingleton(WorkflowRepository.Object);
                services.AddSingleton(ArticleRepository.Object);
                services.AddSingleton(AnswerRepository.Object);
            });
        }

        public HttpClient CreateAuthenticatedClient(string? role = "Alumni", string subject = "200")
        {
            var client = CreateClient();
            if (role is not null)
            {
                var token = new JwtSecurityToken(
                    "test",
                    "test",
                    [new Claim("sub", subject), new Claim("role", role)],
                    DateTime.UtcNow.AddHours(-1),
                    DateTime.UtcNow.AddHours(1),
                    new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256));
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
            }
            return client;
        }
    }

    [Theory]
    [InlineData(null, 401)]
    [InlineData("Student", 403)]
    [InlineData("SchoolRepresentative", 403)]
    [InlineData("Admin", 403)]
    public async Task Alumni_only_write_endpoints_enforce_alumni_role(string? role, int expectedStatus)
    {
        await using var factory = new AlumniApiFactory();
        using var client = factory.CreateAuthenticatedClient(role);

        var wfResp = await client.PostAsJsonAsync("/api/content/alumni/workflows", new CreateWorkflowRequest(
            "Valid Workflow Title", null, null, [new WorkflowStepRequest(1, "Step 1", "Content 1")]));
        Assert.Equal(expectedStatus, (int)wfResp.StatusCode);

        var artResp = await client.PostAsJsonAsync("/api/content/alumni/articles", new ArticleRequest(
            "Valid Career Article Title", "<p>Valid content body here.</p>", ArticleType: "CAREER_ARTICLE"));
        Assert.Equal(expectedStatus, (int)artResp.StatusCode);

        var ansResp = await client.PostAsJsonAsync("/api/content/alumni/questions/10/answers", new CreateExpertAnswerRequest(
            "<p>Valid expert answer body with sufficient length.</p>"));
        Assert.Equal(expectedStatus, (int)ansResp.StatusCode);
    }

    [Fact]
    public async Task Alumni_can_execute_all_three_functions_end_to_end_via_http()
    {
        await using var factory = new AlumniApiFactory();
        using var client = factory.CreateAuthenticatedClient(role: "Alumni", subject: "200");

        // 1. Create Industry Workflow
        factory.WorkflowRepository
            .Setup(r => r.Add(It.IsAny<Workflow>()))
            .Callback<Workflow>(w => w.WorkflowId = 301);

        var wfCreate = await client.PostAsJsonAsync("/api/content/alumni/workflows", new CreateWorkflowRequest(
            "Quy trình thiết kế Microservices chuẩn Production",
            "Tóm tắt quy trình thiết kế hệ thống cho kỹ sư phần mềm.",
            CourseId: 10,
            Steps:
            [
                new WorkflowStepRequest(1, "Xác định Bounded Context", "Phân tích nghiệp vụ theo Domain-Driven Design.", null),
                new WorkflowStepRequest(2, "Thiết kế API Contract", "Định nghĩa OpenAPI và xử lý lỗi chuẩn.", "https://cdn.fhub.com.vn/steps/api.png")
            ],
            SemanticTagIds: [1, 2],
            Status: "PUBLISHED"));

        Assert.Equal(HttpStatusCode.Created, wfCreate.StatusCode);
        var wfBody = await wfCreate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(wfBody.GetProperty("success").GetBoolean());
        Assert.Equal(301, wfBody.GetProperty("data").GetProperty("workflowId").GetInt64());
        Assert.Equal("PUBLISHED", wfBody.GetProperty("data").GetProperty("status").GetString());

        // 2. Create Career & Industry Article
        factory.ArticleRepository
            .Setup(r => r.Add(It.IsAny<Article>()))
            .Callback<Article>(a =>
            {
                a.ArticleId = 401;
                a.Version = 11;
            });

        var artCreate = await client.PostAsJsonAsync("/api/content/alumni/articles", new ArticleRequest(
            "Kinh nghiệm phỏng vấn vị trí Backend Engineer tại các công ty Product",
            "<h2>Chuẩn bị kiến thức nền tảng</h2><p>Nắm vững cấu trúc dữ liệu, giải thuật và cơ sở dữ liệu PostgreSQL.</p>",
            Summary: "Chia sẻ thực tế từ cựu sinh viên.",
            CoverImageUrl: "https://cdn.fhub.com.vn/articles/backend-interview.png",
            Status: "PUBLISHED",
            SemanticTagIds: [5],
            ArticleType: "CAREER_ARTICLE"));

        Assert.Equal(HttpStatusCode.Created, artCreate.StatusCode);
        Assert.Equal("\"11\"", artCreate.Headers.ETag?.Tag);
        var artBody = await artCreate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("CAREER_ARTICLE", artBody.GetProperty("data").GetProperty("articleType").GetString());

        // 3. Answer Question as an Alumni Expert
        factory.AnswerRepository
            .Setup(r => r.FindQuestionAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Question
            {
                QuestionId = 10,
                AuthorUserId = 50,
                Title = "Hỏi về kinh nghiệm tối ưu truy vấn PostgreSQL?",
                Body = "<p>Làm sao để đọc EXPLAIN ANALYZE hiệu quả?</p>",
                Status = "OPEN"
            });
        factory.AnswerRepository
            .Setup(r => r.AddAnswer(It.IsAny<Answer>()))
            .Callback<Answer>(a => a.AnswerId = 501);

        var ansCreate = await client.PostAsJsonAsync("/api/content/alumni/questions/10/answers", new CreateExpertAnswerRequest(
            "<p>Bạn nên chú ý vào <strong>Seq Scan</strong> trên bảng lớn và kiểm tra xem Index có được sử dụng đúng thứ tự cột hay không.</p>",
            IsAnonymous: false));

        Assert.Equal(HttpStatusCode.Created, ansCreate.StatusCode);
        var ansBody = await ansCreate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(ansBody.GetProperty("success").GetBoolean());
        Assert.Equal(501, ansBody.GetProperty("data").GetProperty("answerId").GetInt64());
        Assert.False(ansBody.GetProperty("data").GetProperty("isModeratorVerified").GetBoolean());
    }
}

