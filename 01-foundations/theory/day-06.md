# Day 6 — Database Indexing & Query Optimization

## Key Concepts

### How B-Tree Indexes Work
Most relational DB indexes use B+ trees (all data in leaf nodes).

```
Index on users.email:

         [M]
       /     \
   [D-G]    [N-Z]
   /   \    /   \
[A-C] [D-F] [G-L] [M-P] ...

Leaf nodes: sorted email values → page pointers
```

**B-Tree operations:**
- Search: O(log N)
- Insert/Update/Delete: O(log N) + page rebalancing
- Range scan: O(log N + K) where K = results

### Types of Indexes

| Type | Use Case | Example |
|------|----------|---------|
| **Single-column** | Equality, range on one column | `WHERE email = ?` |
| **Composite** | Multi-column queries | `WHERE (user_id, created_at)` |
| **Covering** | All queried columns in index | `SELECT name FROM users WHERE email = ?` (index has name) |
| **Partial** | Subset of rows | `WHERE active = true` (index only active users) |
| **Expression** | Computed value | `WHERE LOWER(email) = ?` |
| **Full-text** | Text search | `WHERE to_tsvector(body) @@ query` |

### Composite Index Rules
```sql
-- Index: (user_id, status, created_at)

-- USES index:
WHERE user_id = 1
WHERE user_id = 1 AND status = 'active'
WHERE user_id = 1 AND status = 'active' AND created_at > '2024-01-01'

-- DOES NOT use index:
WHERE status = 'active'             -- skips user_id (leftmost)
WHERE created_at > '2024-01-01'     -- skips user_id and status
```

### Query Execution Plan
Use `EXPLAIN ANALYZE` to see how the DB executes a query:
- **Seq Scan**: Full table scan (bad for large tables)
- **Index Scan**: Uses index, fetches heap rows
- **Index Only Scan**: All data in covering index (best)
- **Bitmap Scan**: For range queries — builds bitmap first

### N+1 Query Problem
```csharp
// BAD: N+1 queries
var users = db.Users.ToList();              // 1 query
foreach (var user in users)
{
    var posts = db.Posts.Where(p => p.UserId == user.Id).ToList(); // N queries
}

// GOOD: Eager loading
var users = db.Users.Include(u => u.Posts).ToList(); // 1 query with JOIN
```

### Index Trade-offs
Every index speeds reads but slows writes:
- Write = update data page + update all indexes
- Storage: indexes use disk space (sometimes > the data itself)
- Rule of thumb: max 5-6 indexes per table in write-heavy workloads

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| More indexes | Faster reads | Slower writes, more storage |
| Covering index | Index-only scans | Larger index, write overhead |
| Partial index | Smaller index | Only helps filtered queries |
| Denormalization | No joins | Data redundancy, update complexity |

## Real-World Examples

- **Slack**: Careful composite index design on (team_id, channel_id, created_at) for message pagination
- **GitHub**: Uses partial indexes for soft-deleted records — `WHERE deleted_at IS NULL`
- **Shopify**: Multiple read replicas + query routing for hot product catalog pages

## FAANG Interview Tips

- Always mention `EXPLAIN ANALYZE` — it shows you understand query planning
- Rule of thumb: if a query runs full table scan on > 1M rows, it needs an index
- Mention that OR conditions can prevent index use — rewrite as UNION
- Index cardinality matters: low cardinality (boolean) indexes are often useless

## Practice Questions

1. A query `SELECT * FROM orders WHERE customer_id = 123 AND status = 'pending' ORDER BY created_at DESC` is slow on 100M rows. How do you optimize it?
2. Explain the difference between an index scan and an index-only scan.
3. When would you use a partial index? Give a concrete example.
4. Your write throughput dropped after adding 3 new indexes. How do you analyze this trade-off?
5. Design the optimal index strategy for a messages table: `(id, sender_id, recipient_id, content, created_at)` given the query: fetch 50 messages between two users, newest first.
