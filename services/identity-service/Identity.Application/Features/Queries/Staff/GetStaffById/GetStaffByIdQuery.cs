using MediatR;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Queries.Staff.GetStaffById;

// Truy vấn thông tin chi tiết của một nhân sự theo StaffId.
public record GetStaffByIdQuery(long StaffId) : IRequest<StaffDetailDto>;

// Handler lấy chi tiết tài khoản nhân sự cho màn hình quản trị.
public class GetStaffByIdQueryHandler : IRequestHandler<GetStaffByIdQuery, StaffDetailDto>
{
    private readonly IStaffRepository _staffRepository;

    public GetStaffByIdQueryHandler(IStaffRepository staffRepository)
    {
        _staffRepository = staffRepository;
    }

    public async Task<StaffDetailDto> Handle(GetStaffByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.StaffId <= 0)
            throw new IdentityValidationException(nameof(request.StaffId), "Staff ID must be greater than 0.");

        var detail = await _staffRepository.GetStaffDetailAsync(request.StaffId, cancellationToken);
        if (detail == null)
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.StaffId);

        return detail;
    }
}
