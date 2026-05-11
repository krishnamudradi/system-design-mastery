# Day 39 — Designing Uber / Lyft (Ride-sharing Platform)

> **TLDR**
> A ride-sharing platform solves a real-time, geo-spatial matching problem at scale: connect
> a rider to a nearby available driver in seconds. The dominant technical challenges are:
> handling a write-heavy stream of driver location updates (every 1-5 s from millions of
> drivers), efficient geo-indexing (S2 / Geohash / QuadTree) for spatial proximity queries,
> sub-second trip matching, surge pricing aggregation over geo cells, and real-time driver
> tracking via WebSocket. Each component has distinct storage and latency requirements.

---

## Key Concepts

### High-Level Architecture

```
  Driver App                              Rider App
    │ location update every 1–5s            │ request ride
    ▼                                       ▼
  Location Service                       Ride Request Service
    │                                       │
    ├──► Driver Location Store             ├──► Matching Engine
    │    (Redis Geo / PostGIS)             │    (geo-query + scoring)
    │                                       │
    ├──► Supply Heat-map Aggregator        ├──► Trip DB (Postgres)
         (surge pricing)                    │
                                            ├──► Notification Service
                                            │    (push to matched driver)
                                            │
                                            └──► WebSocket Gateway
                                                 (real-time tracking)
```

### Geo-Indexing: S2 Cells / Geohash / QuadTree

#### Geohash
```
Encode (lat, lng) as a base-32 string. Longer string = smaller cell = higher precision.

Precision table:
  Length  Cell size
  1       ~5000 km × 5000 km
  4       ~40 km   × 20 km
  6       ~1.2 km  × 0.6 km     ← typical ride-share cell
  8       ~38 m    × 19 m

Nearby search:
  Compute geohash of rider position → find all geohash cells adjacent (8 neighbours)
  Query: WHERE geohash LIKE 'dr5ru%'  (prefix query)
  Problem: boundary effects — driver just across a cell boundary ranks as "far"
```

#### S2 Cells (Google)
```
Sphere mapped to 6 cube faces → subdivided recursively into levels 0–30.
Level 12 cell ≈ 3.3 km²; Level 14 ≈ 0.21 km²

Advantages over Geohash:
  - Better area approximation (more square)
  - Hierarchical: S2 cell level 12 contains multiple level 14 children
  - Used by Uber, Google Maps, Lyft
```

#### QuadTree
```
Root = entire map
Each node splits into 4 quadrants recursively until each leaf ≤ MAX_DRIVERS (e.g. 100)

Dynamic tree: insert/remove drivers as they go on/off duty
Query: find leaf cell for (lat, lng) → walk up/expand until K drivers found

In-memory QuadTree: fast, but requires distributed partitioning for global scale
```

**Uber's actual approach (H3 by Uber):** hexagonal grid (H3) at resolution 9 (~0.1 km²).
Hexagons have equal-distance neighbours (unlike rectangles).

### Driver Location Updates (Write-Heavy)

```
Scale: 5 million active drivers × 1 update/4s = 1.25 million writes/s

Each update: { driver_id, lat, lng, heading, speed, timestamp, availability }

Storage options:
  Redis GEOADD (RESP3 geo commands):
    GEOADD drivers:available <lng> <lat> driver:123
    GEORADIUS drivers:available <lng> <lat> 2 km ASC COUNT 20

  PostGIS:
    UPDATE drivers SET location = ST_Point(lng, lat), updated_at = now()
    WHERE driver_id = ?
    Spatial index: GIST on location column
    GEODIST query: ST_DWithin(location, ST_Point(?, ?), 2000) ORDER BY ST_Distance(...)

Trade-off: Redis Geo is 10-100× faster for write throughput; PostGIS has richer query options.
Uber uses Redis Geo for live driver locations; PostGIS for historical trips and analytics.
```

### Trip Matching Algorithm

```
Input: rider (lat, lng), vehicle_type, max_wait_time

Step 1: Geo query
  Find all available drivers within search radius (start: 1 km, expand to 5 km if no results)

Step 2: Score each candidate driver
  score = f(distance, ETA, driver_rating, acceptance_rate, trip_direction_alignment)

Step 3: Offer to top-scored driver
  Set offer TTL = 10 seconds in Redis
  If driver accepts: create trip, lock driver
  If driver declines or timeout: offer to next candidate

Step 4: Optimistic locking
  Driver state machine: AVAILABLE → OFFERED → ACCEPTED → ON_TRIP → AVAILABLE
  Use Redis SET with NX (set-if-not-exists) to prevent double-booking
```

### Surge Pricing — Heat-Map Aggregation

```
Every minute:
  1. Count ride requests per geo cell (H3 resolution 7, ~5 km²) in last 5 minutes
  2. Count available drivers per cell
  3. surge_multiplier = f(demand / supply)
     if demand/supply < 1.2: 1.0x
     if demand/supply < 1.5: 1.5x
     if demand/supply < 2.0: 2.0x
     else: 2.5x (capped)

Implementation:
  Kafka streams → Flink windowed aggregation (5-min tumbling window)
  → Redis hash: surge:{h3_cell} = multiplier
  → Driver app and rider app read surge multiplier on request

Smoothing: Exponential moving average to prevent rapid oscillation
```

### WebSocket for Real-Time Driver Tracking

```
After trip creation:
  Rider WebSocket connection: ws://tracking.uber.com/trip/{trip_id}
  Driver Location Service publishes updates to:
    Redis Pub/Sub channel: trip:{trip_id}:location

  WebSocket Gateway:
    - Subscribes to Redis Pub/Sub for each active trip on this server
    - Pushes updates to rider's WebSocket connection

  Scale: 1M concurrent trips → 1M WebSocket connections
  Use async I/O + horizontal scaling of WebSocket gateway nodes
```

### ETA Engine

```
Inputs:
  - Driver current position
  - Rider pickup position
  - Road network graph (OSM data, updated daily)
  - Real-time traffic feed (HERE, Google Traffic API)

Algorithm:
  Dijkstra / A* on road graph with traffic-weighted edge weights
  Pre-compute: contraction hierarchies for fast shortest path (~10 ms)
  Update edge weights every 5 minutes from traffic data

ETA components:
  1. Driving ETA (driver → pickup)
  2. Total trip ETA (pickup → dropoff)
  Cache: ETA results per (origin_cell, destination_cell) pair with 5-min TTL
```

### Database Choices

| Data | Database | Why |
|---|---|---|
| Live driver locations | Redis Geo | Sub-ms write; GEORADIUS queries |
| Historical trips | PostgreSQL + PostGIS | ACID, spatial queries, reporting |
| Driver / rider profiles | PostgreSQL | Relational, consistent |
| Surge multipliers | Redis Hash | Low latency reads from all services |
| Trip matching state | Redis (NX locks) | Atomic, short-lived offer state |
| Analytics / ML training | Redshift / BigQuery | Columnar, OLAP |

### Payment Flow — Saga Pattern

```
Trip ends
  │
  ▼
Payment Service
  │
  ├── Step 1: Compute fare (trip duration, distance, surge multiplier, tolls)
  ├── Step 2: Charge rider payment method (Stripe / Braintree)
  │     On failure: retry × 3 → send to manual review queue
  ├── Step 3: Deduct platform commission
  ├── Step 4: Credit driver earnings (deferred, batch payout daily)
  └── Step 5: Send receipt email / push notification

Compensating transactions:
  If charge fails after trip ends: mark trip as "unpaid", retry async, block future rides
  If driver payout fails: retry with exponential backoff, alert ops team
```

---

## .NET 8 Code Snippet — Geo Proximity Query with Redis

```csharp
public class DriverLocationService(IDatabase redis)
{
    private const string DriversKey = "drivers:available";

    public async Task UpdateLocationAsync(long driverId, double lat, double lng)
    {
        // GEOADD key lng lat member  (note: Redis takes lng before lat)
        await redis.GeoAddAsync(DriversKey,
            new GeoEntry(lng, lat, driverId.ToString()));
    }

    public async Task<IEnumerable<NearbyDriver>> FindNearbyAsync(
        double lat, double lng, double radiusKm, int maxResults = 20)
    {
        var results = await redis.GeoRadiusAsync(
            DriversKey, lng, lat,
            radiusKm, GeoUnit.Kilometers,
            count: maxResults,
            order: Order.Ascending,
            options: GeoRadiusOptions.WithDistance | GeoRadiusOptions.WithCoordinates);

        return results.Select(r => new NearbyDriver(
            DriverId: long.Parse(r.Member!),
            DistanceKm: r.Distance ?? 0,
            Lat: r.Position!.Value.Latitude,
            Lng: r.Position!.Value.Longitude));
    }
}

public record NearbyDriver(long DriverId, double DistanceKm, double Lat, double Lng);
```

---

## .NET 8 Code Snippet — Optimistic Offer Lock with Redis NX

```csharp
public class TripMatchingService(IDatabase redis)
{
    // Returns true if offer was placed (driver was free)
    public async Task<bool> TryLockDriverForOfferAsync(long driverId, long tripRequestId)
    {
        string lockKey = $"driver:offer:{driverId}";
        // SET key value NX EX 10  — set only if not exists, expire in 10 seconds
        bool acquired = await redis.StringSetAsync(
            lockKey,
            tripRequestId.ToString(),
            expiry: TimeSpan.FromSeconds(10),
            when: When.NotExists);
        return acquired;
    }

    public async Task ReleaseDriverOfferAsync(long driverId)
    {
        await redis.KeyDeleteAsync($"driver:offer:{driverId}");
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Geo index | Geohash (Redis) | S2 / H3 cells | H3 for new systems (equal-distance neighbours); Geohash simpler |
| Live location store | Redis Geo | PostGIS | Redis Geo for write throughput; PostGIS for history |
| Matching | Greedy (nearest driver) | Global optimisation (Hungarian algorithm) | Greedy at low scale; Hungarian for batched airport pickup |
| Surge pricing update | Every request | Every 60s aggregation | Every 60s; per-request is too expensive |
| WebSocket | Per-trip connection | Polling every 3s | WebSocket; polling too battery/bandwidth intensive |
| ETA algorithm | Dijkstra only | Contraction hierarchies | CH; orders of magnitude faster on large graphs |

---

## Interview Checklist

- [ ] Describe geo-indexing options: Geohash, S2, H3 — trade-offs and why H3 is preferred
- [ ] Explain the write-heavy driver location update problem (1.25M writes/s) and Redis Geo solution
- [ ] Walk through the matching algorithm: geo-query → scoring → optimistic offer lock
- [ ] Explain driver state machine: AVAILABLE → OFFERED → ACCEPTED → ON_TRIP
- [ ] Describe surge pricing: demand/supply ratio per H3 cell, Flink aggregation, Redis storage
- [ ] Explain WebSocket real-time tracking with Redis Pub/Sub fan-out
- [ ] Describe ETA engine: road graph, contraction hierarchies, traffic-weighted edges
- [ ] Cover database choices: Redis for live state, PostGIS for history, PostgreSQL for profiles
- [ ] Explain the payment saga pattern with compensating transactions
- [ ] Address double-booking prevention: Redis SET NX for atomic offer locks
- [ ] Mention location update heartbeat TTL: driver marked unavailable if no update in 30s
- [ ] Estimate scale: Uber peak ~8M trips/day, ~5M active drivers globally

---

## Cross-References

- **Day 31** — Kafka + Flink for surge pricing aggregation (windowed stream processing)
- **Day 32** — Consistent hashing for sharding driver location data by geo region
- **Day 34** — Saga pattern for payment flow; Circuit Breaker for payment provider calls
- **Day 38** — WebSocket gateway fan-out is identical pattern to Twitter SSE architecture
- **Day 40** — Push notifications to driver app (APNs/FCM) same as WhatsApp delivery
