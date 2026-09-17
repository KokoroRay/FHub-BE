using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

/// <summary>
/// Handler xử lý logic nghiệp vụ tạo mới Campus.
/// Thực thi theo thứ tự: Validate format (FluentValidation) → Check trùng Code → Check trùng Name → Persist → Return DTO.
/// </summary>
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
    /// Xử lý logic tạo mới Campus.
    /// Thực hiện:
    ///   1. Normalize dữ liệu đầu vào (Trim + ToUpper cho code)
    ///   2. Kiểm tra trùng CampusCode (unique constraint DB)
    ///   3. Kiểm tra trùng CampusName (unique constraint logic)
    ///   4. Tạo Entity và persist xuống DB
    ///   5. Map Entity → DTO và trả về
    /// </summary>
    public async Task<CampusDto> Handle(CreateCampusCommand request, CancellationToken cancellationToken)
    {
        // Normalize: trim whitespace, CampusCode luôn uppercase để nhất quán
        var normalizedCode = request.CampusCode.Trim().ToUpperInvariant();
        var normalizedName = request.CampusName.Trim();

        // 1. Kiểm tra CampusCode đã tồn tại chưa
        //    → Lỗi 409 Conflict với message phân biệt rõ "code" bị trùng
        var existingByCode = await _campusRepository.GetByCodeAsync(normalizedCode, cancellationToken);
        if (existingByCode != null)
        {
            throw new CampusAlreadyExistsException("code", normalizedCode);
        }

        // 2. Kiểm tra CampusName đã tồn tại chưa
        //    → Lỗi 409 Conflict với message phân biệt rõ "name" bị trùng
        var existingByName = await _campusRepository.GetByNameAsync(normalizedName, cancellationToken);
        if (existingByName != null)
        {
            throw new CampusAlreadyExistsException("name", normalizedName);
        }

        // 3. Tạo entity mới với các giá trị hợp lệ đã được normalize
        //    - IsActive = true: campus mới luôn ở trạng thái hoạt động
        //    - CreatedAt: lấy UTC time tại thời điểm tạo (không phụ thuộc vào DB default)
        var campus = new Campus
        {
            CampusCode = normalizedCode,
            CampusName = normalizedName,
            Address    = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            IsActive   = true,
            CreatedAt  = DateTime.UtcNow
        };

        // 4. Persist vào Database
        await _campusRepository.AddAsync(campus, cancellationToken);

        // 5. Map Entity → DTO trả về cho client (không expose internal entity)
        return _mapper.Map<CampusDto>(campus);
    }
}
