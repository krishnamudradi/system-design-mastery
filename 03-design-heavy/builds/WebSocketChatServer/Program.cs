// =============================================================================
// WebSocketChatServer — System Design Concept: Real-Time Communication
// -----------------------------------------------------------------------------
// In production, each ChatUser maps to a WebSocket connection held in memory
// on a single server. To scale horizontally, a pub/sub layer (Redis Pub/Sub or
// Kafka) fans out messages so users on different servers still receive them.
// Room history is typically stored in Cassandra (append-only, time-ordered).
//
// Key interview trade-offs:
//   • Fanout on write (pre-deliver to all room members) vs on read (fetch on join)
//   • WebSocket vs SSE — WebSocket is bidirectional; SSE is server-push only
//   • Message ordering — sequence IDs per room, not global timestamps
// =============================================================================

using System.Collections.Concurrent;

// ── Domain models ─────────────────────────────────────────────────────────────

record ChatUser(string Id, string DisplayName);

record ChatMessage(
    string Id,
    string SenderId,
    string? RoomId,           // null for direct messages
    string? RecipientId,      // null for room messages
    string Body,
    DateTimeOffset SentAt);

// ── Interface ─────────────────────────────────────────────────────────────────

interface IChatServer
{
    /// <summary>Register a new user and open their "connection".</summary>
    void Connect(ChatUser user);

    /// <summary>Add user to a named room, creating it if it doesn't exist.</summary>
    void JoinRoom(string userId, string roomId);

    /// <summary>Broadcast a message to every member currently in the room.</summary>
    void SendMessage(string senderId, string roomId, string body);

    /// <summary>Deliver a message to a single recipient only.</summary>
    void SendDirectMessage(string senderId, string recipientId, string body);

    /// <summary>Return the last <paramref name="limit"/> messages for a room.</summary>
    IReadOnlyList<ChatMessage> GetRoomHistory(string roomId, int limit = 50);
}

// ── In-memory implementation ──────────────────────────────────────────────────

sealed class InMemoryChatServer : IChatServer
{
    private readonly ConcurrentDictionary<string, ChatUser> _users   = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _rooms = new();  // roomId → userIds
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _history = new();
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _inbox = new(); // userId → DMs

    public void Connect(ChatUser user)
    {
        _users[user.Id] = user;
        _inbox.TryAdd(user.Id, new List<ChatMessage>());
        Console.WriteLine($"[CONNECT] {user.DisplayName} connected (id={user.Id})");
    }

    public void JoinRoom(string userId, string roomId)
    {
        if (!_users.ContainsKey(userId))
            throw new InvalidOperationException($"User {userId} not connected.");

        var members = _rooms.GetOrAdd(roomId, _ => new HashSet<string>());
        lock (members) members.Add(userId);

        _history.TryAdd(roomId, new List<ChatMessage>());
        Console.WriteLine($"[JOIN]    {_users[userId].DisplayName} joined room '{roomId}'");
    }

    public void SendMessage(string senderId, string roomId, string body)
    {
        if (!_rooms.TryGetValue(roomId, out var members))
            throw new InvalidOperationException($"Room '{roomId}' does not exist.");

        var msg = new ChatMessage(
            Guid.NewGuid().ToString("N")[..8],
            senderId, roomId, null, body, DateTimeOffset.UtcNow);

        lock (_history[roomId]) _history[roomId].Add(msg);

        // TODO: In production, publish to Redis Pub/Sub channel keyed by roomId.
        //       Each server subscribes and delivers to its local WebSocket connections.
        string sender = _users.TryGetValue(senderId, out var u) ? u.DisplayName : senderId;
        HashSet<string> snapshot;
        lock (members) snapshot = [..members];
        foreach (var memberId in snapshot)
            Console.WriteLine($"[ROOM:{roomId}] → {_users[memberId].DisplayName}: [{sender}] {body}");
    }

    public void SendDirectMessage(string senderId, string recipientId, string body)
    {
        if (!_users.ContainsKey(recipientId))
            throw new InvalidOperationException($"Recipient {recipientId} not connected.");

        var msg = new ChatMessage(
            Guid.NewGuid().ToString("N")[..8],
            senderId, null, recipientId, body, DateTimeOffset.UtcNow);

        lock (_inbox[recipientId]) _inbox[recipientId].Add(msg);

        // TODO: Look up which server holds the recipient's WebSocket and route via
        //       a user→server mapping stored in Redis.
        string sender = _users.TryGetValue(senderId, out var u) ? u.DisplayName : senderId;
        Console.WriteLine($"[DM]      → {_users[recipientId].DisplayName}: [{sender}] {body}");
    }

    public IReadOnlyList<ChatMessage> GetRoomHistory(string roomId, int limit = 50)
    {
        // TODO: In production query Cassandra:
        //   SELECT * FROM messages WHERE room_id=? ORDER BY sent_at DESC LIMIT ?
        if (!_history.TryGetValue(roomId, out var history)) return [];
        lock (history) return history.TakeLast(limit).ToList();
    }
}

// ── Demo ──────────────────────────────────────────────────────────────────────

static class Program
{
    static void Main()
    {
        Console.WriteLine("=== WebSocket Chat Server Demo ===\n");

        IChatServer server = new InMemoryChatServer();

        var alice = new ChatUser("u1", "Alice");
        var bob   = new ChatUser("u2", "Bob");
        var carol = new ChatUser("u3", "Carol");

        server.Connect(alice);
        server.Connect(bob);
        server.Connect(carol);

        Console.WriteLine();
        server.JoinRoom("u1", "general");
        server.JoinRoom("u2", "general");
        server.JoinRoom("u3", "general");
        server.JoinRoom("u1", "engineering");
        server.JoinRoom("u2", "engineering");

        Console.WriteLine();
        server.SendMessage("u1", "general",     "Hey everyone!");
        server.SendMessage("u2", "general",     "Hi Alice!");
        server.SendMessage("u1", "engineering", "Anyone reviewed the PR?");
        server.SendMessage("u2", "engineering", "Looking at it now.");

        Console.WriteLine();
        server.SendDirectMessage("u3", "u1", "Alice, can we sync?");

        Console.WriteLine();
        Console.WriteLine("--- Room history (general, last 5) ---");
        foreach (var m in server.GetRoomHistory("general", 5))
            Console.WriteLine($"  [{m.SentAt:HH:mm:ss}] {m.SenderId}: {m.Body}");
    }
}
