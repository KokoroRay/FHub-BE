using System.Globalization;
using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/articles")]
[Authorize(Policy = "StudentOrRep")]
[RequestSizeLimit(1_048_576)]
public sealed class ArticlesController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid subject claim is required.");

    [HttpPost]
    public async Task<IActionResult> Create(ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new CreateArticleCommand(UserId, request), ct);
        SetEtag(article.Version);
        return CreatedAtAction(nameof(Get), new { id = article.ArticleId }, OkData(article));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new UpdateArticleCommand(UserId, id, RequiredVersion(), request), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteArticleCommand(UserId, id, RequiredVersion()), ct);
        return Ok(new ApiResponse<object>(true, "Article deleted.", null));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var article = await mediator.Send(new GetArticleQuery(UserId, id), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] long? authorUserId = null, [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false, [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        return Ok(OkData(await mediator.Send(new GetArticlesQuery(UserId, search, authorUserId,
            semanticTagId, mine, status, pageNumber, pageSize), ct)));
    }

    private void SetEtag(uint version) => Response.Headers.ETag = $"\"{version}\"";
    private uint RequiredVersion()
    {
        var value = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(value)) throw new ArticleException("PRECONDITION_REQUIRED", "Send the article ETag in If-Match.");
        if (value.Length < 3 || value[0] != '"' || value[^1] != '"'
            || !uint.TryParse(value[1..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version == 0)
            throw new ArticleException("INVALID_VERSION", "If-Match must contain one quoted numeric article version.");
        return version;
    }
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
