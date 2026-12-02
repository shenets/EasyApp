using EasyApp.Shared.AI;

namespace Worker.Uploader.Tests;

public sealed class AiConversationHistoryTests
{
    [Fact]
    public void Get_ShouldKeepConversationsIsolated()
    {
        var store = new InMemoryConversationHistoryStore();
        store.Add("one", new ConversationMessage("user", "first"));
        store.Add("two", new ConversationMessage("user", "second"));

        var first = store.Get("one");
        var second = store.Get("two");

        Assert.Single(first);
        Assert.Equal("first", first[0].Content);
        Assert.Single(second);
        Assert.Equal("second", second[0].Content);
    }

    [Fact]
    public void Add_ShouldKeepOnlyTheNewestMessages()
    {
        var store = new InMemoryConversationHistoryStore();
        for (var index = 0; index < 25; index++)
        {
            store.Add("conversation", new ConversationMessage("user", index.ToString()));
        }

        var history = store.Get("conversation");

        Assert.Equal(20, history.Count);
        Assert.Equal("5", history[0].Content);
        Assert.Equal("24", history[^1].Content);
    }
}
