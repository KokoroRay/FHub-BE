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

