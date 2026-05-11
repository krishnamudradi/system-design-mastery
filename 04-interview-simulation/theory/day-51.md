# Day 51 — Mock Design: Distributed File Storage (Dropbox/Google Drive)

> **TLDR**
> Distributed file storage tests chunked upload, content-addressed deduplication, sync protocol design, conflict resolution, and ACL-based sharing — all topics that appear together in interviews for cloud storage, collaboration, and infrastructure roles. The hard part is the sync protocol and conflict resolution; everything else is tractable if you have a clear schema.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers:**

| Question | Answer |
|----------|--------|
| Core operations? | Upload, download, sync across devices, share with others |
| File size limits? | Up to 50 GB per file |
| Scale? | 500M users, 100M DAU, 10M concurrent syncs |
| Deduplication? | Yes — identical files should be stored once |
| Versioning? | Yes — 30 versions retained; trash bin for 30 days |
| Sharing model? | Per-file/folder ACL: view, comment, edit |
| Mobile support? | Yes — delta sync (only changed bytes) is important |
| Conflict resolution? | Last-write-wins for simple files; user-visible conflict copies for documents |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Distributed File Storage                         │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  Upload             │ Chunked, resumable, deduped                    │
│  Download           │ Via CDN for read-heavy content                 │
│  Sync               │ Delta sync across devices                      │
│  Share/ACL          │ Per-resource permissions (view/edit)           │
│  Versioning         │ 30 versions; soft-delete trash 30 days         │
│  Conflict resolution│ Last-write-wins + conflict copy on clash       │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Scale              │ 500M users, 10M concurrent syncs               │
│  Durability         │ 99.999999999% (11 nines) — no file loss        │
│  Availability       │ 99.9% for sync; 99.99% for read/download       │
│  Latency            │ Upload initiation P99 < 500ms                  │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Real-time co-editing, offline-first CRDT       │
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
Client (Desktop/Mobile)
        │
        ├── Chunk files locally (4 MB chunks)
        ├── Compute SHA-256 per chunk
        └── Compute SHA-256 of chunk list (file hash)
        │
        │ HTTPS
        ▼
┌─────────────────┐
│   API Gateway   │ ← Auth, rate limiting
└────────┬────────┘
         │
    ┌────┴─────────────────────────────┐
    ▼                                  ▼
┌──────────────┐              ┌──────────────────┐
│  Metadata    │              │  Upload Service  │
│  Service     │              │                  │
│  (Postgres   │              │  1. Check dedup  │
│  + Redis)    │              │  2. Issue upload │
└────────────  ┘              │     presigned URL│
                              │  3. Notify on    │
                              │     completion   │
                              └────────┬─────────┘
                                       │
                                       ▼
                              ┌──────────────────┐
                              │  Object Store    │ ← S3 / GCS (chunks)
                              │  (chunks stored  │   Key = SHA-256 hash
                              │  by content hash)│
                              └──────────────────┘
                                       │
                                       ▼
                              ┌──────────────────┐
                              │  Sync Service    │ ← Pushes change events
                              │  (WebSocket /    │   to connected clients
                              │   Long-poll)     │
                              └──────────────────┘
                                       │
                                       ▼
                              ┌──────────────────┐
                              │  CDN             │ ← Caches popular files
                              │  (read path)     │   for fast download
                              └──────────────────┘
```

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Storage:
  500M users × 15 GB avg = 7.5 PB total
  Deduplication saves ~30% → effective storage ≈ 5.25 PB
  Growth: 1 PB/month new uploads → S3 multi-region with lifecycle tiering

Upload bandwidth:
  10M concurrent syncs × 1 MB/s avg = 10 TB/s ingress peak
  → Requires multi-region ingress with direct S3 multipart upload (no proxy)

Download bandwidth:
  100M DAU × 100 MB/day avg = 10 PB/day egress
  CDN offloads ~90% → 1 PB/day origin egress

Metadata DB:
  500M users × 10,000 files avg = 5 × 10¹² file records
  Each record ≈ 500 bytes → 2.5 PB just for metadata
  → Postgres with horizontal sharding by user_id; archive old versions to S3

Chunk dedup:
  Total unique chunks: 5.25 PB / 4 MB = ~1.3 billion unique chunks
  Chunk index (SHA-256 → S3 key): 1.3B × 64 bytes = 83 GB → fits in Redis + Postgres
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Chunked Upload with Deduplication

The client splits files into 4 MB chunks and hashes each chunk with SHA-256 before upload.

**Upload protocol:**
```
1. Client computes SHA-256 for each chunk and the file manifest.
2. Client sends POST /upload/init with { file_hash, chunk_hashes[] }
3. Server checks: which chunk_hashes already exist in the chunk store?
4. Server responds: { existing_chunks: [...], upload_urls: [...] }
   (presigned S3 URLs only for NEW chunks)
5. Client uploads only the new chunks directly to S3.
6. Client sends POST /upload/complete with { file_hash, manifest }
7. Server inserts metadata record; updates chunk reference counts.
```

**Why this achieves dedup:**
- Chunks are stored by their SHA-256 hash as the S3 key.
- If chunk already exists (same hash), step 4 returns no URL for that chunk.
- A 10 GB file shared by 1,000 users uses only one copy of each chunk.

```csharp
public async Task<UploadInitResponse> InitiateUploadAsync(
    UploadInitRequest request, Guid userId, CancellationToken ct)
{
    var existingChunks = await _chunkIndex.GetExistingChunksAsync(
        request.ChunkHashes, ct);

    var newChunks = request.ChunkHashes
        .Except(existingChunks)
        .ToList();

    var presignedUrls = await _objectStore.GenerateUploadUrlsAsync(
        newChunks.Select(h => new ChunkUploadSpec
        {
            Key         = h,                             // SHA-256 as key
            ContentType = "application/octet-stream",
            ExpiresIn   = TimeSpan.FromMinutes(30)
        }), ct);

    return new UploadInitResponse
    {
        ExistingChunks = existingChunks,
        UploadUrls     = presignedUrls
    };
}
```

---

#### Deep Dive 2: Sync Protocol (Delta Sync)

The sync service tracks a **vector clock** (or simpler: a monotonically increasing `revision_id`) per file per device.

```
Client state model:
  local_revision:  the last revision the client has seen
  server_revision: the current revision on the server

Sync protocol:
  1. Client polls or receives WebSocket push: "file X updated to revision 42"
  2. Client sends GET /sync?since_revision={local_revision}
  3. Server returns list of changed files + their new chunk hashes
  4. Client computes diff: which chunks does it NOT have locally?
  5. Client downloads only the delta chunks

Delta computation:
  Server-side rsync-like rolling checksum:
  - Old file: [chunk_A, chunk_B, chunk_C]
  - New file: [chunk_A, chunk_B_new, chunk_C]
  - Delta: only chunk_B_new is downloaded (saves 67% bandwidth)
```

---

#### Deep Dive 3: Conflict Resolution

**Last-write-wins (LWW) — for simple files:**
- Whichever device commits its change last wins.
- The losing change is preserved as a conflict copy.
- Suitable for: photos, videos, binary files.

**Conflict copy creation:**
```
If client tries to upload file X at revision 40
But server is already at revision 41 (updated by another device):
  → Server creates "file X (conflict copy from device Y at 2024-01-15 14:32).pdf"
  → User sees two files and must manually reconcile
```

**CRDT (for documents, out of scope but worth mentioning):**
```
"For real-time collaborative documents like Google Docs, CRDT-based
 conflict resolution allows concurrent edits to merge automatically.
 That's out of scope for today but I can discuss the approach if useful."
```

---

#### Deep Dive 4: Metadata DB Schema

```sql
-- Files and versions
CREATE TABLE files (
    file_id      UUID         PRIMARY KEY,
    owner_id     UUID         NOT NULL,        -- shard key
    name         VARCHAR(1024) NOT NULL,
    parent_id    UUID,                         -- folder hierarchy
    is_deleted   BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at   TIMESTAMPTZ,                  -- soft delete for trash
    created_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE TABLE file_versions (
    version_id    UUID         PRIMARY KEY,
    file_id       UUID         NOT NULL REFERENCES files(file_id),
    revision      BIGINT       NOT NULL,
    file_hash     CHAR(64)     NOT NULL,       -- SHA-256 of chunk manifest
    size_bytes    BIGINT       NOT NULL,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    created_by    UUID         NOT NULL,       -- user_id or device_id
    UNIQUE (file_id, revision)
);

CREATE TABLE chunk_index (
    chunk_hash   CHAR(64)     PRIMARY KEY,    -- SHA-256
    storage_key  VARCHAR(512) NOT NULL,       -- S3 object key
    size_bytes   INT          NOT NULL,
    ref_count    INT          NOT NULL DEFAULT 1,  -- dedup reference counting
    created_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

-- ACL
CREATE TABLE permissions (
    resource_id  UUID        NOT NULL,        -- file_id or folder_id
    subject_id   UUID        NOT NULL,        -- user_id or group_id
    permission   VARCHAR(20) NOT NULL,        -- VIEW, COMMENT, EDIT, OWNER
    PRIMARY KEY (resource_id, subject_id)
);
```

---

#### Deep Dive 5: CDN for Downloads

- Files are served from S3 via CloudFront with a signed URL.
- Popular files are cached at the edge; cache TTL = 24h.
- For shared files, the share link contains a signed CDN URL.
- On file update, the CDN cache is invalidated by file_version_id (not file path).

```
Download URL pattern:
  https://cdn.example.com/{file_id}/{version_id}/{filename}

Cache invalidation on update:
  → New version_id → new CDN URL → old URL naturally expires after TTL
  → No explicit purge needed for versioned URLs (immutable content)
```

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | Current | At scale |
|-----------|---------|----------|
| Metadata sharding | Shard by owner_id (user) | Consistent hashing ring; 256 shards |
| Chunk store | S3 multi-region | Cross-region replication + lifecycle to Glacier |
| Sync WebSocket connections | 10M concurrent | Dedicated connection servers (Erlang-style) |
| ACL checks on every read | DB lookup per request | Cache permissions in Redis (5-min TTL) |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Chunked upload | Client-side hash, dedup check, presigned URLs | Chunked upload without dedup | Single-part upload |
| Deduplication | SHA-256 content addressing + ref counting | SHA-256 mentioned | Not addressed |
| Sync protocol | Delta sync, revision ID, only fetch changed chunks | Mentions sync | Full file re-download |
| Conflict resolution | LWW + conflict copy; CRDT acknowledged | One mechanism | Not mentioned |
| Metadata schema | File, version, chunk, ACL tables | File table only | No schema |
| Mobile considerations | Delta sync, bandwidth awareness | Mentioned | Ignored |

---

## Cross-References

- Day 43: RANCS framework — use the full 45-min structure.
- Day 44: Requirements clarification — durability (11 nines) is the key NFR to ask about.
- Day 45: Estimation — storage and bandwidth estimates drive the chunking strategy.
- Day 46: High-level design — the 5-component skeleton maps directly to this architecture.
- Day 48: Trade-off articulation — LWW vs CRDT is the key trade-off here.

---

## Interview Checklist

- [ ] Describe chunked upload with client-side SHA-256 hashing before any architecture.
- [ ] Implement deduplication using content-addressed storage (chunk hash as storage key).
- [ ] Use presigned URLs for direct client-to-object-store upload — never proxy large files.
- [ ] Design delta sync: client sends local_revision, server returns only changed chunks.
- [ ] Explain last-write-wins plus conflict copy creation for the conflict resolution strategy.
- [ ] Include a file_versions table with revision numbers.
- [ ] Describe the ACL permission model (VIEW/EDIT/OWNER per resource).
- [ ] Use CDN with versioned URLs for download caching without explicit purge.
- [ ] Mention soft-delete (trash) with a 30-day retention period.
- [ ] Acknowledge CRDT as the alternative for collaborative documents and scope it out.
