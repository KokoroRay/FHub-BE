using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

/// <summary>
/// Handler xử lý logic nghiệp vụ cập nhật Campus.
/// Thực thi theo thứ tự: Validate format → Tìm Campus → Check trùng Code (với campus khác) → Check trùng Name → Update → Return DTO.
/// </summary>
public class UpdateCampusCommandHandler : IRequestHandler<UpdateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public UpdateCampusCommandHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Xử lý logic cập nhật thông tin Campus đã có.
    /// Thực hiện:
    ///   1. Kiểm tra Campus ID tồn tại
    ///   2. Normalize dữ liệu đầu vào
    ///   3. Kiểm tra CampusCode mới không trùng với Campus KHÁC
    ///   4. Kiểm tra CampusName mới không trùng với Campus KHÁC
    ///   5. Apply thay đổi và UpdatedAt = UTC now
    ///   6. Persist + Return DTO
    /// </summary>
    public async Task<CampusDto> Handle(UpdateCampusCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra Campus tồn tại trong DB
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new CampusNotFoundException(request.CampusId);
        }

        // Normalize: trim whitespace, CampusCode uppercase để nhất quán
        var normalizedCode = request.CampusCode.Trim().ToUpperInvariant();
        var normalizedName = request.CampusName.Trim();

        // 2. Kiểm tra CampusCode mới có trùng với một Campus KHÁC không
        //    (cho phép giữ nguyên code của chính nó)
        var duplicateByCode = await _campusRepository.GetByCodeAsync(normalizedCode, cancellationToken);
        if (duplicateByCode != null && duplicateByCode.CampusId != request.CampusId)
        {
            throw new CampusAlreadyExistsException("code", normalizedCode);
        }

        // 3. Kiểm tra CampusName mới có trùng với một Campus KHÁC không
        //    (cho phép giữ nguyên name của chính nó)
        var duplicateByName = await _campusRepository.GetByNameAsync(normalizedName, cancellationToken);
        if (duplicateByName != null && duplicateByName.CampusId != request.CampusId)
        {
            throw new CampusAlreadyExistsException("name", normalizedName);
        }

        // 4. Apply các thay đổi vào entity đang được theo dõi bởi EF Core Change Tracker
        campus.CampusCode = normalizedCode;
        campus.CampusName = normalizedName;
        campus.Address    = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        campus.IsActive   = request.IsActive;
        campus.UpdatedAt  = DateTime.UtcNow;

        // 5. Persist thay đổi xuống Database
        await _campusRepository.UpdateAsync(campus, cancellationToken);

        // 6. Map Entity → DTO và trả về
        return _mapper.Map<CampusDto>(campus);
    }
}
