using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.Infrastructure.Persistence.Repositories;

public sealed class CommunityModerationRepository : ICommunityModerationRepository
{
    private readonly GovernanceDbContext _db;

    public CommunityModerationRepository(GovernanceDbContext db)
    {
        _db = db;
    }

    public async Task<bool> LockUnlockDiscussionAsync(
        long discussionId,
        bool isLocked,
        long reviewerAccountId,
        string? reason,
        CancellationToken ct = default)
    {
        var rows = await _db.Database.ExecuteSqlRawAsync(
            @"UPDATE ""Content"".""Questions"" 
              SET ""AreCommentsLocked"" = {0}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
              WHERE ""QuestionId"" = {1};",
            new object[] { isLocked, discussionId }, ct);

        if (rows > 0)
        {
            var actionType = isLocked ? "LOCK_DISCUSSION" : "UNLOCK_DISCUSSION";
            var actionReason = reason ?? (isLocked ? "Discussion locked by moderator" : "Discussion unlocked by moderator");

            await _db.GovernanceActions.AddAsync(new GovernanceAction
            {
                PerformedByGovernanceAccountId = reviewerAccountId,
                TargetType = "DISCUSSION",
                TargetId = discussionId,
                ActionType = actionType,
                Reason = actionReason,
                StartsAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.AuditLogs.AddAsync(new AuditLog
            {
                GovernanceAccountId = reviewerAccountId,
                ActionType = actionType,
                EntityType = "Question",
                EntityId = discussionId,
                NewValues = JsonSerializer.Serialize(new { areCommentsLocked = isLocked, reason }),
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.SaveChangesAsync(ct);
            return true;
        }

        return false;
    }

    public async Task<bool> HideUnhideContentAsync(
        string targetType,
        long targetId,
        bool isHidden,
        long reviewerAccountId,
        string? reason,
        CancellationToken ct = default)
    {
        var normalizedType = targetType.Trim().ToUpperInvariant();
        int rows = 0;

        DateTime? deletedAt = isHidden ? DateTime.UtcNow : null;
        string questionStatus = isHidden ? "HIDDEN" : "OPEN";
        string articleStatus = isHidden ? "HIDDEN" : "PUBLISHED";

        if (normalizedType is "QUESTION" or "DISCUSSION")
        {
            rows = await _db.Database.ExecuteSqlRawAsync(
                @"UPDATE ""Content"".""Questions"" 
                  SET ""Status"" = {0}, ""DeletedAt"" = {1}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                  WHERE ""QuestionId"" = {2};",
                new object?[] { questionStatus, deletedAt, targetId }, ct);
        }
        else if (normalizedType is "ARTICLE")
        {
            rows = await _db.Database.ExecuteSqlRawAsync(
                @"UPDATE ""Content"".""Articles"" 
                  SET ""Status"" = {0}, ""DeletedAt"" = {1}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                  WHERE ""ArticleId"" = {2};",
                new object?[] { articleStatus, deletedAt, targetId }, ct);
        }
        else if (normalizedType is "ANSWER")
        {
            rows = await _db.Database.ExecuteSqlRawAsync(
                @"UPDATE ""Content"".""Answers"" 
                  SET ""DeletedAt"" = {0}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                  WHERE ""AnswerId"" = {1};",
                new object?[] { deletedAt, targetId }, ct);
        }
        else if (normalizedType is "COMMENT")
        {
            rows = await _db.Database.ExecuteSqlRawAsync(
                @"UPDATE ""Content"".""Comments"" 
                  SET ""DeletedAt"" = {0}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                  WHERE ""CommentId"" = {1};",
                new object?[] { deletedAt, targetId }, ct);
        }

        if (rows > 0)
        {
            var actionType = isHidden ? "HIDE_CONTENT" : "UNHIDE_CONTENT";
            var actionReason = reason ?? (isHidden ? "Content hidden by moderator" : "Content unhidden by moderator");

            await _db.GovernanceActions.AddAsync(new GovernanceAction
            {
                PerformedByGovernanceAccountId = reviewerAccountId,
                TargetType = normalizedType,
                TargetId = targetId,
                ActionType = actionType,
                Reason = actionReason,
                StartsAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.AuditLogs.AddAsync(new AuditLog
            {
                GovernanceAccountId = reviewerAccountId,
                ActionType = actionType,
                EntityType = normalizedType,
                EntityId = targetId,
                NewValues = JsonSerializer.Serialize(new { isHidden, reason }),
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.SaveChangesAsync(ct);
            return true;
        }

        return false;
    }

    public async Task<bool> PinUnpinDiscussionAsync(
        long discussionId,
        bool isPinned,
        long reviewerAccountId,
        string? reason,
        long? courseNodeId = null,
        CancellationToken ct = default)
    {
        string updateSql;
        object[] sqlParams;
        if (isPinned && courseNodeId.HasValue && courseNodeId.Value > 0)
        {
            updateSql = @"UPDATE ""Content"".""Questions"" 
                          SET ""IsPinned"" = {0}, ""CourseId"" = {1}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                          WHERE ""QuestionId"" = {2};";
            sqlParams = new object[] { isPinned, courseNodeId.Value, discussionId };
        }
        else
        {
            updateSql = @"UPDATE ""Content"".""Questions"" 
                          SET ""IsPinned"" = {0}, ""UpdatedAt"" = CURRENT_TIMESTAMP 
                          WHERE ""QuestionId"" = {1};";
            sqlParams = new object[] { isPinned, discussionId };
        }

        var rows = await _db.Database.ExecuteSqlRawAsync(updateSql, sqlParams, ct);

        if (rows > 0)
        {
            var actionType = isPinned ? "PIN_CONTENT" : "UNPIN_CONTENT";
            var nodeDetail = courseNodeId.HasValue ? $" to course node {courseNodeId.Value}" : string.Empty;
            var actionReason = reason ?? (isPinned ? $"Pinned{nodeDetail}" : "Unpinned from course node");

            await _db.GovernanceActions.AddAsync(new GovernanceAction
            {
                PerformedByGovernanceAccountId = reviewerAccountId,
                TargetType = "DISCUSSION",
                TargetId = discussionId,
                ActionType = actionType,
                Reason = actionReason,
                StartsAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.AuditLogs.AddAsync(new AuditLog
            {
                GovernanceAccountId = reviewerAccountId,
                ActionType = actionType,
                EntityType = "Question",
                EntityId = discussionId,
                NewValues = JsonSerializer.Serialize(new { isPinned, courseNodeId, reason }),
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _db.SaveChangesAsync(ct);
            return true;
        }

        return false;
    }

    public async Task<ModerationActionResponseDto> IssueWarningAsync(
        long targetUserId,
        string reason,
        DateTime? expiresAt,
        long reviewerAccountId,
        CancellationToken ct = default)
    {
        var action = new GovernanceAction
        {
            PerformedByGovernanceAccountId = reviewerAccountId,
            TargetType = "USER",
            TargetId = targetUserId,
            ActionType = "WARN",
            Reason = reason,
            StartsAt = DateTime.UtcNow,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow
        };

        await _db.GovernanceActions.AddAsync(action, ct);

        await _db.AuditLogs.AddAsync(new AuditLog
        {
            GovernanceAccountId = reviewerAccountId,
            ActionType = "ISSUE_WARNING",
            EntityType = "User",
            EntityId = targetUserId,
            NewValues = JsonSerializer.Serialize(new { reason, expiresAt }),
            CreatedAt = DateTime.UtcNow
        }, ct);

        await _db.SaveChangesAsync(ct);

        return new ModerationActionResponseDto(
            Success: true,
            Message: $"Warning successfully issued to user ID {targetUserId}.",
            TargetId: targetUserId,
            TargetType: "USER",
            ActionType: "WARN",
            Timestamp: action.CreatedAt
        );
    }

    public async Task<PagedResult<CommunityContentItemDto>> GetContentListAsync(
        string? contentType,
        string? status,
        long? courseNodeId,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var items = new List<CommunityContentItemDto>();
        var totalCount = 0;

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        var isArticle = string.Equals(contentType?.Trim(), "ARTICLE", StringComparison.OrdinalIgnoreCase);

        if (isArticle)
        {
            var artWhereClauses = new List<string>();
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                artWhereClauses.Add(@"a.""Status"" = @status");
            }
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                artWhereClauses.Add(@"(UPPER(a.""Title"") LIKE UPPER(@searchTerm) OR UPPER(a.""Summary"") LIKE UPPER(@searchTerm) OR UPPER(a.""Content"") LIKE UPPER(@searchTerm))");
            }

            var artWhereSql = artWhereClauses.Count > 0 ? "WHERE " + string.Join(" AND ", artWhereClauses) : "";
            var countSql = $@"SELECT COUNT(*) FROM ""Content"".""Articles"" a {artWhereSql};";
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = countSql;
                AddParam(cmd, "@status", status?.ToUpperInvariant());
                AddParam(cmd, "@searchTerm", !string.IsNullOrWhiteSpace(searchTerm) ? $"%{searchTerm}%" : null);

                var countResult = await cmd.ExecuteScalarAsync(ct);
                totalCount = Convert.ToInt32(countResult);
            }

            var dataSql = $@"
                SELECT 
                    a.""ArticleId"",
                    'ARTICLE' AS ""ContentType"",
                    a.""Title"",
                    COALESCE(a.""Summary"", SUBSTRING(a.""Content"" FROM 1 FOR 250)) AS ""SummaryOrBody"",
                    COALESCE(a.""AuthorUserId"", a.""AuthorStaffId"", 0) AS ""AuthorUserId"",
                    'Author #' || COALESCE(a.""AuthorUserId"", a.""AuthorStaffId"", 0) AS ""AuthorName"",
                    NULL::BIGINT AS ""CourseNodeId"",
                    false AS ""IsPinned"",
                    a.""AreCommentsLocked"",
                    a.""Status"",
                    COALESCE(r.""ReportCount"", 0) AS ""ReportCount"",
                    a.""CreatedAt"",
                    a.""UpdatedAt""
                FROM ""Content"".""Articles"" a
                LEFT JOIN (
                    SELECT ""TargetId"", COUNT(*) AS ""ReportCount""
                    FROM ""Governance"".""ContentReports""
                    WHERE ""TargetType"" = 'ARTICLE' AND ""Status"" = 'PENDING'
                    GROUP BY ""TargetId""
                ) r ON a.""ArticleId"" = r.""TargetId""
                {artWhereSql}
                ORDER BY a.""CreatedAt"" DESC
                LIMIT @pageSize OFFSET @offset;";

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = dataSql;
                AddParam(cmd, "@status", status?.ToUpperInvariant());
                AddParam(cmd, "@searchTerm", !string.IsNullOrWhiteSpace(searchTerm) ? $"%{searchTerm}%" : null);
                AddParam(cmd, "@pageSize", pageSize);
                AddParam(cmd, "@offset", (pageNumber - 1) * pageSize);

                using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    items.Add(new CommunityContentItemDto(
                        Id: reader.GetInt64(0),
                        ContentType: reader.GetString(1),
                        Title: reader.GetString(2),
                        SummaryOrBody: reader.IsDBNull(3) ? null : reader.GetString(3),
                        AuthorUserId: reader.GetInt64(4),
                        AuthorName: reader.IsDBNull(5) ? null : reader.GetString(5),
                        CourseNodeId: reader.IsDBNull(6) ? null : reader.GetInt64(6),
                        IsPinned: reader.GetBoolean(7),
                        AreCommentsLocked: reader.GetBoolean(8),
                        Status: reader.GetString(9),
                        ReportCount: Convert.ToInt32(reader.GetInt64(10)),
                        CreatedAt: reader.GetDateTime(11),
                        UpdatedAt: reader.GetDateTime(12)
                    ));
                }
            }

            return new PagedResult<CommunityContentItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        var whereClauses = new List<string>();
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            whereClauses.Add(@"q.""Status"" = @status");
        }
        if (courseNodeId.HasValue && courseNodeId.Value > 0)
        {
            whereClauses.Add(@"q.""CourseId"" = @courseNodeId");
        }
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            whereClauses.Add(@"(UPPER(q.""Title"") LIKE UPPER(@searchTerm) OR UPPER(q.""Body"") LIKE UPPER(@searchTerm))");
        }

        var whereSql = whereClauses.Count > 0 ? "WHERE " + string.Join(" AND ", whereClauses) : "";

        // Count query
        var qCountSql = $@"SELECT COUNT(*) FROM ""Content"".""Questions"" q {whereSql};";
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = qCountSql;
            AddParam(cmd, "@status", status?.ToUpperInvariant());
            AddParam(cmd, "@courseNodeId", courseNodeId);
            AddParam(cmd, "@searchTerm", !string.IsNullOrWhiteSpace(searchTerm) ? $"%{searchTerm}%" : null);

            var countResult = await cmd.ExecuteScalarAsync(ct);
            totalCount = Convert.ToInt32(countResult);
        }

        // Data query with report count join
        var qDataSql = $@"
            SELECT 
                q.""QuestionId"",
                'QUESTION' AS ""ContentType"",
                q.""Title"",
                SUBSTRING(q.""Body"" FROM 1 FOR 250) AS ""SummaryOrBody"",
                q.""AuthorUserId"",
                COALESCE(p.""FullName"", 'User #' || q.""AuthorUserId"") AS ""AuthorName"",
                q.""CourseId"" AS ""CourseNodeId"",
                q.""IsPinned"",
                q.""AreCommentsLocked"",
                q.""Status"",
                COALESCE(r.""ReportCount"", 0) AS ""ReportCount"",
                q.""CreatedAt"",
                q.""UpdatedAt""
            FROM ""Content"".""Questions"" q
            LEFT JOIN (
                SELECT ""TargetId"", COUNT(*) AS ""ReportCount""
                FROM ""Governance"".""ContentReports""
                WHERE ""TargetType"" IN ('QUESTION', 'DISCUSSION') AND ""Status"" = 'PENDING'
                GROUP BY ""TargetId""
            ) r ON q.""QuestionId"" = r.""TargetId""
            LEFT JOIN ""Profile"".""UserProfiles"" p ON q.""AuthorUserId"" = p.""UserId""
            {whereSql}
            ORDER BY q.""IsPinned"" DESC, q.""CreatedAt"" DESC
            LIMIT @pageSize OFFSET @offset;";

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = qDataSql;
            AddParam(cmd, "@status", status?.ToUpperInvariant());
            AddParam(cmd, "@courseNodeId", courseNodeId);
            AddParam(cmd, "@searchTerm", !string.IsNullOrWhiteSpace(searchTerm) ? $"%{searchTerm}%" : null);
            AddParam(cmd, "@pageSize", pageSize);
            AddParam(cmd, "@offset", (pageNumber - 1) * pageSize);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                items.Add(new CommunityContentItemDto(
                    Id: reader.GetInt64(0),
                    ContentType: reader.GetString(1),
                    Title: reader.GetString(2),
                    SummaryOrBody: reader.IsDBNull(3) ? null : reader.GetString(3),
                    AuthorUserId: reader.GetInt64(4),
                    AuthorName: reader.IsDBNull(5) ? null : reader.GetString(5),
                    CourseNodeId: reader.IsDBNull(6) ? null : reader.GetInt64(6),
                    IsPinned: reader.GetBoolean(7),
                    AreCommentsLocked: reader.GetBoolean(8),
                    Status: reader.GetString(9),
                    ReportCount: Convert.ToInt32(reader.GetInt64(10)),
                    CreatedAt: reader.GetDateTime(11),
                    UpdatedAt: reader.GetDateTime(12)
                ));
            }
        }

        return new PagedResult<CommunityContentItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<CommunityContentDetailDto?> GetContentDetailAsync(
        string targetType,
        long targetId,
        CancellationToken ct = default)
    {
        var normalizedType = targetType.Trim().ToUpperInvariant();
        CommunityContentDetailDto? detail = null;

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        if (normalizedType is "QUESTION" or "DISCUSSION")
        {
            var sql = @"
                SELECT 
                    q.""QuestionId"",
                    'QUESTION' AS ""ContentType"",
                    q.""Title"",
                    q.""Body"",
                    q.""AuthorUserId"",
                    COALESCE(p.""FullName"", 'User #' || q.""AuthorUserId"") AS ""AuthorName"",
                    q.""CourseId"" AS ""CourseNodeId"",
                    q.""IsPinned"",
                    q.""AreCommentsLocked"",
                    q.""Status"",
                    q.""ViewCount"",
                    q.""CreatedAt"",
                    q.""UpdatedAt""
                FROM ""Content"".""Questions"" q
                LEFT JOIN ""Profile"".""UserProfiles"" p ON q.""AuthorUserId"" = p.""UserId""
                WHERE q.""QuestionId"" = @targetId;";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            AddParam(cmd, "@targetId", targetId);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                detail = new CommunityContentDetailDto(
                    Id: reader.GetInt64(0),
                    ContentType: reader.GetString(1),
                    Title: reader.GetString(2),
                    Body: reader.GetString(3),
                    AuthorUserId: reader.GetInt64(4),
                    AuthorName: reader.IsDBNull(5) ? null : reader.GetString(5),
                    CourseNodeId: reader.IsDBNull(6) ? null : reader.GetInt64(6),
                    IsPinned: reader.GetBoolean(7),
                    AreCommentsLocked: reader.GetBoolean(8),
                    Status: reader.GetString(9),
                    ViewCount: reader.GetInt32(10),
                    CreatedAt: reader.GetDateTime(11),
                    UpdatedAt: reader.GetDateTime(12),
                    RelatedReports: new List<CommunityReportSummaryDto>(),
                    ActionHistory: new List<CommunityActionSummaryDto>()
                );
            }
        }
        else if (normalizedType is "ARTICLE")
        {
            var sql = @"
                SELECT 
                    a.""ArticleId"",
                    'ARTICLE' AS ""ContentType"",
                    a.""Title"",
                    COALESCE(a.""Content"", a.""Summary"") AS ""Body"",
                    COALESCE(a.""AuthorUserId"", a.""AuthorStaffId"", 0) AS ""AuthorUserId"",
                    'Staff/Author' AS ""AuthorName"",
                    NULL::BIGINT AS ""CourseNodeId"",
                    false AS ""IsPinned"",
                    false AS ""AreCommentsLocked"",
                    a.""Status"",
                    a.""ViewCount"",
                    a.""CreatedAt"",
                    a.""UpdatedAt""
                FROM ""Content"".""Articles"" a
                WHERE a.""ArticleId"" = @targetId;";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            AddParam(cmd, "@targetId", targetId);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                detail = new CommunityContentDetailDto(
                    Id: reader.GetInt64(0),
                    ContentType: reader.GetString(1),
                    Title: reader.GetString(2),
                    Body: reader.IsDBNull(3) ? "" : reader.GetString(3),
                    AuthorUserId: reader.GetInt64(4),
                    AuthorName: reader.GetString(5),
                    CourseNodeId: null,
                    IsPinned: false,
                    AreCommentsLocked: false,
                    Status: reader.GetString(9),
                    ViewCount: reader.GetInt32(10),
                    CreatedAt: reader.GetDateTime(11),
                    UpdatedAt: reader.GetDateTime(12),
                    RelatedReports: new List<CommunityReportSummaryDto>(),
                    ActionHistory: new List<CommunityActionSummaryDto>()
                );
            }
        }
        else if (normalizedType is "ANSWER")
        {
            var sql = @"
                SELECT 
                    a.""AnswerId"",
                    'ANSWER' AS ""ContentType"",
                    'Answer for Question #' || a.""QuestionId"" AS ""Title"",
                    a.""Body"",
                    a.""AuthorUserId"",
                    COALESCE(p.""FullName"", 'User #' || a.""AuthorUserId"") AS ""AuthorName"",
                    NULL::BIGINT AS ""CourseNodeId"",
                    false AS ""IsPinned"",
                    false AS ""AreCommentsLocked"",
                    a.""Status"",
                    0 AS ""ViewCount"",
                    a.""CreatedAt"",
                    a.""UpdatedAt""
                FROM ""Content"".""Answers"" a
                LEFT JOIN ""Profile"".""UserProfiles"" p ON a.""AuthorUserId"" = p.""UserId""
                WHERE a.""AnswerId"" = @targetId;";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            AddParam(cmd, "@targetId", targetId);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                detail = new CommunityContentDetailDto(
                    Id: reader.GetInt64(0),
                    ContentType: reader.GetString(1),
                    Title: reader.GetString(2),
                    Body: reader.GetString(3),
                    AuthorUserId: reader.GetInt64(4),
                    AuthorName: reader.IsDBNull(5) ? null : reader.GetString(5),
                    CourseNodeId: null,
                    IsPinned: false,
                    AreCommentsLocked: false,
                    Status: reader.GetString(9),
                    ViewCount: 0,
                    CreatedAt: reader.GetDateTime(11),
                    UpdatedAt: reader.GetDateTime(12),
                    RelatedReports: new List<CommunityReportSummaryDto>(),
                    ActionHistory: new List<CommunityActionSummaryDto>()
                );
            }
        }
        else if (normalizedType is "COMMENT")
        {
            var sql = @"
                SELECT 
                    c.""CommentId"",
                    'COMMENT' AS ""ContentType"",
                    'Comment #' || c.""CommentId"" AS ""Title"",
                    c.""Body"",
                    c.""AuthorUserId"",
                    COALESCE(p.""FullName"", 'User #' || c.""AuthorUserId"") AS ""AuthorName"",
                    NULL::BIGINT AS ""CourseNodeId"",
                    false AS ""IsPinned"",
                    false AS ""AreCommentsLocked"",
                    c.""Status"",
                    0 AS ""ViewCount"",
                    c.""CreatedAt"",
                    c.""UpdatedAt""
                FROM ""Content"".""Comments"" c
                LEFT JOIN ""Profile"".""UserProfiles"" p ON c.""AuthorUserId"" = p.""UserId""
                WHERE c.""CommentId"" = @targetId;";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            AddParam(cmd, "@targetId", targetId);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                detail = new CommunityContentDetailDto(
                    Id: reader.GetInt64(0),
                    ContentType: reader.GetString(1),
                    Title: reader.GetString(2),
                    Body: reader.GetString(3),
                    AuthorUserId: reader.GetInt64(4),
                    AuthorName: reader.IsDBNull(5) ? null : reader.GetString(5),
                    CourseNodeId: null,
                    IsPinned: false,
                    AreCommentsLocked: false,
                    Status: reader.GetString(9),
                    ViewCount: 0,
                    CreatedAt: reader.GetDateTime(11),
                    UpdatedAt: reader.GetDateTime(12),
                    RelatedReports: new List<CommunityReportSummaryDto>(),
                    ActionHistory: new List<CommunityActionSummaryDto>()
                );
            }
        }

        if (detail == null) return null;

        // Fetch related reports
        var reports = await _db.ContentReports
            .AsNoTracking()
            .Where(r => r.TargetType.ToUpper() == normalizedType && r.TargetId == targetId)
            .OrderByDescending(r => r.SubmittedAt)
            .Select(r => new CommunityReportSummaryDto(
                r.ContentReportId,
                r.ReporterUserId,
                r.ReasonCode,
                r.Description,
                r.Status,
                r.SubmittedAt
            ))
            .ToListAsync(ct);

        // Fetch action history
        var actions = await _db.GovernanceActions
            .AsNoTracking()
            .Where(a => a.TargetType.ToUpper() == normalizedType && a.TargetId == targetId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new CommunityActionSummaryDto(
                a.GovernanceActionId,
                a.ActionType,
                a.Reason,
                a.PerformedByGovernanceAccountId,
                a.CreatedAt
            ))
            .ToListAsync(ct);

        return detail with
        {
            RelatedReports = reports,
            ActionHistory = actions
        };
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }
}
