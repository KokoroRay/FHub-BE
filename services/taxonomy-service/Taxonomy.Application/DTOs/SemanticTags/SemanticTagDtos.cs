namespace Taxonomy.Application.DTOs.SemanticTags;

public sealed class SemanticTagDto
{
    public long SemanticTagId { get; init; }
    public string TagName { get; init; } = string.Empty;
    public string NormalizedName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public long? CreatedByUserId { get; init; }
    public bool IsAiGenerated { get; init; }
    public string Status { get; init; } = "ACTIVE";
    public int UsageCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public sealed class SemanticTagDetailDto
{
    public long SemanticTagId { get; init; }
    public string TagName { get; init; } = string.Empty;
    public string NormalizedName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public long? CreatedByUserId { get; init; }
    public bool IsAiGenerated { get; init; }
    public string Status { get; init; } = "ACTIVE";
    public int UsageCount { get; init; }
    public int CourseNodeUsageCount { get; init; }
    public int ContentUsageCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public sealed class CreateSemanticTagRequest
{
    public string TagName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool? IsAiGenerated { get; init; }
    public string? Status { get; init; }
}

public sealed class UpdateSemanticTagRequest
{
    public string TagName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Status { get; init; }
}

public sealed class MergeSemanticTagsRequest
{
    public long DestinationTagId { get; init; }
    public List<long> SourceTagIds { get; init; } = new();
}

public sealed class MergeSemanticTagsResultDto
{
    public bool CrossServiceSyncPending { get; init; } = true;
    public long DestinationTagId { get; init; }
    public string DestinationTagName { get; init; } = string.Empty;
    public IReadOnlyList<long> MergedSourceTagIds { get; init; } = Array.Empty<long>();
    public int AffectedCourseNodeTags { get; init; }
    public int AffectedContentTags { get; init; }
    public int AffectedMutedTags { get; init; }
    public string Message { get; init; } = string.Empty;
}


