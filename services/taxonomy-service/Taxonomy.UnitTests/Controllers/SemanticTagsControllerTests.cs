using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Taxonomy.API.Controllers;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTagById;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTags;
using Xunit;

namespace Taxonomy.UnitTests.Controllers;

public class SemanticTagsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly SemanticTagsController _controller;

    public SemanticTagsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _controller = new SemanticTagsController(_mediatorMock.Object);

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "42"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "TestAuth"));

        var httpContext = new DefaultHttpContext { User = user };
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
    }

    [Fact]
    public async Task GetTags_ShouldReturnOk_WithPagedResult()
    {
        var paged = PagedResult<SemanticTagDto>.Create(
            new List<SemanticTagDto>
            {
                new() { SemanticTagId = 1, TagName = "csharp", NormalizedName = "csharp", Status = "ACTIVE", UsageCount = 10 }
            },
            1, 1, 20
        );

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetSemanticTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);

        var result = await _controller.GetTags("csharp", "ACTIVE", false, "usage", "desc", 1, 20, CancellationToken.None);

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<SemanticTagDto>>>().Subject;
        response.Data.TotalCount.Should().Be(1);
        response.Data.Items.First().TagName.Should().Be("csharp");
    }

    [Fact]
    public async Task GetTagById_ShouldReturnOk_WithTagDetail()
    {
        var detail = new SemanticTagDetailDto
        {
            SemanticTagId = 5,
            TagName = "dotnet",
            NormalizedName = "dotnet",
            Description = "Framework .NET",
            Status = "ACTIVE",
            UsageCount = 15
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetSemanticTagByIdQuery>(q => q.SemanticTagId == 5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        var result = await _controller.GetTagById(5, CancellationToken.None);

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<SemanticTagDetailDto>>().Subject;
        response.Data.SemanticTagId.Should().Be(5);
        response.Data.TagName.Should().Be("dotnet");
    }

    [Fact]
    public async Task CreateTag_ShouldReturnCreatedAtAction_WhenValid()
    {
        var request = new CreateSemanticTagRequest
        {
            TagName = "react",
            Description = "React library",
            IsAiGenerated = false,
            Status = "ACTIVE"
        };
        var createdDto = new SemanticTagDto
        {
            SemanticTagId = 10,
            TagName = "react",
            NormalizedName = "react",
            Description = "React library",
            Status = "ACTIVE"
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<CreateSemanticTagCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        var result = await _controller.CreateTag(request, CancellationToken.None);

        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(SemanticTagsController.GetTagById));
        var response = createdResult.Value.Should().BeOfType<ApiResponse<SemanticTagDto>>().Subject;
        response.Data.SemanticTagId.Should().Be(10);
    }

    [Fact]
    public async Task CreateTag_ShouldUseDefaultStatusAndIsAiGenerated_WhenNullInRequest()
    {
        var request = new CreateSemanticTagRequest { TagName = "vue" };
        var createdDto = new SemanticTagDto
        {
            SemanticTagId = 11,
            TagName = "vue",
            NormalizedName = "vue",
            Status = "ACTIVE"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<CreateSemanticTagCommand>(c => c.Status == "ACTIVE" && !c.IsAiGenerated), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        var result = await _controller.CreateTag(request, CancellationToken.None);

        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var response = createdResult.Value.Should().BeOfType<ApiResponse<SemanticTagDto>>().Subject;
        response.Data.SemanticTagId.Should().Be(11);
    }

    [Fact]
    public async Task UpdateTag_ShouldReturnOk_WhenValid()
    {
        var request = new UpdateSemanticTagRequest
        {
            TagName = "angular",
            Description = "Angular Framework",
            Status = "ACTIVE"
        };
        var updatedDto = new SemanticTagDto
        {
            SemanticTagId = 12,
            TagName = "angular",
            Description = "Angular Framework",
            Status = "ACTIVE"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<UpdateSemanticTagCommand>(c => c.SemanticTagId == 12), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedDto);

        var result = await _controller.UpdateTag(12, request, CancellationToken.None);

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<SemanticTagDto>>().Subject;
        response.Data.TagName.Should().Be("angular");
    }

    [Fact]
    public async Task MergeTags_ShouldReturnOk_WithMergeResult()
    {
        var request = new MergeSemanticTagsRequest
        {
            DestinationTagId = 1,
            SourceTagIds = new List<long> { 2, 3 }
        };
        var mergeResult = new MergeSemanticTagsResultDto
        {
            DestinationTagId = 1,
            DestinationTagName = "dest",
            MergedSourceTagIds = new List<long> { 2, 3 },
            Message = "Gộp thẻ thành công."
        };

        _mediatorMock.Setup(m => m.Send(It.Is<MergeSemanticTagsCommand>(c => c.DestinationTagId == 1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mergeResult);

        var result = await _controller.MergeTags(request, CancellationToken.None);

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<MergeSemanticTagsResultDto>>().Subject;
        response.Data.MergedSourceTagIds.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeleteTag_ShouldReturnOk_WhenSuccessful()
    {
        var apiResponse = ApiResponse.Ok("Xóa thẻ thành công.");
        _mediatorMock.Setup(m => m.Send(It.Is<DeleteSemanticTagCommand>(c => c.SemanticTagId == 7), It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        var result = await _controller.DeleteTag(7, CancellationToken.None);

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
    }

    [Fact]
    public async Task Actions_ShouldThrowUnauthorizedAccessException_WhenUserClaimsMissing()
    {
        _controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        var request = new CreateSemanticTagRequest { TagName = "unauth" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _controller.CreateTag(request, CancellationToken.None));
    }

    [Fact]
    public async Task Actions_ShouldUseHeaderUserId_WhenClaimMissing()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-User-Id"] = "99";
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var request = new CreateSemanticTagRequest { TagName = "headertag" };
        var createdDto = new SemanticTagDto { SemanticTagId = 99, TagName = "headertag" };
        _mediatorMock.Setup(m => m.Send(It.Is<CreateSemanticTagCommand>(c => c.CreatedByUserId == 99), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        var result = await _controller.CreateTag(request, CancellationToken.None);

        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.Should().NotBeNull();
    }
}
