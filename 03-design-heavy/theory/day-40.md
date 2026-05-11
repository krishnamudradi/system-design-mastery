# Day 40 — Designing WhatsApp / Signal (Chat & Messaging)

> **TLDR**
> A messaging platform must deliver messages reliably (at-least-once with client-side dedup),
> in order (per-conversation sequence IDs), with minimal latency, to potentially offline
> recipients (durable queue). The hard problems are: group fan-out (1 message → N deliveries),
> presence/online status at scale (billions of state changes/day), end-to-end encryption
> without key management on the server, and graceful degradation when recipients are offline
> (APNs/FCM push notifications + offline queue).

---

## Key Concepts

### High-Level Architecture

```
  Alice (online)                          Bob (online / offline)
    │                                       │
    │ send message                          │ receive message
    ▼                                       ▼
  WebSocket Connection                   WebSocket Connection
    │                                       ▲
    ▼                                       │
  Chat Gateway (stateful node)          Chat Gateway (Bob's node)
    │                                       ▲
    ▼                                       │
  Message Service                        Message Service
    │                                       ▲
    ├──► Message Store (Cassandra)          │
    │                                       │
    ├──► Routing Service ─────────────────►─┤  Bob online? → WebSocket push
    │    (which gateway has Bob?)           │  Bob offline? → Push Notification
    │                                       │              + enqueue in offline queue
    └──► Kafka "messages" topic
```

### Single vs Group Messaging

```
1-1 message:
  conversation_id = hash(sorted([user_a_id, user_b_id]))
  1 message record → 1 delivery

Group message (N members):
  conversation_id = group_id
  1 message record → N deliveries (fan-out)
  Fan-out strategies:
    A) Write to each member's inbox (Cassandra row per recipient) — simple, high write amp
    B) Write once to group log; each client tracks their own read cursor — low write amp
  WhatsApp uses B: single group message log; client maintains last-seen sequence
```

### Message Delivery Guarantees

```
At-least-once delivery:
  Sender keeps message in local queue until receives ACK from server.
  Server keeps message in Cassandra until receives ACK from recipient.
  Each message has a client-generated idempotency key.

Deduplication on recipient:
  Client maintains a seen-message-ids set (or checks sequence ID continuity).
  If duplicate received: display once, silently discard extra.

Exactly-once display:
  = at-least-once delivery + client-side dedup
```

### Message Ordering — Sequence IDs

```
Per-conversation sequence ID (monotonically increasing integer):
  seq_id is assigned by server when message is persisted.
  Client displays messages sorted by seq_id.
  Gap detection: if client has seq_ids 1,2,3,5 → knows seq_id 4 is missing → re-fetch.

Cassandra schema:
  CREATE TABLE messages (
    conversation_id UUID,
    seq_id          BIGINT,
    sender_id       UUID,
    payload         BLOB,          -- encrypted ciphertext
    sent_at         TIMESTAMP,
    PRIMARY KEY (conversation_id, seq_id)
  ) WITH CLUSTERING ORDER BY (seq_id ASC);

  Partition = conversation. Clustering = seq_id (time-ordered within partition).
```

### End-to-End Encryption (Signal Protocol Sketch)

```
Key concepts:
  - Each device has an Identity Key (long-term Ed25519 key pair)
  - Signed PreKeys: medium-term key pairs uploaded to key server, signed by identity key
  - One-time PreKeys: single-use key pairs uploaded in bulk

Session establishment (X3DH — Extended Triple Diffie-Hellman):
  Alice wants to message Bob (offline):
    1. Alice fetches Bob's identity key + signed prekey + one-time prekey from key server
    2. Alice computes shared secret: DH(alice_identity, bob_prekey) ⊕ ...
    3. Alice encrypts with shared secret → sends ciphertext + alice's ephemeral key
    4. Bob, when online, computes same shared secret → decrypts
  Server never sees plaintext or the shared secret.

Double Ratchet (ongoing messages):
  Every message advances both a Diffie-Hellman ratchet and a hash ratchet.
  Provides forward secrecy (past messages safe if current key compromised)
  and break-in recovery.
```

### Presence / Online Status

```
Scale challenge:
  1 billion users. Even if 20% are online = 200M concurrent presence states.
  Each user connects → server must record "user X is online on gateway node Y".
  Each user disconnects → server must record "user X is offline".
  Each message send → server must look up "is recipient online? which gateway?"

Solution:
  Redis hash: presence:{user_id} → { gateway_id, last_heartbeat_ms }
  TTL: 30 seconds (heartbeat must refresh every 15s; expires if client disconnects)
  HSET presence:{user_id} gateway gateway-node-3 ts 1715000000000
  EXPIRE presence:{user_id} 30

  To check if user is online: HGETALL presence:{user_id} → non-empty = online

  Scale: 200M entries × ~50 bytes = ~10 GB Redis (very manageable)

Presence fan-out (show Bob that Alice is typing):
  Typing indicator is transient — send directly via gateway, never persist.
  Alice's gateway publishes to Redis Pub/Sub channel: presence:typing:{conversation_id}
  Bob's gateway subscribes → forwards to Bob's WebSocket.
```

### Read Receipts

```
Single tick (sent to server):
  Server ACKs message persistence → client shows single tick

Double tick (delivered to recipient device):
  Recipient device ACKs receipt → server notifies sender → double tick
  Stored as delivery_receipts table or Redis set: delivered:{message_id}:{user_id}

Blue tick (read by recipient):
  Recipient app fires a read event when user opens conversation
  Server fan-outs read receipt back to sender
  Read receipts can be disabled (privacy setting)
```

### Push Notifications — APNs / FCM

```
When Bob is offline:
  Message Service checks presence → Bob offline
  → Publish to notification topic (Kafka)
  → Notification Service:
      if Bob has iOS device: send via APNs (Apple Push Notification service)
      if Bob has Android: send via FCM (Firebase Cloud Messaging)

Notification payload (minimal — don't send message content):
  { "conversation_id": "...", "sender": "Alice", "badge": 3 }
  Full message is fetched when Bob opens app (prevents storing plaintext on Apple/Google servers)

APNs reliability:
  APNs stores at most 1 notification per device per app if device offline.
  For chat: send a generic "you have new messages" — app fetches on open.
```

### Offline Message Queue

```
When Bob is offline, messages must be durably stored for retrieval.
  Cassandra messages table IS the offline queue (same table, never deleted until TTL).
  When Bob comes online:
    1. Client sends last_seen_seq_id per conversation
    2. Server queries: SELECT * FROM messages WHERE conversation_id = ? AND seq_id > ?
    3. Delivers gap messages in order
    4. Bob ACKs receipt

Message retention:
  WhatsApp: messages deleted from server after delivery
  Telegram: stored in cloud (optional)
  Signal: not stored on server at all (only while recipient offline)
```

### Group Fan-out at Scale

```
WhatsApp group limit: 1024 members (2024)
Telegram: 200,000 members

For a group of N members:
  Option A: Write to N member inboxes on send → O(N) writes per message
    Problem: 200K-member group × 100 msg/min = 20M writes/min per group
  Option B: Single group log + member read cursors (WhatsApp approach)
    1 write per message; each client's cursor tracks how far they've read
    Server queries unread messages per member on reconnect

For very large groups: restrict to "broadcast" semantic (no delivery receipts per member)
```

### Media Upload — S3 + CDN

```
Large media (images, video, audio) is never sent inline in the chat protocol.

Flow:
  1. Sender: upload encrypted media to S3 via pre-signed URL
  2. Sender: include media_url + decryption_key in message payload
  3. Server: store message with media_url (never sees decryption key)
  4. Recipient: download from S3/CDN using media_url; decrypt client-side
  5. CDN caches media for 7 days (key shared only between participants)
```

---

## .NET 8 Code Snippet — Message Persistence with Cassandra

```csharp
public record ChatMessage(
    Guid ConversationId,
    long SeqId,
    Guid SenderId,
    byte[] EncryptedPayload,   // ciphertext — server never decrypts
    DateTimeOffset SentAt);

public class MessageRepository(ISession cassandra)
{
    private static readonly PreparedStatement _insert = cassandra.Prepare(
        "INSERT INTO messages (conversation_id, seq_id, sender_id, payload, sent_at) " +
        "VALUES (?, ?, ?, ?, ?) USING TTL 2592000"); // 30-day TTL

    private static readonly PreparedStatement _fetchMissed = cassandra.Prepare(
        "SELECT * FROM messages WHERE conversation_id = ? AND seq_id > ? LIMIT 200");

    public async Task SaveAsync(ChatMessage msg)
    {
        var bound = _insert.Bind(
            msg.ConversationId, msg.SeqId, msg.SenderId,
            msg.EncryptedPayload, msg.SentAt.UtcDateTime);
        await cassandra.ExecuteAsync(bound);
    }

    public async Task<IEnumerable<ChatMessage>> GetMissedAsync(
        Guid conversationId, long afterSeqId)
    {
        var rs = await cassandra.ExecuteAsync(
            _fetchMissed.Bind(conversationId, afterSeqId));
        return rs.Select(row => new ChatMessage(
            row.GetValue<Guid>("conversation_id"),
            row.GetValue<long>("seq_id"),
            row.GetValue<Guid>("sender_id"),
            row.GetValue<byte[]>("payload"),
            row.GetValue<DateTimeOffset>("sent_at")));
    }
}
```

---

## .NET 8 Code Snippet — Presence with Redis + Heartbeat

```csharp
public class PresenceService(IDatabase redis)
{
    public async Task RegisterOnlineAsync(Guid userId, string gatewayNodeId)
    {
        string key = $"presence:{userId}";
        await redis.HashSetAsync(key,
        [
            new HashEntry("gateway", gatewayNodeId),
            new HashEntry("ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
        ]);
        await redis.KeyExpireAsync(key, TimeSpan.FromSeconds(30));
    }

    public async Task<string?> GetGatewayNodeAsync(Guid userId)
    {
        // Returns null if user offline (key expired or missing)
        string key = $"presence:{userId}";
        var val = await redis.HashGetAsync(key, "gateway");
        return val.HasValue ? val.ToString() : null;
    }

    // Client calls every 15 seconds to keep presence alive
    public async Task HeartbeatAsync(Guid userId)
    {
        string key = $"presence:{userId}";
        await redis.KeyExpireAsync(key, TimeSpan.FromSeconds(30));
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Group message storage | Write to each member inbox | Single log + cursors | Single log + cursors for large groups |
| Presence storage | RDBMS | Redis with TTL | Redis TTL; database too slow for 200M rows × heartbeat |
| Offline queue | Separate queue table | Reuse messages table | Reuse messages table; same data, different query |
| E2E encryption | Server-managed keys | Client-managed (Signal Protocol) | Signal Protocol for true E2E |
| Read receipts | Always on | Optional (privacy) | Optional; WhatsApp lets users disable |
| Media | Inline in message | External S3 + CDN | External; media can be 100s MB; protocol stays small |

---

## Interview Checklist

- [ ] Explain at-least-once delivery + client-side dedup = exactly-once display
- [ ] Describe per-conversation sequence IDs for ordering and gap detection
- [ ] Explain Cassandra schema: (conversation_id, seq_id) primary key for time-ordered queries
- [ ] Sketch Signal Protocol: X3DH for session setup, Double Ratchet for forward secrecy
- [ ] Describe presence with Redis hash + 30s TTL + 15s heartbeat
- [ ] Explain offline message queue: reuse Cassandra messages table, fetch by seq_id gap on reconnect
- [ ] Cover push notifications: APNs for iOS, FCM for Android; send minimal payload only
- [ ] Explain group fan-out: single log + cursor vs per-member inbox — trade-offs
- [ ] Describe media upload: pre-signed S3 URL + client-side encryption, decryption key in message
- [ ] Explain typing indicators: transient, never persisted, Redis Pub/Sub per conversation
- [ ] Discuss read receipts: single/double/blue tick state machine
- [ ] Estimate scale: WhatsApp handles 100B messages/day; 500M DAU; ~5M msgs/s peak

---

## Cross-References

- **Day 31** — Kafka for message pipeline; fanout consumers for notification and analytics
- **Day 32** — Cassandra partitioning by conversation_id; consistent hashing for gateway nodes
- **Day 34** — Outbox pattern for reliable message delivery acknowledgement pipeline
- **Day 38** — WebSocket gateway fan-out pattern identical to Twitter timeline streaming
- **Day 39** — Push notifications (APNs/FCM) same infrastructure as Uber driver alerts
- **Day 41** — DM feature in Instagram uses the same WebSocket + Cassandra stack
