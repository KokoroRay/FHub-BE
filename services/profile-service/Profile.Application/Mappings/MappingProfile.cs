using AutoMapper;
using Profile.Application.DTOs;
using Profile.Domain.Entities;

namespace Profile.Application.Mappings;

// Cấu hình ánh xạ AutoMapper giữa các Entity của Domain và các DTO trả về qua API
public sealed class MappingProfile : AutoMapper.Profile
{
    public MappingProfile()
    {
        // Ánh xạ UserProfile sang UserProfileDto (bao gồm danh sách Links và MutedTags)
        CreateMap<UserProfile, UserProfileDto>()
            .ForCtorParam(nameof(UserProfileDto.Links),
                opt => opt.MapFrom(src => src.ProfileLinks))
            .ForCtorParam(nameof(UserProfileDto.MutedTags),
                opt => opt.MapFrom(src => src.MutedTags));

        // Ánh xạ ProfileLink sang ProfileLinkDto
        CreateMap<ProfileLink, ProfileLinkDto>();

        // Ánh xạ MutedTag sang MutedTagDto
        CreateMap<MutedTag, MutedTagDto>();

        // Ánh xạ DataExportRequest sang DataExportRequestDto
        CreateMap<DataExportRequest, DataExportRequestDto>();
    }
}
