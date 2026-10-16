using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

/// <summary>
/// Unit tests for Workflow Management handler logic.
/// All tests use Moq for the repository; no EF Core or DB is involved.
/// </summary>
public sealed class WorkflowHandlerTests
{
    private readonly Mock<IWorkflowRepository> _repository = new();

    private WorkflowCommandHandlers CommandHandlers =>
        new(_repository.Object, TimeProvider.System);

    private WorkflowQueryHandlers QueryHandlers =>
        new(_repository.Object);

    // ─── Factories ──────────────────────────────────────────────────────────

    private static CreateWorkflowRequest ValidCreateRequest(string? title = null) => new(
        title ?? "Cách debug NullPointerException trong Java",
        "Tóm tắt workflow hữu ích",
        CourseId: 42,
        Steps: new List<WorkflowStepRequest>
        {
            new(1, "Đọc stack trace", "Xem dòng đầu tiên của stack trace để xác định vị trí lỗi.", null),
            new(2, "Đặt breakpoint", "Dùng IDE để đặt breakpoint tại dòng lỗi.", "https://example.com/img.png")
        },
        SemanticTagIds: [10, 20]);

    private static UpdateWorkflowRequest ValidUpdateRequest(string status = "PUBLISHED") => new(
        "Cách debug – cập nhật",
        "Tóm tắt mới",
        CourseId: 42,
        Status: status,
        Steps: new List<WorkflowStepRequest>
        {
            new(1, "Bước mới 1", "Nội dung bước 1 mới.", null)
        },
        SemanticTagIds: [30]);

    private Workflow CreateSampleWorkflow(
        long id = 1,
        long authorId = 100,
        string status = "DRAFT",
        bool deleted = false)
    {
        var workflow = new Workflow
        {
            WorkflowId   = id,
            AuthorUserId = authorId,
            CourseId     = 42,
            Title        = "Workflow mẫu",
            Summary      = "Tóm tắt mẫu",
            Status       = status,
            IsPinned     = false,
            AreCommentsLocked = false,
            PublishedAt  = status == "PUBLISHED" ? DateTime.UtcNow.AddHours(-1) : null,
            CreatedAt    = DateTime.UtcNow.AddDays(-1),
            UpdatedAt    = DateTime.UtcNow.AddDays(-1),
            DeletedAt    = deleted ? DateTime.UtcNow : null
        };

        workflow.WorkflowSteps.Add(new WorkflowStep
        {
            WorkflowStepId = 1,
            WorkflowId     = id,
            StepNumber     = 1,
            Title          = "Bước 1",
            Content        = "Nội dung bước 1",
            CreatedAt      = DateTime.UtcNow.AddDays(-1),
            UpdatedAt      = DateTime.UtcNow.AddDays(-1)
        });

        _repository
            .Setup(r => r.FindAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(workflow);

        return workflow;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // CREATE TESTS
    // ═══════════════════════════════════════════════════════════════════════

    #region Create Workflow Tests

    [Fact]
    public async Task Create_valid_workflow_persists_with_draft_status()
    {
        var command = new CreateWorkflowCommand(100, ValidCreateRequest());
        Workflow? saved = null;
        _repository.Setup(r => r.Add(It.IsAny<Workflow>()))
                   .Callback<Workflow>(w => saved = w);

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("DRAFT", result.Status);
        Assert.Equal(100, result.AuthorUserId);
        Assert.Equal(42, result.CourseId);
        Assert.Equal("Cách debug NullPointerException trong Java", result.Title);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal(1, result.Steps[0].StepNumber);
        Assert.Equal(2, result.Steps[1].StepNumber);
        Assert.Equal(new long[] { 10, 20 }, result.SemanticTagIds);
        Assert.Null(result.PublishedAt);
        _repository.Verify(r => r.SaveAsync(It.IsAny<Workflow>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_normalises_title_whitespace()
    {
        var command = new CreateWorkflowCommand(100, ValidCreateRequest("  Kỹ  năng   debug  "));

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Equal("Kỹ năng debug", result.Title);
    }

    [Fact]
    public async Task Create_without_steps_throws_validation_error()
    {
        var req = new CreateWorkflowRequest("Title", null, null, new List<WorkflowStepRequest>());
        var command = new CreateWorkflowCommand(100, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<Workflow>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_with_empty_title_throws_validation_error()
    {
        var req = new CreateWorkflowRequest(
            "   ", null, null,
            new List<WorkflowStepRequest> { new(1, "T", "C", null) });
        var command = new CreateWorkflowCommand(100, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Create_with_duplicate_step_numbers_throws_validation_error()
    {
        var req = new CreateWorkflowRequest(
            "Valid Title", null, null,
            new List<WorkflowStepRequest>
            {
                new(1, "Step A", "Content A", null),
                new(1, "Step B", "Content B", null) // duplicate
            });
        var command = new CreateWorkflowCommand(100, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
        Assert.Contains("Duplicate StepNumber", ex.Message);
    }

    [Fact]
    public async Task Create_with_step_number_zero_throws_validation_error()
    {
        var req = new CreateWorkflowRequest(
            "Valid Title", null, null,
            new List<WorkflowStepRequest> { new(0, "Step", "Content", null) });
        var command = new CreateWorkflowCommand(100, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Create_with_empty_step_content_throws_validation_error()
    {
        var req = new CreateWorkflowRequest(
            "Valid Title", null, null,
            new List<WorkflowStepRequest> { new(1, "Title", "   ", null) }); // blank content
        var command = new CreateWorkflowCommand(100, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Create_without_course_id_is_allowed()
    {
        var req = new CreateWorkflowRequest(
            "Workflow không có môn học", null, null,
            new List<WorkflowStepRequest> { new(1, "Bước 1", "Nội dung bước 1", null) });
        var command = new CreateWorkflowCommand(100, req);

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Null(result.CourseId);
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // UPDATE TESTS
    // ═══════════════════════════════════════════════════════════════════════

    #region Update Workflow Tests

    [Fact]
    public async Task Update_by_author_succeeds_and_replaces_steps()
    {
        var existing = CreateSampleWorkflow(1, authorId: 100);
        var command  = new UpdateWorkflowCommand(100, 1, ValidUpdateRequest("PUBLISHED"));

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Equal("PUBLISHED", result.Status);
        Assert.NotNull(result.PublishedAt);
        Assert.Single(result.Steps);
        Assert.Equal("Bước mới 1", result.Steps[0].Title);
        Assert.Equal(new long[] { 30 }, result.SemanticTagIds);
        _repository.Verify(r => r.SaveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_by_non_author_throws_forbidden()
    {
        CreateSampleWorkflow(1, authorId: 100);
        var command = new UpdateWorkflowCommand(999, 1, ValidUpdateRequest()); // different user

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<Workflow>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_non_existent_workflow_throws_not_found()
    {
        _repository.Setup(r => r.FindAsync(999, It.IsAny<CancellationToken>()))
                   .ReturnsAsync((Workflow?)null);

        var command = new UpdateWorkflowCommand(100, 999, ValidUpdateRequest());

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Update_deleted_workflow_throws_not_found()
    {
        CreateSampleWorkflow(1, authorId: 100, deleted: true);
        var command = new UpdateWorkflowCommand(100, 1, ValidUpdateRequest());

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Update_with_invalid_status_throws_validation_error()
    {
        CreateSampleWorkflow(1, authorId: 100);
        var command = new UpdateWorkflowCommand(100, 1, ValidUpdateRequest("UNKNOWN_STATUS"));

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Update_to_draft_clears_published_at()
    {
        var existing = CreateSampleWorkflow(1, authorId: 100, status: "PUBLISHED");
        var command  = new UpdateWorkflowCommand(100, 1, ValidUpdateRequest("DRAFT"));

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Equal("DRAFT", result.Status);
        Assert.Null(result.PublishedAt);
    }

    [Fact]
    public async Task Update_with_no_steps_throws_validation_error()
    {
        CreateSampleWorkflow(1, authorId: 100);
        var req     = new UpdateWorkflowRequest("Title", null, null, "DRAFT", new List<WorkflowStepRequest>());
        var command = new UpdateWorkflowCommand(100, 1, req);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // DELETE TESTS
    // ═══════════════════════════════════════════════════════════════════════

    #region Delete Workflow Tests

    [Fact]
    public async Task Delete_by_author_sets_deleted_at()
    {
        var existing = CreateSampleWorkflow(1, authorId: 100);
        var command  = new DeleteWorkflowCommand(100, 1);

        await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.NotNull(existing.DeletedAt);
        _repository.Verify(r => r.SaveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_by_non_author_throws_forbidden()
    {
        CreateSampleWorkflow(1, authorId: 100);
        var command = new DeleteWorkflowCommand(999, 1);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<Workflow>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_non_existent_workflow_throws_not_found()
    {
        _repository.Setup(r => r.FindAsync(999, It.IsAny<CancellationToken>()))
                   .ReturnsAsync((Workflow?)null);

        var command = new DeleteWorkflowCommand(100, 999);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Delete_already_deleted_workflow_throws_not_found()
    {
        CreateSampleWorkflow(1, authorId: 100, deleted: true);
        var command = new DeleteWorkflowCommand(100, 1);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // QUERY HANDLER TESTS
    // ═══════════════════════════════════════════════════════════════════════

    #region Query Handler Tests

    [Fact]
    public async Task Get_list_delegates_to_repository()
    {
        var expected = new WorkflowPage([], 0, 1, 20);
        var query    = new GetWorkflowsListQuery(100);
        _repository.Setup(r => r.ListAsync(query, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(expected);

        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.Same(expected, result);
        _repository.Verify(r => r.ListAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Get_detail_returns_published_workflow_for_any_student()
    {
        CreateSampleWorkflow(1, authorId: 100, status: "PUBLISHED");
        var query = new GetWorkflowDetailQuery(UserId: 999, WorkflowId: 1); // different student

        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.WorkflowId);
    }

    [Fact]
    public async Task Get_detail_draft_by_author_is_allowed()
    {
        CreateSampleWorkflow(1, authorId: 100, status: "DRAFT");
        var query = new GetWorkflowDetailQuery(UserId: 100, WorkflowId: 1); // same author

        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.Equal("DRAFT", result.Status);
    }

    [Fact]
    public async Task Get_detail_draft_by_non_author_throws_not_found()
    {
        CreateSampleWorkflow(1, authorId: 100, status: "DRAFT");
        var query = new GetWorkflowDetailQuery(UserId: 999, WorkflowId: 1); // non-author

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Get_detail_non_existent_workflow_throws_not_found()
    {
        _repository.Setup(r => r.FindAsync(999, It.IsAny<CancellationToken>()))
                   .ReturnsAsync((Workflow?)null);

        var query = new GetWorkflowDetailQuery(UserId: 100, WorkflowId: 999);

        var ex = await Assert.ThrowsAsync<WorkflowException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Get_detail_returns_steps_ordered_by_step_number()
    {
        var workflow = new Workflow
        {
            WorkflowId   = 5,
            AuthorUserId = 100,
            Status       = "PUBLISHED",
            Title        = "Test",
            CreatedAt    = DateTime.UtcNow,
            UpdatedAt    = DateTime.UtcNow
        };
        workflow.WorkflowSteps.Add(new WorkflowStep { WorkflowStepId = 3, StepNumber = 3, Title = "C", Content = "c", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        workflow.WorkflowSteps.Add(new WorkflowStep { WorkflowStepId = 1, StepNumber = 1, Title = "A", Content = "a", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        workflow.WorkflowSteps.Add(new WorkflowStep { WorkflowStepId = 2, StepNumber = 2, Title = "B", Content = "b", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        _repository.Setup(r => r.FindAsync(5, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(workflow);

        var result = await QueryHandlers.Handle(new GetWorkflowDetailQuery(100, 5), CancellationToken.None);

        Assert.Equal(1, result.Steps[0].StepNumber);
        Assert.Equal(2, result.Steps[1].StepNumber);
        Assert.Equal(3, result.Steps[2].StepNumber);
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // TEXT RULES UNIT TESTS
    // ═══════════════════════════════════════════════════════════════════════

    #region WorkflowTextRules Tests

    [Theory]
    [InlineData("  Kỹ  năng  debug  ", "Kỹ năng debug")]
    [InlineData("Hello   World", "Hello World")]
    [InlineData("Single", "Single")]
    public void NormalizeSingleLine_collapses_internal_whitespace(string input, string expected)
    {
        var result = Content.Application.Validators.Workflows.WorkflowTextRules.NormalizeSingleLine(input);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsTitleValid_rejects_empty_string()
    {
        var valid = Content.Application.Validators.Workflows.WorkflowTextRules.IsTitleValid("   ", out var error);
        Assert.False(valid);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void IsTitleValid_rejects_title_exceeding_300_chars()
    {
        var longTitle = new string('A', 301);
        var valid = Content.Application.Validators.Workflows.WorkflowTextRules.IsTitleValid(longTitle, out var error);
        Assert.False(valid);
        Assert.Contains("300", error);
    }

    [Fact]
    public void IsStatusValid_rejects_unknown_status()
    {
        var valid = Content.Application.Validators.Workflows.WorkflowTextRules.IsStatusValid("ARCHIVED", out var error);
        Assert.False(valid);
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData("DRAFT")]
    [InlineData("PUBLISHED")]
    public void IsStatusValid_accepts_allowed_statuses(string status)
    {
        var valid = Content.Application.Validators.Workflows.WorkflowTextRules.IsStatusValid(status, out _);
        Assert.True(valid);
    }

    #endregion
}
