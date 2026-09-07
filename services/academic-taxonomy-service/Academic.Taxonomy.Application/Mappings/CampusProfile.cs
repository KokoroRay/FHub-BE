using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Mappings;

public class CampusProfile : Profile
{
    public CampusProfile()
    {
        CreateMap<Campus, CampusDto>();
        CreateMap<CreateCampusDto, Campus>();
        CreateMap<UpdateCampusDto, Campus>();
    }
}
