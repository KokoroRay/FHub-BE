using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

/// <summary>
/// Command tạo mới một Campus.
/// Được gửi từ CampusesController khi nhận HTTP POST /api/campuses.
/// </summary>
/// <param name="CampusCode">Mã Campus, tối đa 20 ký tự, phải duy nhất.</param>
/// <param name="CampusName">Tên Campus, tối đa 150 ký tự, phải duy nhất.</param>
/// <param name="Address">Địa chỉ Campus. Không bắt buộc.</param>
public record CreateCampusCommand(string CampusCode, string CampusName, string? Address) : IRequest<CampusDto>;
