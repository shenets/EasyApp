using System.Collections.Concurrent;

namespace EasyApp.Shared.AI;

public sealed record ConversationMessage(string Role, string Content);

public interface IConversationHistoryStore
{
    IReadOnlyList<ConversationMessage> Get(string conversationId);

    void Add(string conversationId, ConversationMessage message);

    bool Remove(string conversationId);
}

public sealed class InMemoryConversationHistoryStore : IConversationHistoryStore
{
    private const int MaxMessagesPerConversation = 20;
    private const int MaxContentLength = 32_000;
    private const int MaxConversations = 1_000;
    private static readonly TimeSpan ConversationTtl = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, ConversationState> conversations = new(StringComparer.Ordinal);

    public IReadOnlyList<ConversationMessage> Get(string conversationId)
    {
        ValidateConversationId(conversationId);
        RemoveExpired();

        return conversations.TryGetValue(conversationId, out var state)
            ? state.GetSnapshotAndTouch()
            : [];
    }

    public void Add(string conversationId, ConversationMessage message)
    {
        ValidateConversationId(conversationId);
        ArgumentNullException.ThrowIfNull(message);

        if (string.IsNullOrWhiteSpace(message.Role))
        {
            throw new ArgumentException("Message role is required.", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(message.Content))
        {
            throw new ArgumentException("Message content is required.", nameof(message));
        }

        if (message.Content.Length > MaxContentLength)
        {
            throw new ArgumentException($"Message content cannot exceed {MaxContentLength} characters.", nameof(message));
        }

        var state = conversations.GetOrAdd(conversationId, static _ => new ConversationState());
        state.Add(message);
        RemoveExpired();
        TrimToLimit();
    }

    private void RemoveExpired()
    {
        var threshold = DateTimeOffset.UtcNow - ConversationTtl;
        foreach (var entry in conversations)
        {
            if (entry.Value.LastAccess < threshold)
            {
                conversations.TryRemove(entry.Key, out _);
            }
        }
    }

    private void TrimToLimit()
    {
        while (conversations.Count > MaxConversations)
        {
            var oldest = conversations.OrderBy(entry => entry.Value.LastAccess).FirstOrDefault();
            if (oldest.Key is null || !conversations.TryRemove(oldest.Key, out _))
            {
                return;
            }
        }
    }

    public bool Remove(string conversationId)
    {
        ValidateConversationId(conversationId);
        return conversations.TryRemove(conversationId, out _);
    }

    private static void ValidateConversationId(string conversationId)
    {
        if (string.IsNullOrWhiteSpace(conversationId) || conversationId.Length > 128)
        {
            throw new ArgumentException("ConversationId must contain between 1 and 128 characters.", nameof(conversationId));
        }
    }

    private sealed class ConversationState
    {
        private readonly object syncRoot = new();
        private readonly List<ConversationMessage> messages = [];

        public DateTimeOffset LastAccess { get; private set; } = DateTimeOffset.UtcNow;

        public void Add(ConversationMessage message)
        {
            lock (syncRoot)
            {
                messages.Add(message);
                LastAccess = DateTimeOffset.UtcNow;

                if (messages.Count > MaxMessagesPerConversation)
                {
                    messages.RemoveRange(0, messages.Count - MaxMessagesPerConversation);
                }
            }
        }

        public IReadOnlyList<ConversationMessage> GetSnapshotAndTouch()
        {
            lock (syncRoot)
            {
                LastAccess = DateTimeOffset.UtcNow;
                return messages.ToArray();
            }
        }
    }
}
