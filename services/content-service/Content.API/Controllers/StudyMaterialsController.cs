using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Commands.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/study-materials")]
[Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
public sealed class StudyMaterialsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new StudyMaterialException("UNAUTHORIZED", "A valid subject claim is required.");

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(52_428_800)] // 50 MB
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] long courseId,
        [FromForm] string title,
        [FromForm] string? description = null,
        [FromForm] long[]? semanticTagIds = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new StudyMaterialException("VALIDATION_ERROR", "A non-empty file must be uploaded.");
        }

        var request = new UploadMaterialFileRequest(courseId, title, description, semanticTagIds);
        await using var stream = file.OpenReadStream();

        var command = new UploadStudyMaterialFileCommand(
            UserId,
            request,
            stream,
            file.FileName,
            file.ContentType,
            file.Length);

        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.StudyMaterialId }, OkData(result));
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] long? courseId = null,
        [FromQuery] string? materialType = null,
        [FromQuery] string? search = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        CancellationToken ct = default)
    {
        var query = new GetStudyMaterialsListQuery(
            UserId,
            courseId,
            materialType,
            search,
            semanticTagId,
            mine,
            pageNumber,
            pageSize,
            sortBy);

        var page = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetStudyMaterialDetailQuery(UserId, id), ct);
        return Ok(OkData(result));
    }

    [HttpPost("link")]
    public async Task<IActionResult> AddLink([FromBody] AddMaterialLinkRequest request, CancellationToken ct)
    {
        var command = new AddStudyMaterialLinkCommand(UserId, request);
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.StudyMaterialId }, OkData(result));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateMaterialMetadataRequest request, CancellationToken ct)
    {
        var command = new UpdateStudyMaterialMetadataCommand(UserId, id, request);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteStudyMaterialCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Study material deleted.", null));
    }

    [HttpGet("{id:long}/download")]
    public async Task<IActionResult> Download(long id, CancellationToken ct)
    {
        var download = await mediator.Send(new DownloadStudyMaterialQuery(UserId, id), ct);
        return File(download.FileStream, download.ContentType, download.FileName);
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}

