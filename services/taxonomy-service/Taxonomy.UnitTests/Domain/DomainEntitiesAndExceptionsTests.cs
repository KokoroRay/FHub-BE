using FluentAssertions;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Events;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.ValueObjects;
using Xunit;

namespace Taxonomy.UnitTests.Domain;

public class DomainEntitiesAndExceptionsTests
{
    [Fact]
    public void Specialization_PropertiesAndNavigation_ShouldInitializeCorrectly()
    {
        var spec = new Specialization
        {
            SpecializationId = 1,
            MajorId = 10,
            SpecializationCode = "SE_IS",
            SpecializationName = "Information Systems",
            Description = "Information Systems track",
            IsActive = true,
            CreatedByStaffId = 5,
            UpdatedByStaffId = 6,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Major = new Major { MajorId = 10, MajorCode = "SE", MajorName = "Software Engineering" },
            Curricula = new List<Curriculum>()
        };

        spec.SpecializationId.Should().Be(1);
        spec.MajorId.Should().Be(10);
        spec.SpecializationCode.Should().Be("SE_IS");
        spec.SpecializationName.Should().Be("Information Systems");
        spec.Description.Should().Be("Information Systems track");
        spec.IsActive.Should().BeTrue();
        spec.CreatedByStaffId.Should().Be(5);
        spec.UpdatedByStaffId.Should().Be(6);
        spec.Major.Should().NotBeNull();
        spec.Curricula.Should().BeEmpty();
    }

    [Fact]
    public void Course_And_CourseFollower_And_CourseTag_ShouldInstantiate()
    {
        var course = new Course
        {
            CourseId = 5,
            CourseCode = "PRN211",
            CourseName = "Basic .NET",
            CreditCount = 3,
            IsActive = true,
            Description = "Course Description",
            CreatedByStaffId = 1,
            UpdatedByStaffId = 2,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CourseFollowers = new List<CourseFollower>()
        };

        course.CourseCode.Should().Be("PRN211");
        course.Description.Should().Be("Course Description");
        course.CreatedByStaffId.Should().Be(1);

        var follower = new CourseFollower
        {
            CourseFollowerId = 1,
            CourseId = 5,
            UserId = 42,
            FollowedAt = DateTime.UtcNow,
            UnfollowedAt = null,
            Course = course
        };

        follower.UserId.Should().Be(42);
        follower.Course.Should().Be(course);

        var courseTag = new CourseTag
        {
            CourseNodeId = 5,
            SemanticTagId = 8,
            CourseNode = course,
            SemanticTag = new SemanticTag
            {
                SemanticTagId = 8,
                TagName = "CSharp",
                NormalizedName = "csharp",
                Description = "C# programming",
                CreatedByUserId = 100,
                IsAiGenerated = false,
                Status = "ACTIVE",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        courseTag.SemanticTagId.Should().Be(8);
        courseTag.CourseNode.Should().Be(course);
        courseTag.SemanticTag.TagName.Should().Be("CSharp");
        courseTag.SemanticTag.NormalizedName.Should().Be("csharp");
        courseTag.SemanticTag.Status.Should().Be("ACTIVE");
        courseTag.SemanticTag.CourseNodeTags.Should().NotBeNull();
    }

    [Fact]
    public void Curriculum_And_CurriculumCourse_ShouldInitialize()
    {
        var curriculum = new Curriculum
        {
            CurriculumId = 1,
            CurriculumCode = "SE_2024",
            CurriculumName = "Curriculum 2024",
            SpecializationId = 2,
            Description = "SE 2024 Curriculum",
            EffectiveFromYear = 2024,
            EffectiveToYear = 2028,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CurriculumCourses = new List<CurriculumCourse>()
        };

        curriculum.CurriculumCode.Should().Be("SE_2024");
        curriculum.Description.Should().Be("SE 2024 Curriculum");
        curriculum.EffectiveFromYear.Should().Be(2024);
        curriculum.EffectiveToYear.Should().Be(2028);

        // Test MajorId getter when Specialization is null
        curriculum.MajorId = 15;
        curriculum.MajorId.Should().Be(15);

        // Test MajorId getter when Specialization is present
        curriculum.Specialization = new Specialization { SpecializationId = 2, MajorId = 99 };
        curriculum.MajorId.Should().Be(99);

        var cc = new CurriculumCourse
        {
            CurriculumCourseId = 100,
            CurriculumId = 1,
            CourseNodeId = 50,
            CourseId = 50,
            SemesterNumber = 3,
            DisplayOrder = 1,
            IsRequired = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Curriculum = curriculum,
            Course = new Course { CourseId = 50, CourseCode = "PRN211", CourseName = ".NET" },
            CourseNode = new CourseNode { CourseNodeId = 50, CourseCode = "PRN211", CourseName = ".NET" }
        };

        cc.SemesterNumber.Should().Be(3);
        cc.DisplayOrder.Should().Be(1);
        cc.IsRequired.Should().BeTrue();
        cc.Curriculum.Should().Be(curriculum);
        cc.Course.Should().NotBeNull();
        cc.CourseNode.Should().NotBeNull();
    }

    [Fact]
    public void Campus_And_Major_ShouldInitialize()
    {
        var campus = new Campus
        {
            CampusId = 1,
            CampusCode = "HL",
            CampusName = "Hoa Lac",
            City = "Ha Noi",
            Address = "KM 29 Thang Long",
            Description = "Hoa Lac High Tech Park",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CampusMajors = new List<CampusMajor>()
        };

        campus.CampusCode.Should().Be("HL");
        campus.CampusName.Should().Be("Hoa Lac");
        campus.Address.Should().Be("KM 29 Thang Long");
        campus.Description.Should().Be("Hoa Lac High Tech Park");

        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "Software",
            IsActive = true,
            CreatedByStaffId = 10,
            UpdatedByStaffId = 11,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CampusMajors = new List<CampusMajor>(),
            Specializations = new List<Specialization>()
        };

        major.MajorCode.Should().Be("SE");
        major.CreatedByStaffId.Should().Be(10);
        major.UpdatedByStaffId.Should().Be(11);

        // Test Curricula fallback when Specializations has no curricula
        var fallbackCurricula = new List<Curriculum> { new() { CurriculumId = 10, CurriculumCode = "C10" } };
        major.Curricula = fallbackCurricula;
        major.Curricula.Should().HaveCount(1);

        // Test Curricula when Specializations has curricula
        var specWithCurr = new Specialization
        {
            SpecializationId = 20,
            Curricula = new List<Curriculum> { new() { CurriculumId = 30, CurriculumCode = "C30" } }
        };
        major.Specializations.Add(specWithCurr);
        major.Curricula.Should().HaveCount(1);
        major.Curricula.First().CurriculumCode.Should().Be("C30");
    }

    [Fact]
    public void DomainExceptions_ShouldSetMessagesAndPropertiesProperly()
    {
        var notFound = new NotFoundException("CourseNode", 100);
        notFound.Message.Should().Contain("CourseNode");
        notFound.Message.Should().Contain("100");

        var notFoundDirect = new NotFoundException("Custom resource missing");
        notFoundDirect.Message.Should().Be("Custom resource missing");

        var conflict = new ConflictException("Resource conflict occurred");
        conflict.Message.Should().Be("Resource conflict occurred");

        var validationDefault = new ValidationException();
        validationDefault.Errors.Should().BeEmpty();

        var validationGeneral = new ValidationException("Single general error message");
        validationGeneral.Errors["General"].Should().Contain("Single general error message");

        var validationProperty = new ValidationException("Code", "Code is required");
        validationProperty.Errors.Should().ContainKey("Code");

        var validationDict = new ValidationException(new Dictionary<string, string[]>
        {
            { "Name", new[] { "Required" } }
        });
        validationDict.Errors["Name"].Should().Contain("Required");

        var taxonomyEx = new TaxonomyException("General taxonomy failure");
        taxonomyEx.Message.Should().Be("General taxonomy failure");

        var courseCodeEx = new CourseCodeAlreadyExistsException("PRN231");
        courseCodeEx.Message.Should().Contain("PRN231");

        var courseInactiveEx = new CourseNodeAlreadyInactiveException(50);
        courseInactiveEx.Message.Should().Contain("50");

        var courseNotFoundEx = new CourseNodeNotFoundException(99);
        courseNotFoundEx.CourseNodeId.Should().Be(99);
        courseNotFoundEx.Message.Should().Contain("99");

        var courseNotFoundCustom = new CourseNodeNotFoundException("Custom course not found");
        courseNotFoundCustom.Message.Should().Be("Custom course not found");
    }

    [Fact]
    public void TaxonomyValueObject_And_TaxonomyCreatedEvent_ShouldFunction()
    {
        var vo = new TaxonomyValueObject("TestVal");
        vo.Value.Should().Be("TestVal");

        var guid = Guid.NewGuid();
        var evt = new TaxonomyCreatedEvent(guid);
        evt.Id.Should().Be(guid);
    }
}
