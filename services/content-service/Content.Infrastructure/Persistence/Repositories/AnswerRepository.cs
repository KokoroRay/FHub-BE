using Content.Application.DTOs.Answers;
using Content.Application.Features.Queries.Answers;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho IAnswerRepository phục vụ các thao tác Hỏi & Đáp (Q&A).
public sealed class AnswerRepository(ContentDbContext db) : IAnswerRepository
{
    // Tìm câu hỏi chưa bị xóa mềm kèm danh sách thẻ ngữ nghĩa
    public Task<Question?> FindQuestionAsync(long questionId, CancellationToken ct) =>
        db.Questions
            .Include(q => q.ContentTags)
            .SingleOrDefaultAsync(q => q.QuestionId == questionId && q.DeletedAt == null, ct);

    // Thêm câu hỏi mới vào DbContext
    public void AddQuestion(Question question) => db.Questions.Add(question);

    // Lưu thay đổi câu hỏi trong transaction và nạp lại dữ liệu liên quan
    public async Task SaveQuestionAsync(Question question, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await db.Entry(question).ReloadAsync(ct);
        await db.Entry(question).Collection(q => q.ContentTags).LoadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    // Tìm câu trả lời chưa bị xóa mềm theo mã định danh
    public Task<Answer?> FindAnswerAsync(long answerId, CancellationToken ct) =>
        db.Answers
            .SingleOrDefaultAsync(a => a.AnswerId == answerId && a.DeletedAt == null, ct);

    // Thêm câu trả lời mới vào DbContext
    public void AddAnswer(Answer answer) => db.Answers.Add(answer);

    // Lưu câu trả lời trong transaction (đánh dấu các cột cập nhật tường minh khi sửa)
    public async Task SaveAnswerAsync(Answer answer, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        if (db.Entry(answer).State != EntityState.Added)
        {
            db.Entry(answer).Property(a => a.Body).IsModified = true;
            db.Entry(answer).Property(a => a.IsAnonymous).IsModified = true;
            db.Entry(answer).Property(a => a.IsModeratorVerified).IsModified = true;
            db.Entry(answer).Property(a => a.VerifiedByStaffId).IsModified = true;
            db.Entry(answer).Property(a => a.VerifiedAt).IsModified = true;
            db.Entry(answer).Property(a => a.Status).IsModified = true;
            db.Entry(answer).Property(a => a.UpdatedAt).IsModified = true;
            db.Entry(answer).Property(a => a.DeletedAt).IsModified = true;
        }

        await db.SaveChangesAsync(ct);
        await db.Entry(answer).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    // Lấy danh sách câu trả lời đã xuất bản của một câu hỏi có phân trang, ưu tiên câu được kiểm duyệt
    public async Task<AnswerPage> ListAnswersAsync(GetQuestionAnswersQuery request, CancellationToken ct)
    {
        var query = db.Answers
            .AsNoTracking()
            .Where(a => a.QuestionId == request.QuestionId && a.DeletedAt == null && a.Status == "PUBLISHED");

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.IsModeratorVerified)
            .ThenByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.AnswerId)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new AnswerDetailDto(
                a.AnswerId,
                a.QuestionId,
                (!a.IsAnonymous || request.IsPrivileged || a.AuthorUserId == request.UserId) ? a.AuthorUserId : null,
                a.Body,
                a.IsAnonymous,
                a.IsModeratorVerified,
                a.VerifiedByStaffId,
                a.VerifiedAt,
                a.Status,
                a.CreatedAt,
                a.UpdatedAt))
            .ToListAsync(ct);

        return new AnswerPage(items, total, request.PageNumber, request.PageSize);
    }
}

