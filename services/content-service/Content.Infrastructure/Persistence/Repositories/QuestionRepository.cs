using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;

namespace Content.Infrastructure.Persistence.Repositories;

public class QuestionRepository : IQuestionRepository
{
    private readonly ContentDbContext _context;

    public QuestionRepository(ContentDbContext context)
    {
        _context = context;
    }

    public async Task<Question?> GetByIdAsync(int id)
    {
        return await _context.Questions.Include(q => q.CourseContent).FirstOrDefaultAsync(q => q.QuestionId == id);
    }

    public async Task<IEnumerable<Question>> GetAllAsync()
    {
        return await _context.Questions.Include(q => q.CourseContent).ToListAsync();
    }

    public async Task AddAsync(Question question)
    {
        await _context.Questions.AddAsync(question);
        await _context.SaveChangesAsync();
    }
}
