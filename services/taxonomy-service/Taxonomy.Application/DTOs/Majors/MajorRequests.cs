namespace Taxonomy.Application.DTOs.Majors;

/// <summary>
/// Request payload for creating a new Major.
/// </summary>
public record CreateMajorRequest(
    string MajorCode,
    string MajorName,
    string? Description = null,
    bool IsActive = true
);

/// <summary>
/// Request payload for updating an existing Major.
/// </summary>
public record UpdateMajorRequest(
    string MajorName,
    string? Description = null,
    bool IsActive = true
);
