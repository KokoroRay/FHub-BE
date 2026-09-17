using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

public class CreateCampusCommandHandler : IRequestHandler<CreateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public CreateCampusCommandHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Xử lý logic tạo mới một Campus (Cơ sở).
    /// Kiểm tra trùng lặp CampusCode và CampusName trước khi lưu vào DB.
    /// </summary>
    public async Task<CampusDto> Handle(CreateCampusCommand request, CancellationToken cancellationToken)
    {
        var trimmedCode = request.CampusCode.Trim().ToUpper();
        var trimmedName = request.CampusName.Trim();

        // 1. Kiểm tra CampusCode đã tồn tại chưa (unique constraint)
        var existingByCode = await _campusRepository.GetByCodeAsync(trimmedCode, cancellationToken);
        if (existingByCode != null)
        {
            // CampusCode trùng → ném lỗi 409 Conflict
            throw new CampusAlreadyExistsException(trimmedCode);
        }

        // 2. Kiểm tra CampusName đã tồn tại chưa (unique constraint)
        var existingByName = await _campusRepository.GetByNameAsync(trimmedName, cancellationToken);
        if (existingByName != null)
        {
            // CampusName trùng → ném lỗi 409 Conflict
            throw new CampusAlreadyExistsException(trimmedName);
        }

        // 3. Tạo entity mới, CreatedAt được đặt bằng DateTime.UtcNow
        var campus = new Campus
        {
            CampusCode = trimmedCode,
            CampusName = trimmedName,
            Address = request.Address?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        // 4. Lưu vào Database
        await _campusRepository.AddAsync(campus, cancellationToken);

        // 5. Chuyển đổi Entity → DTO để trả về cho client
        return _mapper.Map<CampusDto>(campus);
    }
}
