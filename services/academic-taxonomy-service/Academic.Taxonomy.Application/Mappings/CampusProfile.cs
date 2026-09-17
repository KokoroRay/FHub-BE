using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Mappings;

public class CampusProfile : Profile
{
    public CampusProfile()
    {
        // Ánh xạ từ Campus Entity → CampusDto (dùng cho API responses)
        // AutoMapper tự động map các property cùng tên
        CreateMap<Campus, CampusDto>();
    }
}
