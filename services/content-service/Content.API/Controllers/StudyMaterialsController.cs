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
    [RequestSizeLimit(209_715_200)] // 200 MB total for multi-file upload
    [RequestFormLimits(MultipartBodyLengthLimit = 209_715_200)]
    public async Task<IActionResult> Upload(
        IFormFile? file = null,
        [FromForm] long? courseId = null,
        [FromForm] string title = "",
        [FromForm] string? description = null,
        [FromForm] long[]? semanticTagIds = null,
        List<IFormFile>? files = null,
        CancellationToken ct = default)
    {
        var uploadedFiles = new List<IFormFile>();
        if (files is { Count: > 0 })
        {
            uploadedFiles.AddRange(files.Where(f => f is not null && f.Length > 0));
        }

        if (file is not null && file.Length > 0 && !uploadedFiles.Contains(file))
        {
            uploadedFiles.Insert(0, file);
        }

        if (uploadedFiles.Count == 0)
        {
            throw new StudyMaterialException("VALIDATION_ERROR", "A non-empty file must be uploaded.");
        }

        var request = new UploadMaterialFileRequest(courseId, title, description, semanticTagIds);

        // Preserve single-file command path when only legacy `file` parameter is used
        if ((files is null || files.Count == 0) && uploadedFiles.Count == 1)
        {
            var single = uploadedFiles[0];
            await using var stream = single.OpenReadStream();
            var command = new UploadStudyMaterialFileCommand(
                UserId,
                request,
                stream,
                single.FileName,
                single.ContentType,
                single.Length);

            var singleResult = await mediator.Send(command, ct);
            return CreatedAtAction(nameof(Get), new { id = singleResult.StudyMaterialId }, OkData(singleResult));
        }

        var streams = new List<Stream>(uploadedFiles.Count);
        try
        {
            var items = new List<UploadMaterialFileItem>(uploadedFiles.Count);
            foreach (var formFile in uploadedFiles)
            {
                var stream = formFile.OpenReadStream();
                streams.Add(stream);
                items.Add(new UploadMaterialFileItem(
                    stream,
                    formFile.FileName,
                    formFile.ContentType,
                    formFile.Length));
            }

            var multiCommand = new UploadStudyMaterialFilesCommand(UserId, request, items);
            var result = await mediator.Send(multiCommand, ct);
            return CreatedAtAction(nameof(Get), new { id = result.StudyMaterialId }, OkData(result));
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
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
    public async Task<IActionResult> Download(long id, CancellationToken ct = default, [FromQuery] long? fileId = null)
    {
        var download = await mediator.Send(new DownloadStudyMaterialQuery(UserId, id, fileId), ct);
        return File(download.FileStream, download.ContentType, download.FileName);
    }

    [HttpGet("{id:long}/files/{fileId:long}/download")]
    public async Task<IActionResult> DownloadFile(long id, long fileId, CancellationToken ct = default)
    {
        var download = await mediator.Send(new DownloadStudyMaterialQuery(UserId, id, fileId), ct);
        return File(download.FileStream, download.ContentType, download.FileName);
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
