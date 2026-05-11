// =============================================================================
// MiniNotificationService — System Design Concept: Multi-Channel Delivery
// -----------------------------------------------------------------------------
// A notification service fans out messages across multiple channels (Push, SMS,
// Email, InApp) based on message priority and user preferences. In production,
// each channel is a separate microservice (or SaaS integration), and the routing
// layer publishes to a message queue so delivery is async and retryable.
//
// Key interview trade-offs:
//   • Sync delivery vs async queue — async avoids blocking on slow SMS gateways
//   • Priority routing — Critical must go via Push+SMS+Email; Low can be InApp only
//   • Rate limiting per user — prevent notification fatigue
//   • Deduplication — same notification must not be sent twice (idempotency key)
//   • Fan-out at scale — 100M users × 1 notification = large write amplification
// =============================================================================

// ── Enums ─────────────────────────────────────────────────────────────────────

enum NotificationChannel { Push, Sms, Email, InApp }

enum Priority { Critical, High, Normal, Low }

// ── Strategy: channel senders ─────────────────────────────────────────────────

interface IChannelSender
{
    NotificationChannel Channel { get; }

    /// <summary>Send the notification to the user. Returns true on success.</summary>
    bool Send(string userId, string title, string body);
}

sealed class PushSender : IChannelSender
{
    public NotificationChannel Channel => NotificationChannel.Push;
    public bool Send(string userId, string title, string body)
    {
        // TODO: Call APNs (iOS) or FCM (Android) SDK here.
        //       Map userId → deviceToken from a device registry (e.g. DynamoDB table).
        Console.WriteLine($"  [PUSH]  → {userId}: \"{title}\"");
        return true;
    }
}

sealed class SmsSender : IChannelSender
{
    public NotificationChannel Channel => NotificationChannel.Sms;
    public bool Send(string userId, string title, string body)
    {
        // TODO: Call Twilio / AWS SNS SMS API.
        //       Look up phone number from user profile service.
        Console.WriteLine($"  [SMS]   → {userId}: \"{body}\"");
        return true;
    }
}

sealed class EmailSender : IChannelSender
{
    public NotificationChannel Channel => NotificationChannel.Email;
    public bool Send(string userId, string title, string body)
    {
        // TODO: Call SendGrid / SES API with HTML template.
        //       Apply rate limit: max 5 marketing emails/day per user.
        Console.WriteLine($"  [EMAIL] → {userId}: subject=\"{title}\" body=\"{body}\"");
        return true;
    }
}

sealed class InAppSender : IChannelSender
{
    public NotificationChannel Channel => NotificationChannel.InApp;
    public bool Send(string userId, string title, string body)
    {
        // TODO: Insert into notifications table (user_id, title, body, read=false, created_at).
        //       Client polls or receives via WebSocket push.
        Console.WriteLine($"  [INAPP] → {userId}: \"{title}\" (stored, unread)");
        return true;
    }
}

// ── Routing service ───────────────────────────────────────────────────────────

sealed class NotificationService
{
    private readonly Dictionary<NotificationChannel, IChannelSender> _senders;

    // Priority → channels to use (ordered by importance).
    // TODO: Make this configurable per user via a preferences store (e.g. Redis hash).
    private static readonly Dictionary<Priority, IReadOnlyList<NotificationChannel>> _routingTable = new()
    {
        [Priority.Critical] = [NotificationChannel.Push, NotificationChannel.Sms,   NotificationChannel.Email],
        [Priority.High]     = [NotificationChannel.Push, NotificationChannel.Email,  NotificationChannel.InApp],
        [Priority.Normal]   = [NotificationChannel.Push, NotificationChannel.InApp],
        [Priority.Low]      = [NotificationChannel.InApp],
    };

    public NotificationService(IEnumerable<IChannelSender> senders)
    {
        _senders = senders.ToDictionary(s => s.Channel);
    }

    /// <summary>
    /// Route and deliver a notification to all channels appropriate for its priority.
    /// </summary>
    public void Notify(string userId, string title, string body, Priority priority)
    {
        Console.WriteLine($"\n[NOTIFY] user={userId} priority={priority} title=\"{title}\"");

        var channels = _routingTable[priority];

        foreach (var channel in channels)
        {
            if (!_senders.TryGetValue(channel, out var sender))
            {
                Console.WriteLine($"  [WARN]  No sender registered for {channel}");
                continue;
            }

            bool ok = sender.Send(userId, title, body);

            // TODO: Persist delivery receipt (user_id, channel, status, timestamp)
            //       so support can debug "I didn't get my OTP" complaints.
            if (!ok)
                Console.WriteLine($"  [FAIL]  {channel} delivery failed for {userId} — will retry via queue.");
        }
    }
}

// ── Demo ──────────────────────────────────────────────────────────────────────

static class Program
{
    static void Main()
    {
        Console.WriteLine("=== Mini Notification Service Demo ===");

        var service = new NotificationService([
            new PushSender(),
            new SmsSender(),
            new EmailSender(),
            new InAppSender(),
        ]);

        // Critical: security alert — all channels.
        service.Notify("u1001", "Security Alert",       "New login from IP 1.2.3.4",         Priority.Critical);

        // High: order shipped — push + email + in-app.
        service.Notify("u1002", "Your order shipped",   "Tracking: ABC123",                  Priority.High);

        // Normal: like on post — push + in-app only.
        service.Notify("u1003", "Alice liked your post", "Check it out in the app",           Priority.Normal);

        // Low: weekly digest — in-app only.
        service.Notify("u1004", "Weekly Digest",         "Here's what happened this week...", Priority.Low);
    }
}
