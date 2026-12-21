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
    public void FastHeuristicScanner_Does_Not_Flag_Normal_Words_Like_Cac_Buoi_Lon()
    {
        var result = FastHeuristicScanner.ScanText(
            "Bài 1: Kubernetes Cơ Bản – Cài Đặt Minikube Và Chạy Pod Đầu Tiên",
            "Trong bài viết này, các bạn sinh viên sẽ học cách cấu hình các pod trên Minikube. " +
            "Buổi thực hành hôm nay sẽ giải quyết bài toán dữ liệu lớn với cạc mạng ảo.");

        Assert.False(result.IsFlagged);
        Assert.Equal("CLEAN", result.Category);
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
        var mockTextMod = new Mock<ITextModerationService>();
        var mockNotifier = new Mock<INotificationDispatcher>();

        mockTextMod.Setup(s => s.AnalyzeContentAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OpenAiTextModerationResponse
            {
                IsViolation = true,
                Severity = "SEVERE",
                Confidence = 0.95,
                Categories = new List<string> { "toxic" },
                ReasonVi = "Xúc phạm nặng nề",
                Action = "AUTO_REJECT"
            });

        var service = new ContentModerationService(db, mockTextMod.Object, mockNotifier.Object, NullLogger<ContentModerationService>.Instance);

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

    [Fact]
    public async Task ModerationQueue_Excludes_Reviewed_Items_From_Active_Queue_And_Includes_In_Processed_Queue()
    {
        var options = new DbContextOptionsBuilder<ContentDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var db = new ContentDbContext(options);
        var mockTextMod = new Mock<ITextModerationService>();
        var mockNotifier = new Mock<INotificationDispatcher>();
        var service = new ContentModerationService(db, mockTextMod.Object, mockNotifier.Object, NullLogger<ContentModerationService>.Instance);

        // Seed 1 active item and 1 reviewed item
        db.ContentModerations.Add(new ContentModeration
        {
            ContentModerationId = 1,
            TargetType = "QUESTION",
            TargetId = 11,
            AuthorUserId = 2,
            TargetTitle = "Active Question",
            Status = "REJECTED_QUARANTINED",
            RejectCount = 1,
            ReviewedAt = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        db.ContentModerations.Add(new ContentModeration
        {
            ContentModerationId = 2,
            TargetType = "QUESTION",
            TargetId = 12,
            AuthorUserId = 3,
            TargetTitle = "Processed Question",
            Status = "REJECTED_QUARANTINED",
            RejectCount = 2,
            ReviewedAt = DateTime.UtcNow,
            ReviewedByStaffId = 1,
            ReviewerDecision = "REJECT",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        // 1. Active queue (ALL / null) should ONLY contain item 1
        var activeQueue = await service.GetModerationQueueAsync(null);
        Assert.Single(activeQueue);
        Assert.Equal(1, activeQueue[0].ContentModerationId);

        // 2. Processed queue (PROCESSED) should contain item 2
        var processedQueue = await service.GetModerationQueueAsync("PROCESSED");
        Assert.Single(processedQueue);
        Assert.Equal(2, processedQueue[0].ContentModerationId);
        Assert.NotNull(processedQueue[0].ReviewedAt);
        Assert.Equal("REJECT", processedQueue[0].ReviewerDecision);

        // 3. Submit appeal on item 2 should return it to active queue
        var appealSuccess = await service.SubmitAppealAsync(3, new SubmitAppealRequest("QUESTION", 12, "Lý do hợp lý"));
        Assert.True(appealSuccess);

        activeQueue = await service.GetModerationQueueAsync(null);
        Assert.Equal(2, activeQueue.Count);
    }

    [Fact]
    public void DetectNsfwSkinTone_Does_Not_Flag_DevOps_Cloud_Illustration_Diagram()
    {
        // 64x64 bitmap with cream/yellow pastel background (RGB 252, 238, 199) commonly used in infographics & cloud diagrams
        // Standard PNG signature and raw uncompressed stream or 64x64 buffer
        var width = 64;
        var height = 64;
        var rgbData = new byte[width * height * 3];
        for (int i = 0; i < rgbData.Length; i += 3)
        {
            // Fill background with warm pastel cream/yellow #FCEEC7
            rgbData[i] = 252;     // R
            rgbData[i + 1] = 238; // G
            rgbData[i + 2] = 199; // B
        }

        // Draw some cloud/gear tech shapes in center (blue, black)
        for (int y = 20; y < 40; y++)
        {
            for (int x = 20; x < 40; x++)
            {
                int idx = (y * width + x) * 3;
                rgbData[idx] = 0;     // R
                rgbData[idx + 1] = 120; // G
                rgbData[idx + 2] = 215; // B (Azure/AWS Blue)
            }
        }

        // Encode as BMP stream
        using var ms = new MemoryStream();
        int rowBytes = (width * 3 + 3) & ~3;
        int dataSize = rowBytes * height;
        int fileSize = 54 + dataSize;
        
        using (var writer = new BinaryWriter(ms, Encoding.Default, leaveOpen: true))
        {
            // BMP Header (14 bytes)
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(fileSize);
            writer.Write((short)0);
            writer.Write((short)0);
            writer.Write(54); // data offset

            // DIB Header (40 bytes)
            writer.Write(40); // header size
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);  // color planes
            writer.Write((short)24); // bpp
            writer.Write(0);        // BI_RGB compression
            writer.Write(dataSize);
            writer.Write(2835);     // horizontal ppm
            writer.Write(2835);     // vertical ppm
            writer.Write(0);
            writer.Write(0);

            // Pixel data (bottom-up)
            byte[] padding = new byte[rowBytes - width * 3];
            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = 0; x < width; x++)
                {
                    int srcIdx = (y * width + x) * 3;
                    writer.Write(rgbData[srcIdx + 2]); // B
                    writer.Write(rgbData[srcIdx + 1]); // G
                    writer.Write(rgbData[srcIdx]);     // R
                }
                if (padding.Length > 0)
                {
                    writer.Write(padding);
                }
            }
        }
        ms.Position = 0;

        var (isNsfw, skinRatio, reason) = FastHeuristicScanner.DetectNsfwSkinTone(ms);
        Assert.False(isNsfw);
        Assert.True(skinRatio < 0.10);
    }

    [Theory]
    [InlineData("https://nhacaikubet88.com/dang-ky", true)]
    [InlineData("https://phimmoichill.net/xem-phim-lau-hd", true)]
    [InlineData("https://tai-xiu-online-sunwin.vip", true)]
    [InlineData("https://learn.microsoft.com/en-us/dotnet/core", false)]
    public void FastHeuristicScanner_Detects_Known_Malicious_Backlink_Urls(string url, bool expectedFlagged)
    {
        var result = FastHeuristicScanner.ScanText("Chia sẻ tài liệu học tập", $"Các bạn tham khảo tại đây nhé: {url}");
        Assert.Equal(expectedFlagged, result.IsFlagged);
        if (expectedFlagged)
        {
            Assert.True(result.IsSevere);
            Assert.Equal("MALICIOUS_BACKLINK", result.Category);
        }
    }

    [Fact]
    public async Task ModerationService_AutoRejects_When_AiBacklinkDetector_Flags_Gambling_PiratedMovie_Or_Ecommerce_Link()
    {
        var options = new DbContextOptionsBuilder<ContentDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var db = new ContentDbContext(options);
        var mockDeepSeek = new Mock<ITextModerationService>();
        var mockNotifier = new Mock<INotificationDispatcher>();
        var mockBacklink = new Mock<IBacklinkModerationService>();

        mockBacklink
            .Setup(b => b.ScanBacklinksAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BacklinkScanResponse
            {
                IsViolation = true,
                Severity = "SEVERE",
                Action = "AUTO_REJECT",
                Confidence = 0.96,
                Categories = new List<string> { "PIRATED_MOVIE_BACKLINK" },
                ReasonVi = "Phát hiện 1 liên kết (backlink) độc hại hoặc vi phạm Tiêu chuẩn cộng đồng: https:// mysterious-stream-site.org/watch (Phim lậu - 96%).",
                TotalLinksScanned = 1,
                MaliciousCount = 1,
                Results = new List<BacklinkItemResult>
                {
                    new()
                    {
                        Url = "https://mysterious-stream-site.org/watch",
                        Domain = "mysterious-stream-site.org",
                        Label = "Phim lậu",
                        RawLabel = "movies",
                        IsMalicious = true,
                        Confidence = 0.96,
                        Category = "PIRATED_MOVIE_BACKLINK",
                        ReasonVi = "Liên kết (backlink) dẫn đến trang web phim lậu hoặc vi phạm bản quyền."
                    }
                }
            });

        var service = new ContentModerationService(
            db,
            mockDeepSeek.Object,
            mockNotifier.Object,
            NullLogger<ContentModerationService>.Instance,
            fileStorage: null,
            backlinkService: mockBacklink.Object);

        var article = new Article
        {
            ArticleId = 505,
            AuthorUserId = 12,
            Title = "Tổng hợp tài liệu học môn Mạng máy tính",
            Content = "Các bạn vào trang https://mysterious-stream-site.org/watch để tải slide nhé.",
            Status = "PUBLISHED"
        };
        db.Articles.Add(article);
        await db.SaveChangesAsync();

        var scan = await service.ScanAndModerateAsync(new ContentScanRequest(
            "ARTICLE",
            505,
            12,
            article.Title,
            article.Content));

        Assert.True(scan.IsViolation);
        Assert.Equal("SEVERE", scan.Severity);
        Assert.Equal("AUTO_REJECT", scan.Action);
        Assert.Contains("PIRATED_MOVIE_BACKLINK", scan.Categories);
        Assert.Equal("https://mysterious-stream-site.org/watch", scan.FastScanMatch);

        var updatedArticle = await db.Articles.FirstAsync(a => a.ArticleId == 505);
        Assert.Equal("REJECTED", updatedArticle.Status);

        var moderationRecord = await db.ContentModerations.FirstOrDefaultAsync(m => m.TargetId == 505 && m.TargetType == "ARTICLE");
        Assert.NotNull(moderationRecord);
        Assert.Equal("REJECTED_QUARANTINED", moderationRecord!.Status);
    }
}
