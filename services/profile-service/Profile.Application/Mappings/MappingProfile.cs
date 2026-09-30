using AutoMapper;
using Profile.Application.DTOs;
using Profile.Domain.Entities;

namespace Profile.Application.Mappings;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — AUTOMAPPER PROFILES                                      ║
// ║  Tầng: Application Layer                                                    ║
// ║  Mục đích: Cấu hình quy tắc chuyển đổi (map) tự động giữa các Entity        ║
// ║            Database (chứa logic, config của EF Core) sang các DTOs          ║
// ║            nhẹ nhàng, an toàn để trả về qua API.                            ║
// ╚══════════════════════════════════════════════════════════════════════════════╝

// Using AutoMapper Profile (not to be confused with the UserProfile entity)
public sealed class MappingProfile : AutoMapper.Profile
{
    public MappingProfile()
    {
        // UserProfile -> UserProfileDto (including nested collections)
        CreateMap<UserProfile, UserProfileDto>()
            .ForCtorParam(nameof(UserProfileDto.Links),
                opt => opt.MapFrom(src => src.ProfileLinks))
            .ForCtorParam(nameof(UserProfileDto.MutedTags),
                opt => opt.MapFrom(src => src.MutedTags));

        // ProfileLink -> ProfileLinkDto
        CreateMap<ProfileLink, ProfileLinkDto>();

        // MutedTag -> MutedTagDto
        CreateMap<MutedTag, MutedTagDto>();

        // DataExportRequest -> DataExportRequestDto
        CreateMap<DataExportRequest, DataExportRequestDto>();
    }
}
