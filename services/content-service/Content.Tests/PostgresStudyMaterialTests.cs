using Content.Application.Features.Queries.StudyMaterials;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Repositories;

namespace Content.Tests;

public sealed class PostgresStudyMaterialTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task List_filters_by_mapped_course_id()
    {
        await using var db = fixture.Open();
        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        db.StudyMaterials.AddRange(new[] { 10L, 20L }.Select(courseId => new StudyMaterial
        {
            CourseId = courseId, UploaderUserId = 1, Title = $"Course {courseId}",
            MaterialType = "LINK", ExternalUrl = "https://example.com/material",
            CreatedAt = now, UpdatedAt = now
        }));
        await db.SaveChangesAsync();

        var result = await new StudyMaterialRepository(db).ListAsync(
            new GetStudyMaterialsListQuery(1, CourseId: 20), default);

        var item = Assert.Single(result.Items);
        Assert.Equal(20L, item.CourseId);
    }
}
