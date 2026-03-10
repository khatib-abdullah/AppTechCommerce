# Solution Checklist

---

## Product CRUD

Standard REST API over a clean domain model (`Product` aggregate with `Name`, `Description`, `Price`, `StockQuantity`). Domain rules (validation, uniqueness) live in a dedicated domain service — not in the controller or the database — keeping the invariants testable and portable.

---

## Bulk CSV Import — 1 GB without OOM

The file is never loaded into memory. A `StreamReader` reads one line at a time (O(1) memory), batches 500 rows, and inserts them in parallel across 4 workers. Each batch commits independently, so a corrupt row at row 900,000 does not roll back the preceding 899,999 successful inserts.

The upload is decoupled from processing: the file is staged to **MinIO** (S3-compatible object storage), a **Hangfire** job is enqueued, and the HTTP response returns immediately with a job ID. Processing happens entirely off the request thread, survives API restarts, and is visible in the Hangfire dashboard.

Real-time progress is pushed to the client over **SignalR** when the job completes.

---

## Autocomplete — sub-100 ms at scale

Three layers, each removing load from the next:

1. **Rate limiter** — 20 requests / 10 s per IP blocks abusive traffic before it reaches application code.
2. **Two-level cache** — results are served from an in-process `IMemoryCache` (5 s TTL) first, then a distributed cache (30 s TTL). Under steady read load the database is hit at most once per 30-second window per unique prefix.
3. **PostgreSQL GIN trigram index** — when the cache is cold, the query uses a GIN index on `Product.Name` (O(log n)) instead of a sequential table scan. A distributed lock on cache misses prevents a thundering herd from hitting the database simultaneously.

Minimum 3 characters is enforced before any of the above runs.

---

## Inventory Integrity — zero oversell guarantee

The stock decrement uses a **conditional UPDATE** — a single atomic SQL statement:

```sql
UPDATE Products SET StockQuantity = StockQuantity - @qty
WHERE Id = @id AND StockQuantity >= @qty
```

If stock runs out between the pre-check and the write (the classic race condition), the `WHERE` clause returns 0 rows. The application detects this, throws, and the transaction rolls back — no stock is lost, no order is created.

All products in a single order are updated in **ascending ID order** inside one database transaction, which is the standard technique for preventing deadlocks between concurrent orders that share products.

A database-level `CHECK (StockQuantity >= 0)` is the last line of defence.

This approach is chosen over optimistic concurrency (row versions + retry loops) because retries under high contention cause thundering-herd behaviour — the conditional UPDATE resolves the race in a single round trip.

---

## Order Lifecycle

Orders follow a strict state machine enforced in the domain layer:

```
Pending → Processing → Completed
Pending → Cancelled
Processing → Cancelled
```

Invalid transitions throw typed exceptions before any write reaches the database. Every transition is recorded in an audit table (`OrderStatusHistories`) with timestamps, giving operations full visibility into every order's history.

---

## Automatic Order Expiry

A background worker runs every 5 minutes (configurable). It finds `Pending` orders older than 30 minutes (configurable), cancels them, and restores their reserved stock — using the same atomic `UPDATE` pattern as order creation, in reverse. Both thresholds are hot-configurable without a restart.

---

## Docker Compose — single command

Infrastructure (PostgreSQL, MinIO) and the application run in separate Compose files. The migrator runs automatically on first start. One command brings up the full stack:

```bash
docker compose -f docker-compose.infra.yml up -d
docker compose up --build
```

---

## What Would Change at Production Scale

| Area | Current | At scale |
|---|---|---|
| **Autocomplete cache** | In-process + distributed cache | Redis Sorted Sets or Elasticsearch for distributed, ranked results |
| **CSV import** | File arrives via HTTP upload, processed by a Hangfire background job | Accept a pre-signed S3 URL instead — client uploads directly to object storage, bypassing the API entirely. A storage event triggers a message queue worker (SQS / Service Bus) for reliable at-least-once processing. |
| **Inventory** | Conditional DB UPDATE (atomic, lock-free, correct for a monolith) | Split into an Inventory service. Stock reservation becomes a step in a **Saga**: reserve → payment → confirm. If any step fails, a compensation step restores stock. Guarantees consistency across service boundaries without a distributed lock. |
| **Background jobs** | Hangfire with PostgreSQL storage (at-least-once delivery) | Upgrade to exactly-once semantics via an idempotency key per job. Use Temporal or Azure Durable Functions for workflows that must not run twice (e.g. stock restoration) even if the worker crashes mid-execution. |
| **Read scaling** | Single DB | Read replica for product listing and order history; separate read model (CQRS) for order history queries as the table grows — projections served without touching the write DB. |
| **Rate limiting** | Applied only to the autocomplete endpoint | Extend to all write endpoints — especially order creation — to prevent basket-stuffing during flash sales. Apply per-user limits in addition to per-IP. |
| **Observability** | Serilog structured logs to file | OpenTelemetry distributed tracing (Jaeger / Datadog), Prometheus metrics, Grafana dashboards for SLO monitoring, centralised log aggregation (Loki / Datadog). |
