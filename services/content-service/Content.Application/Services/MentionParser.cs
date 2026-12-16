using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.Interfaces;

namespace Content.Application.Services;

// Tiện ích phân tích cú pháp @Mention dạng @[DisplayName](userId) trong nội dung văn bản/markdown
public static partial class MentionParser
{
    [GeneratedRegex(@"@\[[^\]]+\]\((\d+)\)", RegexOptions.Compiled)]
    private static partial Regex MentionRegex();

    /// <summary>
    /// Trích xuất danh sách UserId duy nhất được gắn thẻ trong nội dung, loại trừ người gửi.
    /// </summary>
    public static IReadOnlyList<long> ExtractMentionedUserIds(string? content, long? excludeUserId = null)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var ids = new HashSet<long>();
        foreach (Match match in MentionRegex().Matches(content))
        {
            if (long.TryParse(match.Groups[1].Value, out var userId) && userId > 0)
            {
                if (excludeUserId.HasValue && excludeUserId.Value == userId)
                {
                    continue;
                }
                ids.Add(userId);
            }
        }

        return [.. ids];
    }

    /// <summary>
    /// Gửi thông báo nhắc tên (@Mention) tới tất cả người dùng được gắn thẻ trong nội dung.
    /// </summary>
    public static async Task DispatchMentionsAsync(
        INotificationDispatcher? dispatcher,
        string? content,
        long actorUserId,
        string actionUrl,
        string targetType,
        long targetId,
        CancellationToken ct = default)
    {
        if (dispatcher is null) return;

        var mentionedIds = ExtractMentionedUserIds(content, actorUserId);
        foreach (var targetUserId in mentionedIds)
        {
            await dispatcher.SendNotificationAsync(
                targetUserId,
                "MENTION",
                "Bạn được nhắc tên trong một thảo luận",
                "Ai đó đã gắn thẻ bạn trong một bình luận hoặc câu trả lời mới.",
                actionUrl,
                targetType,
                targetId,
                ct);
        }
    }
}
