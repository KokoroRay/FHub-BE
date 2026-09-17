using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

/// <summary>
/// Command cập nhật thông tin một Campus đã có.
/// Được gửi từ CampusesController khi nhận HTTP PUT /api/campuses/{id}.
/// </summary>
/// <param name="CampusId">ID của Campus cần cập nhật.</param>
/// <param name="CampusCode">Mã Campus mới, tối đa 20 ký tự, phải duy nhất.</param>
/// <param name="CampusName">Tên Campus mới, tối đa 150 ký tự, phải duy nhất.</param>
/// <param name="Address">Địa chỉ mới. Không bắt buộc.</param>
/// <param name="IsActive">Trạng thái hoạt động mới.</param>
public record UpdateCampusCommand(int CampusId, string CampusCode, string CampusName, string? Address, bool IsActive) : IRequest<CampusDto>;
