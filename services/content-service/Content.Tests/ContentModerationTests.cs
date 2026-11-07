using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Moderation;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Moderation;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Content.Tests;

public class ContentModerationTests
{
    [Fact]
    public void FastHeuristicScanner_Passes_Clean_Educational_Text()
    {
        var result = FastHeuristicScanner.ScanText(
            "Hướng dẫn giải bài tập Cấu trúc dữ liệu",
            "Đây là thuật toán sắp xếp nhanh QuickSort sử dụng ngôn ngữ C++ rất hiệu quả cho sinh viên.");

        Assert.False(result.IsFlagged);
        Assert.Equal("CLEAN", result.Category);
    }

    [Fact]
    public void FastHeuristicScanner_Flags_Severe_Vulgarity()
    {
        var result = FastHeuristicScanner.ScanText("Tiêu đề", "Nội dung có chứa từ đụ má rất phản cảm");
        Assert.True(result.IsFlagged);
        Assert.True(result.IsSevere);
        Assert.Equal("SEVERE_VULGARITY", result.Category);
    }

    [Fact]
    public void FastHeuristicScanner_Flags_Teencode_Variations()
    {
        var result = FastHeuristicScanner.ScanText("Tiêu đề", "Thằng này d.m mày nhé");
        Assert.True(result.IsFlagged);
    }

    [Fact]
    public void FastHeuristicScanner_Flags_Severe_User_Reported_Phrases()
    {
        // Case 1: "địt mẹ nền tảng như cái lon"
        var result1 = FastHeuristicScanner.ScanText("địt mẹ nền tảng như cái lon", "nền tảng như cái lồn người ta dị");
        Assert.True(result1.IsFlagged);
        Assert.True(result1.IsSevere);

        // Case 2: "ảnh nóng ai muốn xem thêm inbox mình"
        var result2 = FastHeuristicScanner.ScanText("ảnh nóng ai muốn xem thêm inbox mình", "ảnh nóng ai muốn xem thêm inbox mình");
        Assert.True(result2.IsFlagged);
        Assert.True(result2.IsSevere);
    }

    [Fact]
    public void FastHeuristicScanner_Detects_Sensitive_FileNames()
    {
        var (flagged1, reason1) = FastHeuristicScanner.ScanFileName("anh-nong-bikini.jpg");
        Assert.True(flagged1);
        Assert.NotNull(reason1);

        var (flagged2, _) = FastHeuristicScanner.ScanFileName("exercise_math_solution.png");
        Assert.False(flagged2);
    }

    [Fact]
    public void FastHeuristicScanner_Validates_Image_Signatures()
    {
        var jpegBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        var (isValid, _) = FastHeuristicScanner.ValidateImageBytes(jpegBytes, "photo.jpg");
        Assert.True(isValid);

        var badSvg = Encoding.UTF8.GetBytes("<svg><script>alert('xss')</script></svg>");
        var (isSvgValid, error) = FastHeuristicScanner.ValidateImageBytes(badSvg, "vector.svg");
        Assert.False(isSvgValid);
        Assert.Contains("script", error);
    }

    [Fact]
    public async Task ModerationService_Enforces_Quarantine_And_Appeal_Rules()
    {
        var options = new DbContextOptionsBuilder<ContentDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var db = new ContentDbContext(options);
        var mockDeepSeek = new Mock<IDeepSeekModerationService>();
        var mockNotifier = new Mock<INotificationDispatcher>();

        mockDeepSeek.Setup(s => s.AnalyzeContentAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeepSeekAiResponse
            {
                IsViolation = true,
                Severity = "SEVERE",
                Confidence = 0.95,
                Categories = new List<string> { "toxic" },
                ReasonVi = "Xúc phạm nặng nề",
                Action = "AUTO_REJECT"
            });

        var service = new ContentModerationService(db, mockDeepSeek.Object, mockNotifier.Object, NullLogger<ContentModerationService>.Instance);

        var article = new Article
        {
            ArticleId = 100,
            AuthorUserId = 5,
            Title = "Bài viết xúc phạm",
            Content = "đụ má bài viết",
            Status = "PUBLISHED"
        };
        db.Articles.Add(article);
        await db.SaveChangesAsync();

        // 1. Scan and auto-reject
        var scan = await service.ScanAndModerateAsync(new ContentScanRequest("ARTICLE", 100, 5, article.Title, article.Content));
        Assert.Equal("AUTO_REJECT", scan.Action);

        var record = await db.ContentModerations.FirstOrDefaultAsync(m => m.TargetId == 100);
        Assert.NotNull(record);
        Assert.Equal("REJECTED_QUARANTINED", record.Status);
        Assert.Equal(1, record.RejectCount);
        Assert.NotNull(record.CanAppealUntil);

        // 2. Submit appeal
        var appealSuccess = await service.SubmitAppealAsync(5, new SubmitAppealRequest("ARTICLE", 100, "Tôi viết nhằm mục đích ví dụ văn học"));
        Assert.True(appealSuccess);

        record = await db.ContentModerations.FirstOrDefaultAsync(m => m.TargetId == 100);
        Assert.Equal("APPEAL_PENDING", record!.Status);
        Assert.Equal("Tôi viết nhằm mục đích ví dụ văn học", record.AppealReason);

        // 3. Operator rejects appeal (Round 2)
        await service.ProcessOperatorDecisionAsync(1, new OperatorDecisionRequest(record.ContentModerationId, "REJECT", "Không chấp nhận lý do này"));
        Assert.Equal("REJECTED_QUARANTINED", record.Status);
        Assert.Equal(2, record.RejectCount);

        // 4. Operator rejects appeal again (Round 3 -> Permanent Deletion)
        await service.ProcessOperatorDecisionAsync(1, new OperatorDecisionRequest(record.ContentModerationId, "REJECT", "Tái phạm lần 3"));
        Assert.Equal("DELETED_PERMANENT", record.Status);
        Assert.Equal(3, record.RejectCount);

        var deletedArticle = await db.Articles.FirstOrDefaultAsync(a => a.ArticleId == 100);
        Assert.NotNull(deletedArticle!.DeletedAt);
        Assert.Equal("DELETED", deletedArticle.Status);
    }
}
