using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho ISemanticTagRepository quản lý thẻ ngữ nghĩa, thống kê lượt dùng và gộp thẻ
public sealed class SemanticTagRepository : ISemanticTagRepository
{
    private readonly TaxonomyDbContext _context;
    private readonly ILogger<SemanticTagRepository> _logger;

    public SemanticTagRepository(TaxonomyDbContext context, ILogger<SemanticTagRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Tìm thẻ ngữ nghĩa theo Id
    public async Task<SemanticTag?> GetByIdAsync(long semanticTagId, CancellationToken cancellationToken = default)
    {
        return await _context.SemanticTags
            .FirstOrDefaultAsync(t => t.SemanticTagId == semanticTagId, cancellationToken);
    }

    // Tìm thẻ ngữ nghĩa theo tên đã chuẩn hóa (NormalizedName)
    public async Task<SemanticTag?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default)
    {
        return await _context.SemanticTags
            .FirstOrDefaultAsync(t => t.NormalizedName == normalizedName, cancellationToken);
    }

    // Kiểm tra tên thẻ đã chuẩn hóa có bị trùng không (có thể loại trừ một Id khi sửa)
    public async Task<bool> ExistsNormalizedNameAsync(string normalizedName, long? excludeTagId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.SemanticTags.AsQueryable();
        if (excludeTagId.HasValue)
            query = query.Where(t => t.SemanticTagId != excludeTagId.Value);

        return await query.AnyAsync(t => t.NormalizedName == normalizedName, cancellationToken);
    }

    // Lấy danh sách thẻ ngữ nghĩa có phân trang, bộ lọc, sắp xếp và đếm số lượt gắn vào môn học
    public async Task<(IReadOnlyList<SemanticTag> Items, int TotalCount, Dictionary<long, int> UsageCounts)> GetPagedAsync(
        string? searchTerm,
        string? status,
        bool? isAiGenerated,
        string? sortBy,
        string? sortDir,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SemanticTags.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(t => t.Status == normalizedStatus);
        }

        if (isAiGenerated.HasValue)
        {
            query = query.Where(t => t.IsAiGenerated == isAiGenerated.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.TagName, pattern) ||
                EF.Functions.ILike(t.NormalizedName, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Áp dụng sắp xếp động theo trường và chiều yêu cầu
        var isAsc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy?.ToLowerInvariant()) switch
        {
            "tagname" or "name" => isAsc ? query.OrderBy(t => t.TagName) : query.OrderByDescending(t => t.TagName),
            "status" => isAsc ? query.OrderBy(t => t.Status) : query.OrderByDescending(t => t.Status),
            _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var itemIds = items.Select(t => t.SemanticTagId).ToList();
        var usageCounts = new Dictionary<long, int>();

        if (itemIds.Count > 0)
        {
            // Đếm số môn học đang gắn từng thẻ ngữ nghĩa trong trang kết quả
            var courseNodeTagCounts = await _context.CourseTags
                .AsNoTracking()
                .Where(cnt => itemIds.Contains(cnt.SemanticTagId))
                .GroupBy(cnt => cnt.SemanticTagId)
                .Select(g => new { TagId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

            foreach (var id in itemIds)
            {
                var cnt = courseNodeTagCounts.TryGetValue(id, out var c) ? c : 0;
                usageCounts[id] = cnt;
            }
        }

        return (items.AsReadOnly(), totalCount, usageCounts);
    }

    // Đếm tổng lượt sử dụng của một thẻ trên cả môn học (CourseTags) và bài viết (bảng chiếu từ Content)
    public async Task<(int TotalUsage, int CourseNodeUsage, int ContentUsage)> GetUsageCountsAsync(long semanticTagId, CancellationToken cancellationToken = default)
    {
        var courseNodeCount = await _context.CourseTags
            .AsNoTracking()
            .CountAsync(cnt => cnt.SemanticTagId == semanticTagId, cancellationToken);

        // Truy vấn bảng chiếu Read_Content_ContentTags nếu đã đồng bộ, mặc định trả 0 nếu chưa có
        int contentCount = 0;
        try
        {
            var countObj = await _context.Database.SqlQueryRaw<int>(
                @"SELECT COUNT(*)::int AS ""Value"" FROM ""Taxonomy"".""Read_Content_ContentTags"" WHERE ""SemanticTagId"" = {0}",
                semanticTagId
            ).ToListAsync(cancellationToken);

            contentCount = countObj.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Content.ContentTags could not be queried directly or table does not exist yet.");
        }

        return (courseNodeCount + contentCount, courseNodeCount, contentCount);
    }

    // Thêm mới thẻ ngữ nghĩa vào DbContext
    public async Task<SemanticTag> AddAsync(SemanticTag tag, CancellationToken cancellationToken = default)
    {
        var entry = await _context.SemanticTags.AddAsync(tag, cancellationToken);
        return entry.Entity;
    }

    // Đánh dấu cập nhật thẻ ngữ nghĩa
    public Task UpdateAsync(SemanticTag tag, CancellationToken cancellationToken = default)
    {
        _context.SemanticTags.Update(tag);
        return Task.CompletedTask;
    }

    // Lưu mọi thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    // Gộp danh sách thẻ nguồn vào thẻ đích trong một giao dịch ACID, phát sự kiện đồng bộ và vô hiệu hóa thẻ nguồn
    public async Task<Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto> MergeTagsAsync(
        long destinationTagId,
        IReadOnlyList<long> sourceTagIds,
        long? performedByUserId,
        CancellationToken cancellationToken = default)
    {
        // 1. Kiểm tra sự tồn tại của thẻ đích
        var destTag = await _context.SemanticTags.FirstOrDefaultAsync(t => t.SemanticTagId == destinationTagId, cancellationToken);
        if (destTag == null)
            throw new Taxonomy.Domain.Exceptions.NotFoundException(nameof(SemanticTag), destinationTagId);

        // 2. Kiểm tra sự tồn tại của tất cả các thẻ nguồn
        var distinctSourceIds = sourceTagIds.Where(id => id != destinationTagId).Distinct().ToList();
        var sourceTags = await _context.SemanticTags
            .Where(t => distinctSourceIds.Contains(t.SemanticTagId))
            .ToListAsync(cancellationToken);

        if (sourceTags.Count != distinctSourceIds.Count)
        {
            var foundIds = sourceTags.Select(t => t.SemanticTagId).ToHashSet();
            var missing = distinctSourceIds.First(id => !foundIds.Contains(id));
            throw new Taxonomy.Domain.Exceptions.NotFoundException(nameof(SemanticTag), missing);
        }

        // 3. Mở giao dịch ACID để đảm bảo toàn vẹn dữ liệu khi chuyển ánh xạ và ghi hàng đợi Outbox
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        int affectedCourseNodeTags = 0;
        int affectedContentTags = 0;
        int affectedMutedTags = 0;

        try
        {
            // Chuyển các liên kết CourseTags từ thẻ nguồn sang thẻ đích, đồng thời loại bỏ bản ghi trùng lặp
            var sourceCourseNodeTags = await _context.CourseTags
                .Where(cnt => distinctSourceIds.Contains(cnt.SemanticTagId))
                .ToListAsync(cancellationToken);

            if (sourceCourseNodeTags.Count > 0)
            {
                var courseNodeIds = sourceCourseNodeTags.Select(cnt => cnt.CourseId).Distinct().ToList();
                var existingDestCourseNodes = await _context.CourseTags
                    .Where(cnt => cnt.SemanticTagId == destinationTagId && courseNodeIds.Contains(cnt.CourseId))
                    .Select(cnt => cnt.CourseId)
                    .ToHashSetAsync(cancellationToken);

                foreach (var sTag in sourceCourseNodeTags)
                {
                    if (existingDestCourseNodes.Contains(sTag.CourseId))
                    {
                        _context.CourseTags.Remove(sTag);
                    }
                    else
                    {
                        sTag.SemanticTagId = destinationTagId;
                        existingDestCourseNodes.Add(sTag.CourseId);
                        _context.CourseTags.Update(sTag);
                    }
                    affectedCourseNodeTags++;
                }
                await _context.SaveChangesAsync(cancellationToken);
            }

            // Đẩy lệnh tags.merged vào Outbox để các microservice sở hữu dữ liệu khác tự cập nhật liên kết thẻ
            await _context.EnqueueCommand("tags.merged", destinationTagId.ToString(),
                new { sourceIds = distinctSourceIds, destinationId = destinationTagId }, cancellationToken);

            // Vô hiệu hóa các thẻ nguồn và ghi chú lịch sử gộp vào mô tả
            var mergeNote = $"[Merged into #{destinationTagId}: {destTag.TagName}]";
            foreach (var sTag in sourceTags)
            {
                sTag.Status = "INACTIVE";
                sTag.Description = string.IsNullOrWhiteSpace(sTag.Description)
                    ? mergeNote
                    : $"{sTag.Description} {mergeNote}";
                sTag.UpdatedAt = DateTime.UtcNow;
                _context.SemanticTags.Update(sTag);
            }

            destTag.UpdatedAt = DateTime.UtcNow;
            _context.SemanticTags.Update(destTag);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto
            {
                DestinationTagId = destinationTagId,
                DestinationTagName = destTag.TagName,
                MergedSourceTagIds = distinctSourceIds.AsReadOnly(),
                AffectedCourseNodeTags = affectedCourseNodeTags,
                AffectedContentTags = affectedContentTags,
                AffectedMutedTags = affectedMutedTags,
                Message = $"Đã gộp {distinctSourceIds.Count} thẻ nguồn vào thẻ '{destTag.TagName}'. Dữ liệu liên quan đang được cập nhật."
            };
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
