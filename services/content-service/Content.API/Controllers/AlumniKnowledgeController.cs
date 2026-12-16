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

// Controller quản lý tri thức ngành từ cựu sinh viên (Alumni): quy trình ngành, bài viết nghề nghiệp và giải đáp Q&A
[ApiController]
[Produces("application/json")]
[RequestSizeLimit(1_048_576)] // Giới hạn kích thước request tối đa 1MiB
public sealed class AlumniKnowledgeController(IMediator mediator) : ControllerBase
{
    // Lấy UserId từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid subject claim is required.");

    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    // --- 1. Quản lý quy trình ngành (Industry Workflow) ---

    // Tạo mới một quy trình ngành với vai trò cựu sinh viên (Alumni)
    [HttpPost("api/content/alumni/workflows")]
    [Authorize(Roles = "Alumni")] // Chỉ cho phép vai trò Alumni tạo quy trình ngành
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

    // Lấy danh sách quy trình ngành có phân trang và bộ lọc
    [HttpGet("api/content/alumni/workflows")]
    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student xem danh sách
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

    // Xem chi tiết một quy trình ngành theo ID
    [HttpGet("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student xem chi tiết
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIndustryWorkflowById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetWorkflowDetailQuery(UserId, id), ct);
        return Ok(OkData(result));
    }

    // Cập nhật quy trình ngành thuộc sở hữu của cựu sinh viên
    [HttpPut("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu mới có quyền chỉnh sửa
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateIndustryWorkflow(
        long id,
        [FromBody] UpdateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateWorkflowCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    // Xóa mềm quy trình ngành thuộc sở hữu của cựu sinh viên
    [HttpDelete("api/content/alumni/workflows/{id:long}")]
    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu mới có quyền xóa
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteIndustryWorkflow(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteWorkflowCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Industry workflow deleted successfully.", null));
    }

    // --- 2. Quản lý bài viết nghề nghiệp và ngành (Career / Industry Article) ---

    // Tạo bài viết nghề nghiệp hoặc kiến thức ngành (hỗ trợ CAREER_ARTICLE, INDUSTRY_ARTICLE, ARTICLE)
    [HttpPost("api/content/alumni/articles")]
    [Authorize(Roles = "Alumni")] // Chỉ cho phép vai trò Alumni đăng bài
    [ProducesResponseType(typeof(ApiResponse<ArticleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateCareerOrIndustryArticle(
        [FromBody] ArticleRequest request,
        CancellationToken ct = default)
    {
        var article = await mediator.Send(new CreateAlumniArticleCommand(UserId, request), ct);
        SetEtag(article.Version); // Gắn ETag để kiểm soát xung đột phiên bản
        return CreatedAtAction(nameof(GetCareerOrIndustryArticle), new { id = article.ArticleId }, OkData(article));
    }

    // Cập nhật bài viết nghề nghiệp/ngành của Alumni (yêu cầu header If-Match chứa ETag hiện tại)
    [HttpPut("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu mới được cập nhật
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

    // Xóa mềm bài viết nghề nghiệp/ngành của Alumni (yêu cầu header If-Match chứa ETag hiện tại)
    [HttpDelete("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu mới được xóa
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteCareerOrIndustryArticle(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteAlumniArticleCommand(UserId, id, RequiredVersion()), ct);
        return Ok(new ApiResponse<object>(true, "Article deleted.", null));
    }

    // Xem chi tiết một bài viết nghề nghiệp/ngành theo ID
    [HttpGet("api/content/alumni/articles/{id:long}")]
    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student đọc bài viết
    [ProducesResponseType(typeof(ApiResponse<ArticleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCareerOrIndustryArticle(long id, CancellationToken ct = default)
    {
        var article = await mediator.Send(new GetAlumniArticleQuery(UserId, id), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    // Lấy danh sách bài viết nghề nghiệp/ngành có bộ lọc tìm kiếm, tác giả, tag và trạng thái
    [HttpGet("api/content/alumni/articles")]
    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student duyệt danh sách bài viết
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

    // --- 3. Giải đáp câu hỏi với vai trò chuyên gia cựu sinh viên (Alumni Expert) ---

    // Gửi câu trả lời chuyên gia cho một câu hỏi đang mở
    [HttpPost("api/content/alumni/questions/{questionId:long}/answers")]

    [Authorize(Roles = "Alumni")] // Chỉ vai trò Alumni được trả lời với tư cách chuyên gia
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

    // Lấy danh sách câu trả lời của một câu hỏi (ưu tiên các câu trả lời đã xác thực lên đầu)
    [HttpGet("api/content/alumni/questions/{questionId:long}/answers")]

    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student xem câu trả lời
    [ProducesResponseType(typeof(ApiResponse<AnswerPage>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListQuestionAnswers(
        long questionId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var page = await mediator.Send(new GetQuestionAnswersQuery(UserId, questionId, pageNumber, pageSize, IsPrivileged), ct);
        return Ok(OkData(page));
    }

    // Xem chi tiết một câu trả lời theo ID
    [HttpGet("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]

    [Authorize(Roles = "Alumni,Student")] // Cho phép Alumni và Student xem chi tiết câu trả lời
    [ProducesResponseType(typeof(ApiResponse<AnswerDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetExpertAnswerById(
        long questionId,
        long answerId,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetAnswerDetailQuery(UserId, questionId, answerId, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    // Cập nhật câu trả lời chuyên gia (chỉ tác giả gốc được phép sửa)
    [HttpPut("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]

    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu câu trả lời được cập nhật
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

    // Xóa mềm câu trả lời chuyên gia (chỉ tác giả gốc được phép xóa)
    [HttpDelete("api/content/alumni/questions/{questionId:long}/answers/{answerId:long}")]

    [Authorize(Roles = "Alumni")] // Chỉ Alumni sở hữu câu trả lời được xóa
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteExpertAnswer(
        long questionId,
        long answerId,
        CancellationToken ct = default)
    {
        await mediator.Send(new DeleteExpertAnswerCommand(UserId, questionId, answerId), ct);
        return Ok(new ApiResponse<object>(true, "Expert answer deleted successfully.", null));
    }

    // --- Các endpoint hỗ trợ tạo và xem câu hỏi Q&A ---

    // Tạo câu hỏi mới trong kho tri thức Q&A
    [HttpPost("api/content/alumni/questions")]
    [Authorize(Roles = "Student,Alumni")] // Cho phép sinh viên và cựu sinh viên đặt câu hỏi
    [ProducesResponseType(typeof(ApiResponse<QuestionDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateQuestion(
        [FromBody] CreateQuestionRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateQuestionCommand(UserId, request), ct);
        return CreatedAtAction(nameof(GetQuestionById), new { questionId = result.QuestionId }, OkData(result));
    }

    // Xem chi tiết một câu hỏi theo ID
    [HttpGet("api/content/alumni/questions/{questionId:long}")]
    [Authorize(Roles = "Student,Alumni")] // Cho phép sinh viên và cựu sinh viên xem câu hỏi
    [ProducesResponseType(typeof(ApiResponse<QuestionDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuestionById(long questionId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetQuestionDetailQuery(UserId, questionId, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    // --- Các hàm hỗ trợ nội bộ ---

    // Gắn phiên bản dữ liệu vào header ETag của response
    private void SetEtag(uint version) => Response.Headers.ETag = $"\"{version}\"";

    // Đọc và kiểm tra tính hợp lệ của phiên bản ETag từ header If-Match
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

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}

