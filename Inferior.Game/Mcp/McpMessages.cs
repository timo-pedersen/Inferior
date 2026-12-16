namespace Inferior.Game.Mcp;

/// <summary>Bounded developer conversation, independent of the simulation and its buses.
/// The MCP worker and game thread exchange immutable message values only.</summary>
internal sealed class McpMessages
{
    public const int MaxLength = 320;
    public const int HistoryLimit = 32;
    private readonly object _gate = new();
    private readonly Queue<Message> _playerMessages = new();
    private string? _agentMessage;
    private long _nextId;

    internal sealed record Message(long Id, string Text);
    internal sealed record Inbox(Message[] Messages, long LatestId, bool MissedMessages);
    internal sealed record View(string? AgentMessage, Message? PlayerMessage);

    public void ShowMessage(string text)
    {
        text = Validate(text);
        lock (_gate) _agentMessage = text;
    }

    public Message PostPlayerMessage(string text)
    {
        text = Validate(text);
        lock (_gate)
        {
            var message = new Message(++_nextId, text);
            _playerMessages.Enqueue(message);
            if (_playerMessages.Count > HistoryLimit) _playerMessages.Dequeue();
            return message;
        }
    }

    public Inbox ReadPlayerMessages(long afterId)
    {
        if (afterId < 0) throw new ArgumentOutOfRangeException(nameof(afterId));
        lock (_gate)
        {
            bool missed = _playerMessages.TryPeek(out var oldest) && afterId < oldest.Id - 1;
            return new Inbox(_playerMessages.Where(message => message.Id > afterId).ToArray(), _nextId, missed);
        }
    }

    public View GetView()
    {
        lock (_gate) return new View(_agentMessage, _playerMessages.LastOrDefault());
    }

    private static string Validate(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength || text.Any(char.IsControl))
            throw new ArgumentException($"Message must contain 1-{MaxLength} printable characters on one line.");
        return text.Trim();
    }
}
