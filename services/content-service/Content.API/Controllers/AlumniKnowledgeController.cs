using System.Globalization;
using System.Security.Claims;
using Content.Application.DTOs.Answers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Answers;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Answers;
using Content.Application.Features.Queries.Articles;
using Content.Application.Features.Queries.Workflows;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

/// <summary>
/// Verified Industry Knowledge endpoints for Alumni Experts:
/// 1. Create Industry Workflow
/// 2. Create Career and Industry Article
/// 3. Answer Questions as an Alumni Expert
/// </summary>
[ApiController]
[Produces("application/json")]
[RequestSizeLimit(1_048_576)]
public sealed class AlumniKnowledgeController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid subject claim is required.");

    // ═══════════════════════════════════════════════════════════════════════
    // 1. CREATE INDUSTRY WORKFLOW (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a new Industry Workflow as an Alumni Expert.
    /// Role: Alumni
    /// </summary>
    [HttpPost("api/content/alumni/workflows")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateIndustryWorkflow(
        [FromBody] CreateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateWorkflowCommand(UserId, request), ct);
        return CreatedAtAction(nameof(GetIndustryWorkflowById), new { id = result.WorkflowId }, OkData(result));
    }

    /// <summary>
    /// List Industry Workflows.
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/workflows")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowPage>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListIndustryWorkflows(
        [FromQuery] long? courseId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool mine = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        CancellationToken ct = default)
    {
        var page = await mediator.Send(new GetWorkflowsListQuery(UserId, courseId, search, mine, pageNumber, pageSize, sortBy), ct);
        return Ok(OkData(page));
    }

    /// <summary>
    /// Get Industry Workflow detail by ID.
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIndustryWorkflowById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetWorkflowDetailQuery(UserId, id), ct);
        return Ok(OkData(result));
    }

    /// <summary>
    /// Update an Industry Workflow owned by the Alumni Expert.
    /// Role: Alumni
    /// </summary>
    [HttpPut("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateIndustryWorkflow(
        long id,
        [FromBody] UpdateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateWorkflowCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    /// <summary>
    /// Soft-delete an Industry Workflow owned by the Alumni Expert.
    /// Role: Alumni
    /// </summary>
    [HttpDelete("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteIndustryWorkflow(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteWorkflowCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Industry workflow deleted successfully.", null));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 2. CREATE CAREER AND INDUSTRY ARTICLE (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a new Career or Industry Article as an Alumni Expert.
    /// Supports ArticleType in { "CAREER_ARTICLE", "INDUSTRY_ARTICLE", "ARTICLE" }.
    /// Role: Alumni
    /// </summary>
    [HttpPost("api/content/alumni/articles")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<ArticleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateCareerOrIndustryArticle(
        [FromBody] ArticleRequest request,
        CancellationToken ct = default)
    {
        var article = await mediator.Send(new CreateAlumniArticleCommand(UserId, request), ct);
        SetEtag(article.Version);
        return CreatedAtAction(nameof(GetCareerOrIndustryArticle), new { id = article.ArticleId }, OkData(article));
    }

    /// <summary>
    /// Update an existing Career or Industry Article owned by the Alumni Expert.
    /// Requires strong ETag in If-Match header.
    /// Role: Alumni
    /// </summary>
    [HttpPut("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<ArticleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCareerOrIndustryArticle(
        long id,
        [FromBody] ArticleRequest request,
        CancellationToken ct = default)
    {
        var article = await mediator.Send(new UpdateAlumniArticleCommand(UserId, id, RequiredVersion(), request), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    /// <summary>
    /// Soft-delete a Career or Industry Article owned by the Alumni Expert.
    /// Requires strong ETag in If-Match header.
    /// Role: Alumni
    /// </summary>
    [HttpDelete("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteCareerOrIndustryArticle(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteAlumniArticleCommand(UserId, id, RequiredVersion()), ct);
        return Ok(new ApiResponse<object>(true, "Article deleted.", null));
    }

    /// <summary>
    /// Get a Career or Industry Article detail by ID.
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<ArticleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCareerOrIndustryArticle(long id, CancellationToken ct = default)
    {
        var article = await mediator.Send(new GetAlumniArticleQuery(UserId, id), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    /// <summary>
    /// List Career and Industry Articles with optional filtering.
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/articles")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<ArticlePage>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCareerOrIndustryArticles(
        [FromQuery] string? search = null,
        [FromQuery] long? authorUserId = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false,
        [FromQuery] string? status = null,
        [FromQuery] string? articleType = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var page = await mediator.Send(new GetAlumniArticlesQuery(
            UserId, search, authorUserId, semanticTagId, mine, status, pageNumber, pageSize, articleType), ct);
        return Ok(OkData(page));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 3. ANSWER QUESTIONS AS AN ALUMNI EXPERT (Role: Alumni)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Answer an open question as an Alumni Expert.
    /// Role: Alumni
    /// </summary>
    [HttpPost("api/content/alumni/questions/{questionId:long}/answers")]
    [HttpPost("api/content/questions/{questionId:long}/answers")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<AnswerDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateExpertAnswer(
        long questionId,
        [FromBody] CreateExpertAnswerRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateExpertAnswerCommand(UserId, questionId, request), ct);
        return CreatedAtAction(
            nameof(GetExpertAnswerById),
            new { questionId = result.QuestionId, answerId = result.AnswerId },
            OkData(result));
    }

    /// <summary>
    /// List answers for a question (verified answers ordered first).
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/questions/{questionId:long}/answers")]
    [HttpGet("api/content/questions/{questionId:long}/answers")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<AnswerPage>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListQuestionAnswers(
        long questionId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var page = await mediator.Send(new GetQuestionAnswersQuery(UserId, questionId, pageNumber, pageSize), ct);
        return Ok(OkData(page));
    }

    /// <summary>
    /// Get a single answer detail by ID.
    /// Role: Alumni, Student
    /// </summary>
    [HttpGet("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]
    [HttpGet("api/content/questions/{questionId:long}/answers/{answerId:long}")]
    [Authorize(Roles = "Alumni,Student")]
    [ProducesResponseType(typeof(ApiResponse<AnswerDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetExpertAnswerById(
        long questionId,
        long answerId,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetAnswerDetailQuery(UserId, questionId, answerId), ct);
        return Ok(OkData(result));
    }

    /// <summary>
    /// Update an existing Alumni Expert answer (only the original author may update).
    /// Role: Alumni
    /// </summary>
    [HttpPut("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]
    [HttpPut("api/content/questions/{questionId:long}/answers/{answerId:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<AnswerDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateExpertAnswer(
        long questionId,
        long answerId,
        [FromBody] UpdateExpertAnswerRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateExpertAnswerCommand(UserId, questionId, answerId, request), ct);
        return Ok(OkData(result));
    }

    /// <summary>
    /// Soft-delete an existing Alumni Expert answer (only the original author may delete).
    /// Role: Alumni
    /// </summary>
    [HttpDelete("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]
    [HttpDelete("api/content/questions/{questionId:long}/answers/{answerId:long}")]
    [Authorize(Roles = "Alumni")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteExpertAnswer(
        long questionId,
        long answerId,
        CancellationToken ct = default)
    {
        await mediator.Send(new DeleteExpertAnswerCommand(UserId, questionId, answerId), ct);
        return Ok(new ApiResponse<object>(true, "Expert answer deleted successfully.", null));
    }

    // ─── Q&A Question Support Endpoints ──────────────────────────────────────

    /// <summary>
    /// Create a new Question in the Q&amp;A knowledge base.
    /// Role: Student, Alumni
    /// </summary>
    [HttpPost("api/content/questions")]
    [Authorize(Roles = "Student,Alumni")]
    [ProducesResponseType(typeof(ApiResponse<QuestionDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateQuestion(
        [FromBody] CreateQuestionRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateQuestionCommand(UserId, request), ct);
        return CreatedAtAction(nameof(GetQuestionById), new { questionId = result.QuestionId }, OkData(result));
    }

    /// <summary>
    /// Get Question detail by ID.
    /// Role: Student, Alumni
    /// </summary>
    [HttpGet("api/content/questions/{questionId:long}")]
    [Authorize(Roles = "Student,Alumni")]
    [ProducesResponseType(typeof(ApiResponse<QuestionDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuestionById(long questionId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetQuestionDetailQuery(UserId, questionId), ct);
        return Ok(OkData(result));
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private void SetEtag(uint version) => Response.Headers.ETag = $"\"{version}\"";

    private uint RequiredVersion()
    {
        var value = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(value))
            throw new ArticleException("PRECONDITION_REQUIRED", "Send the article ETag in If-Match.");
        if (value.Length < 3 || value[0] != '"' || value[^1] != '"'
            || !uint.TryParse(value[1..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version == 0)
            throw new ArticleException("INVALID_VERSION", "If-Match must contain one quoted numeric article version.");
        return version;
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}

