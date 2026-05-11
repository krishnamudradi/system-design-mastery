# Phase 1 — Foundation Builds

Five .NET 8 projects that implement core system design concepts from code.

| Build | Project | Concepts | Source |
|-------|---------|----------|--------|
| 1 | BTreeIndexSimulator | B-Tree structure, range queries, index internals | `src/BTreeIndexSimulator/` |
| 2 | RoundRobinLoadBalancer | Load balancing algorithms, health checks, thread safety | `src/RoundRobinLoadBalancer/` |
| 3 | LRUCache | Cache eviction, LRU strategy, O(1) operations | `src/LRUCache/` |
| 4 | ConsistentHashingRing | Consistent hashing, virtual nodes, minimal redistribution | `src/ConsistentHashingRing/` |
| 5 | MiniKeyValueStore | WAL, MemTable, SSTable — storage engine internals | `src/MiniKeyValueStore/` |

## How to Run

```bash
cd src/
dotnet build SystemDesignMastery.sln
dotnet run --project BTreeIndexSimulator/
dotnet run --project RoundRobinLoadBalancer/
dotnet run --project LRUCache/
dotnet run --project ConsistentHashingRing/
dotnet run --project MiniKeyValueStore/
```

## Learning Objectives

After completing Phase 1 builds, you should be able to:
- [ ] Explain how a B-Tree index enables O(log N) lookups and range scans
- [ ] Implement and explain multiple load balancing algorithms
- [ ] Describe LRU cache eviction using a doubly-linked list + hash map
- [ ] Explain why consistent hashing minimizes key movement when nodes change
- [ ] Walk through a write to a storage engine: WAL → MemTable → SSTable flush
