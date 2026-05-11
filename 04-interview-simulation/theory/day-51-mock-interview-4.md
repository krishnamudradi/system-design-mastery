# Day 51 — Mock Interview 4: Design a Distributed File Storage (Dropbox/Google Drive)

## Key Concepts
- Chunked upload with deduplication (content-addressable storage, SHA-256)
- Sync protocol: detect delta, upload only changed chunks
- Conflict resolution (last-write-wins vs CRDT-based merge)
- Versioning and trash/restore
- Sharing and access control (ACL)

## Architecture Notes
```
Client App → API GW → [Metadata Service (Postgres)]
                    → [Upload Service]  → Chunk Store (S3)
                    → [Sync Service]    → Change Queue (Kafka)
                    → [Share Service]   → ACL DB
                                   ↓
                             CDN (downloads)
                             Notification (WebSocket — file changed)
```
- Chunking: split file into 4MB blocks, hash each (SHA-256), upload only new chunks
- Dedup: chunk_hash → S3 key mapping; if hash exists, skip upload (reference count++)
- Sync: client maintains local manifest (path → chunk_list → version); on change, diff against server manifest

## Trade-offs

| Approach A — Last-write-wins conflict resolution | Approach B — Fork + user-resolves |
|---|---|
| Simple, automatic | Preserves both versions |
| Data loss risk on concurrent edit | Familiar to users (Google Docs conflict copy) |
| Fine for binary files | Required for text/code files |
| Prefer for media files | Prefer for documents |

## RANCS Walkthrough
- **R** — Upload/download files, sync across devices, share with others, version history
- **A** — Client → Metadata Svc + Upload Svc + Sync Svc + Share Svc; S3 for chunks; CDN for delivery
- **N** — 500M users, 2 uploads/day, avg 5MB → 5 PB/day storage; 12K uploads/sec
- **C** — Metadata DB, Chunk Store (S3), Sync Queue (Kafka), ACL DB, CDN, Notification
- **S** — Shard metadata by user_id; S3 scales natively; Kafka partition by user_id

## Mistakes to Avoid
- Uploading entire file on every change (no chunking)
- No deduplication → massive storage cost
- Ignoring mobile clients (bandwidth-constrained, background sync)
- No versioning strategy → can't restore deleted files
- ACL as an afterthought → sharing is a core feature

## Reflection
> The key insight: "Don't upload files, upload chunks." This single decision drives deduplication, delta sync, and resumable uploads. Lead with it in the interview.
