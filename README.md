# AppTech Commerce — High-Throughput E-Commerce API

A production-oriented e-commerce backend built on **.NET 10**, **ABP Framework 10.1**, and **PostgreSQL 16**, designed to stay consistent and responsive under flash-sale concurrency spikes.

---

## Features

| Area | What's implemented |
|---|---|
| **Product CRUD** | Create, read, update, delete with paginated listing |
| **Bulk CSV Import** | Stream-based upload (1 GB+), batched inserts, real-time progress via SignalR |
| **Autocomplete Search** | GIN trigram index + IMemoryCache (30 s TTL), min 3 chars, ≤ 20 results |
| **Order Fulfilment** | Multi-item orders with atomic stock reservation |
| **Inventory Integrity** | Conditional UPDATE prevents oversell without optimistic-concurrency retries |
| **Order Lifecycle** | `Pending → Processing → Completed / Cancelled` with explicit cancel endpoint |
| **Order Expiry** | Background service auto-cancels stale Pending orders and restores stock |
| **Blob Storage** | MinIO (S3-compatible) for CSV file staging |
| **Observability** | Serilog structured logging to console and rolling file |
| **API Docs** | Swagger UI at `/swagger` |

---

## Running the Application

### Option 1 — Docker Compose (recommended)

**Prerequisites:** Docker Desktop (or Docker Engine + Compose plugin)

Infrastructure (PostgreSQL + MinIO) and the application are split into separate Compose files.

```bash
git clone <repo-url>
cd AppTechCommerce

# 1. Start infrastructure
docker compose -f docker-compose.infra.yml up -d

# 2. Build and start the application (migrator runs automatically on first start)
docker compose up --build
```

| Service | URL |
|---|---|
| API + Swagger | http://localhost:44347/swagger |
| Angular UI | http://localhost:4200 |
| MinIO console | http://localhost:9001 (user: `minioadmin` / pass: `minioadmin`) |
| PostgreSQL | `localhost:5433` (user: `postgres` / pass: `12345678`) |

To stop the application:

```bash
docker compose down
```

To stop infrastructure (and optionally wipe volumes):

```bash
docker compose -f docker-compose.infra.yml down        # keep data
docker compose -f docker-compose.infra.yml down -v     # wipe data
```

---

### Option 2 — Local Development

**Prerequisites:** .NET 10 SDK, PostgreSQL 16, Node 18+

1. **Start infrastructure** (PostgreSQL + MinIO):

   ```bash
   docker compose -f docker-compose.infra.yml up -d
   ```

2. **Apply migrations:**

   ```bash
   cd src/AppTechCommerce.DbMigrator
   dotnet run
   ```

3. **Start the API:**

   ```bash
   cd src/AppTechCommerce.HttpApi.Host
   dotnet run
   ```

   Swagger UI is available at https://localhost:44347/swagger.

4. **(Optional) Start the Angular UI:**

   ```bash
   cd angular
   npm install
   npx ng serve
   ```

---

## API Reference

### Products

| Method | Path | Description |
|---|---|---|
| `GET` | `/api/app/products` | Paginated product list |
| `GET` | `/api/app/products/{id}` | Get product by ID |
| `POST` | `/api/app/products` | Create product |
| `PUT` | `/api/app/products/{id}` | Update product |
| `DELETE` | `/api/app/products/{id}` | Delete product |
| `GET` | `/api/app/products/autocomplete?q={term}` | Autocomplete (≥ 3 chars) |
| `POST` | `/api/app/products/import-csv` | Stream-upload CSV (`multipart/form-data`) |
| `GET` | `/api/app/products/import-jobs/{jobId}` | Poll import job status |

**CSV format** (header row required):

```
Name,Description,Price,StockQuantity
Widget A,A great widget,9.99,100
```

Import progress is streamed in real time over SignalR at `/signalr-hubs/product-import`.

### Orders

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/app/orders` | Place an order |
| `GET` | `/api/app/orders/{id}` | Get order with line items |
| `GET` | `/api/app/orders` | Paginated order list |
| `POST` | `/api/app/orders/{id}/cancel` | Cancel an order |

**Order request body:**

```json
{
  "items": [
    { "productId": "<guid>", "quantity": 2 }
  ]
}
```

---

## Concurrency Strategy

### The problem

Under flash-sale load, multiple requests can read the same `StockQuantity` value simultaneously, each passing the "stock available" check, and then all decrement — resulting in negative stock (oversell).

### The solution — atomic conditional UPDATE

Instead of a read-then-write pattern, stock is decremented with a **single conditional SQL statement** per product:

```sql
UPDATE "AppProducts"
SET    "StockQuantity" = "StockQuantity" - @qty
WHERE  "Id" = @id
  AND  "StockQuantity" >= @qty
```

- If stock is insufficient the `WHERE` clause is not satisfied → **0 rows affected**.
- The application checks the affected-row count; 0 rows → `InsufficientStockException` → transaction rollback.
- All product updates for a single order run inside a **single EF Core Unit of Work** (one DB transaction).
- Products are always processed in **ascending `Id` order** to prevent deadlocks between concurrent transactions.
- A `CHECK (StockQuantity >= 0)` constraint on the column is the last line of defence.

```
BeginTransaction
  for each item (ordered by ProductId ASC):
    UPDATE products SET stock = stock - qty WHERE id = ? AND stock >= qty
    if affected == 0 → throw InsufficientStockException → Rollback
  INSERT Order + OrderItems
Commit
```

This approach is **lock-free** at the application level and resolves the race in a single database round trip, with no need for optimistic-concurrency retry loops (which cause thundering-herd behaviour under high contention).

---

## Next Steps for Production at Scale

| Area | Change |
|---|---|
| **Autocomplete** | Replace `IMemoryCache` with Redis Sorted Sets (`ZRANGEBYLEX`) or a dedicated search engine (Elasticsearch / Typesense) for distributed caching and richer relevance ranking |
| **CSV Import** | Accept a file URL or pre-signed S3 upload; decouple processing into a message queue worker (RabbitMQ / Azure Service Bus) with reliable at-least-once delivery; return a job ID for polling or push progress via Server-Sent Events |
| **Inventory** | Move hot-path stock operations to Redis atomic `DECR` with Lua scripts for sub-millisecond, lock-free reservations; use PostgreSQL as the source of truth with periodic sync |
| **Background Jobs** | Replace Hangfire with a distributed scheduler (e.g. Azure Durable Functions) to guarantee exactly-once execution across API replicas in a multi-node deployment |
| **Read Scaling** | Add a PostgreSQL read replica for product listing and order history; cache frequently-read product pages with Redis |
| **CQRS** | Separate read and write models for orders; event-sourced projections can serve queries without touching the write DB |
| **Auth** | Replace the development OpenIddict self-signed certificate with a proper identity provider (Azure AD B2C, Auth0, Keycloak) |
| **Rate Limiting** | Apply per-IP and per-user rate limits on order creation to prevent basket-stuffing during flash sales |
| **Observability** | Add OpenTelemetry distributed tracing (Jaeger / Datadog); export Prometheus metrics for SLO dashboards; ship logs to a centralised sink (Loki / Datadog) |
| **Database** | Partition the `AppOrders` table by `CreationTime` for efficient historical queries; archive completed orders to cold storage |
| **Multi-region** | Deploy behind a global load balancer (Cloudflare / Azure Front Door) with region-local read replicas and a primary write region |

---

## Project Structure

```
AppTechCommerce/
├── src/
│   ├── AppTechCommerce.Domain.Shared          # Enums, constants, error codes
│   ├── AppTechCommerce.Domain                 # Aggregate roots, domain services
│   ├── AppTechCommerce.Application.Contracts  # DTOs, IAppService interfaces
│   ├── AppTechCommerce.Application            # Application services, background jobs
│   ├── AppTechCommerce.EntityFrameworkCore    # DbContext, EF configs, migrations
│   ├── AppTechCommerce.HttpApi                # Custom controllers (CSV upload, cancel)
│   ├── AppTechCommerce.HttpApi.Host           # Startup host, DI wiring
│   └── AppTechCommerce.DbMigrator            # Database migration runner
├── test/
│   ├── AppTechCommerce.Application.Tests
│   ├── AppTechCommerce.Domain.Tests
│   └── AppTechCommerce.EntityFrameworkCore.Tests
├── angular/                                   # Angular UI
├── docker/                                    # Nginx config, Grafana provisioning (unused)
└── docker-compose.yml
```

---

## Technology Choices

| Concern | Choice | Reason |
|---|---|---|
| Framework | .NET 10 / ASP.NET Core | Latest LTS |
| Architecture | ABP Framework 10.1 (layered DDD) | Clean separation of concerns, built-in CRUD, UoW, audit logging |
| Database | PostgreSQL 16 | Row-level locking, `pg_trgm` GIN indexes, JSON columns |
| ORM | EF Core 10 (Npgsql) | First-class PostgreSQL support |
| Caching | `IMemoryCache` | Zero-infrastructure; interface is swappable to `IDistributedCache` / Redis |
| Background jobs | Hangfire (PostgreSQL storage) | Persistent job queue; order-expiry runs reliably across restarts |
| CSV parsing | `StreamReader` + line-by-line batching | No external library; O(1) memory for any file size |
| Blob storage | MinIO (S3-compatible) | Self-hosted; identical SDK to AWS S3 |
| Real-time | ASP.NET Core SignalR | CSV import progress push to clients |
| Observability | Serilog (console + rolling file) | Structured logs; sink-swappable to any provider |
| Containerisation | Docker + Docker Compose | Single-command local setup |
| API docs | Swagger / OpenAPI (ABP Swashbuckle) | Auto-generated |
