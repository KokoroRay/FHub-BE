using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Articles;
using Content.Application.Features.Queries.Workflows;
using Content.Application.Validators.Articles;
using Content.Application.Validators.Workflows;

namespace Content.Tests;

public sealed class PublishingValidatorBoundaryTests
{
    [Fact]
    public void Workflow_update_validates_each_payload_field_and_null_payload()
    {
        var validator = new UpdateWorkflowValidator();
        var valid = new UpdateWorkflowRequest("Hướng dẫn học lập trình", "Tóm tắt hữu ích", 1, "PUBLISHED", new[] { new WorkflowStepRequest(1, "Bước đầu tiên", "Nội dung hướng dẫn học lập trình chi tiết.") }, new long[] { 1 });
        Assert.True(validator.Validate(new UpdateWorkflowCommand(1, 1, valid)).IsValid);
        Assert.False(validator.Validate(new UpdateWorkflowCommand(0, 0, null!)).IsValid);
        foreach (var request in new[] {
            valid with { Title = "" }, valid with { Summary = "<script>bad()</script>" },
            valid with { CourseId = -1 }, valid with { Status = "UNKNOWN" },
            valid with { SemanticTagIds = new long[] { -1 } }, valid with { Steps = Array.Empty<WorkflowStepRequest>() },
            valid with { Steps = new WorkflowStepRequest[] { null! } } })
            Assert.False(validator.Validate(new UpdateWorkflowCommand(1, 1, request)).IsValid);
    }

    [Fact]
    public void Alumni_article_update_validates_payload_fields_and_version()
    {
        var validator = new UpdateAlumniArticleValidator();
        var valid = new ArticleRequest("Kinh nghiệm phát triển phần mềm", "<p>Chia sẻ kinh nghiệm phát triển phần mềm dành cho sinh viên đại học.</p>", ArticleType: "CAREER_ARTICLE");
        Assert.True(validator.Validate(new UpdateAlumniArticleCommand(1, 1, 1, valid)).IsValid);
        Assert.True(validator.Validate(new UpdateAlumniArticleCommand(1, 1, 1, valid with { ArticleType = "" })).IsValid);
        Assert.False(validator.Validate(new UpdateAlumniArticleCommand(0, 0, 0, null!)).IsValid);
        foreach (var request in new[] {
            valid with { Title = "" }, valid with { Summary = "<script>bad()</script>" },
            valid with { Content = "" }, valid with { CoverImageUrl = "javascript:evil()" },
            valid with { Status = "UNKNOWN" }, valid with { ArticleType = "UNKNOWN" },
            valid with { SemanticTagIds = new long[] { -1 } } })
            Assert.False(validator.Validate(new UpdateAlumniArticleCommand(1, 1, 1, request)).IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("học lập trình", true)]
    [InlineData("<script>bad()</script>", false)]
    [InlineData("DROP TABLE users", false)]
    [InlineData("bad\0text", false)]
    public void Publishing_list_search_rejects_malicious_input(string? search, bool expected)
    {
        Assert.Equal(expected, new GetWorkflowsListValidator().Validate(new GetWorkflowsListQuery(1, Search: search)).IsValid);
        Assert.Equal(expected, new GetAlumniArticlesValidator().Validate(new GetAlumniArticlesQuery(1, Search: search)).IsValid);
    }

    [Fact]
    public void List_filters_enforce_paging_positive_ids_sort_and_draft_ownership()
    {
        var workflows = new GetWorkflowsListValidator();
        Assert.False(workflows.Validate(new GetWorkflowsListQuery(0, CourseId: -1, PageNumber: 0, PageSize: 101, SortBy: "unknown")).IsValid);
        Assert.True(workflows.Validate(new GetWorkflowsListQuery(1, CourseId: 1, SortBy: "title_asc")).IsValid);
        var articles = new GetAlumniArticlesValidator();
        Assert.False(articles.Validate(new GetAlumniArticlesQuery(0, AuthorUserId: -1, SemanticTagId: -1, Status: "UNKNOWN", PageNumber: 0, PageSize: 101, ArticleType: "UNKNOWN")).IsValid);
        Assert.False(articles.Validate(new GetAlumniArticlesQuery(1, Status: "DRAFT")).IsValid);
        Assert.True(articles.Validate(new GetAlumniArticlesQuery(1, Mine: true, Status: "DRAFT", AuthorUserId: 1)).IsValid);
        Assert.False(articles.Validate(new GetAlumniArticlesQuery(1, Mine: true, AuthorUserId: 2)).IsValid);
    }
}

