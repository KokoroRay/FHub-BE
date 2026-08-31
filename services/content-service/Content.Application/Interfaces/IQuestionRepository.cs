using System.Collections.Generic;
using System.Threading.Tasks;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

public interface IQuestionRepository
{
    Task<Question?> GetByIdAsync(int id);
    Task<IEnumerable<Question>> GetAllAsync();
    Task AddAsync(Question question);
}
