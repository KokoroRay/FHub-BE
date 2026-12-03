using Content.Application.Services;
using Xunit;

namespace Content.Tests;

public class MentionParserTests
{
    [Fact]
    public void ExtractMentionedUserIds_ExtractsUniqueIds_AndExcludesActor()
    {
        var text = "Chào @[Nguyen Van A](101) và @[Tran Thi B](202), nhờ @[Nguyen Van A](101) và @[Self](50) xem giúp.";
        var result = MentionParser.ExtractMentionedUserIds(text, excludeUserId: 50);

        Assert.Equal(2, result.Count);
        Assert.Contains(101L, result);
        Assert.Contains(202L, result);
        Assert.DoesNotContain(50L, result);
    }

    [Fact]
    public void ExtractMentionedUserIds_EmptyOrNoMentions_ReturnsEmpty()
    {
        Assert.Empty(MentionParser.ExtractMentionedUserIds(null));
        Assert.Empty(MentionParser.ExtractMentionedUserIds("   "));
        Assert.Empty(MentionParser.ExtractMentionedUserIds("Bình luận bình thường không tag ai."));
    }
}
