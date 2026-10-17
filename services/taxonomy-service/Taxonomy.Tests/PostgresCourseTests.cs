using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;

namespace Taxonomy.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN")))
            Skip = "Set TEST_POSTGRES_ADMIN; this test creates and removes an isolated database.";
    }
}

public sealed class PostgresCourseTests
{
    [PostgresFact]
    public async Task Course_details_curriculum_removal_and_tag_merge_use_v5_columns()
    {
        // Match Taxonomy.API's timestamp handling for the V5 TIMESTAMP columns.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        var admin = Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN")!;
        var name = "fhub_taxonomy_test_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection).ExecuteNonQueryAsync();
        try
        {
            var cs = new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString;
            await using var db = new TaxonomyDbContext(new DbContextOptionsBuilder<TaxonomyDbContext>().UseNpgsql(cs).Options);
            await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "db.sql")));
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO "Taxonomy"."Majors" ("MajorCode", "MajorName") VALUES ('TEST', 'Test');
                INSERT INTO "Taxonomy"."Specializations" ("MajorId", "SpecializationCode", "SpecializationName") VALUES (1, 'TEST', 'Test');
                INSERT INTO "Taxonomy"."Curricula" ("SpecializationId", "CurriculumCode", "CurriculumName", "EffectiveFromYear") VALUES (1, 'TEST', 'Test', 2026);
                INSERT INTO "Taxonomy"."Course" ("CourseCode", "CourseName") VALUES ('TEST101', 'Test');
                INSERT INTO "Taxonomy"."CurriculumCourses" ("CourseId", "CurriculumId", "SemesterNumber") VALUES (1, 1, 1);
                INSERT INTO "Taxonomy"."SemanticTags" ("TagName", "NormalizedName") VALUES ('Source', 'source'), ('Destination', 'destination');
                INSERT INTO "Taxonomy"."CourseTags" ("CourseId", "SemanticTagId") VALUES (1, 1), (1, 2);
                INSERT INTO "Taxonomy"."CourseFollowers" ("CourseId", "UserId") VALUES (1, 123);
                """);

            var courses = new CourseNodeRepository(db, NullLogger<CourseNodeRepository>.Instance);
            Assert.NotNull(await courses.GetByIdAsync(1));
            var detail = await courses.GetByIdWithDetailsAsync(1);
            Assert.Equal(2, detail!.CourseTags.Count);
            Assert.Single(detail.CourseFollowers);
            Assert.Single(detail.CurriculumCourses);

            var tags = new SemanticTagRepository(db, NullLogger<SemanticTagRepository>.Instance);
            await tags.MergeTagsAsync(2, new[] { 1L }, null);
            Assert.Equal(1, await db.CourseTags.CountAsync());
            Assert.Equal(2L, (await db.CourseTags.SingleAsync()).SemanticTagId);

            var majors = new MajorRepository(db);
            Assert.True(await majors.RemoveCourseFromCurriculumAsync(1, 1, "TEST101"));
            Assert.Empty(await db.CurriculumCourses.ToListAsync());
        }
        finally
        {
            await new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection).ExecuteNonQueryAsync();
        }
    }
}
