using AutoMapper;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Mappings;

/// <summary>
/// AutoMapper profile for CourseNode entity ↔ DTO mappings.
/// </summary>
public sealed class CourseNodeMappingProfile : Profile
{
    public CourseNodeMappingProfile()
    {
        // Entity -> Summary DTO (list view)
        CreateMap<CourseNode, CourseNodeDto>();

        // Entity -> Detail DTO (single item view with computed counts)
        CreateMap<CourseNode, CourseNodeDetailDto>()
            .ForMember(dest => dest.TagCount,
                opt => opt.MapFrom(src => src.CourseNodeTags.Count))
            .ForMember(dest => dest.CurriculumCount,
                opt => opt.MapFrom(src => src.CurriculumCourses.Count))
            .ForMember(dest => dest.FollowerCount,
                opt => opt.MapFrom(src => src.CourseNodeFollowers.Count));
    }
}
