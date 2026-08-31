using System.Collections.Generic;
using System.Threading.Tasks;
using Profile.Domain.Entities;

namespace Profile.Application.Interfaces;

public interface IUserProfileRepository
{
    Task<UserProfile?> GetByIdAsync(int id);
    Task<UserProfile?> GetByUserIdAsync(int userId);
    Task<IEnumerable<UserProfile>> GetAllAsync();
    Task AddAsync(UserProfile userProfile);
}
