# Phase 3 — Design-Heavy Builds

Three .NET 8 projects for the design-heavy phase.

| Build | Project | Concepts | Source |
|-------|---------|----------|--------|
| 11 | WebSocketChatServer | Real-time messaging, rooms, fan-out, history | `src/WebSocketChatServer/` |
| 12 | DelayedJobQueue | Priority scheduling, retry, dead-letter queue | `src/DelayedJobQueue/` |
| 13 | MiniNotificationService | Multi-channel delivery, priority routing, retry | `src/MiniNotificationService/` |

## How to Run

```bash
cd src/
dotnet run --project WebSocketChatServer/
dotnet run --project DelayedJobQueue/
dotnet run --project MiniNotificationService/
```

## Learning Objectives

After Phase 3 builds, you should be able to:
- [ ] Explain how chat systems manage room membership, message fan-out, and history retrieval
- [ ] Describe how a priority job queue handles scheduling, retry, and dead-lettering
- [ ] Design a multi-channel notification system with priority-based routing
