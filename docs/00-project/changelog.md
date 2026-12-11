# Changelog

All notable changes to this project are documented in this file, newest first.

---

## 2026-12-11 — Phases 1–4 Completion, Frontend Pages & Security Hardening

### Added

- **Backend Phases 1–4:** Implemented `UserController`, `RoleController`, `PermissionController`, `AccountController`, `AssetController`, `OrderController`, `TransactionController`, and `DashboardController` with full Application handlers, EF Core migrations (`InitialCreate`, `AddRbacTables`), `EfUnitOfWork`, `AuditingSaveChangesInterceptor`, and `ConflictException` / `ConcurrencyConflictException` mappings in `GlobalExceptionMiddleware`.
- **Integration Tests:** Implemented `FinancialPlatform.IntegrationTests` with `PostgresApiFixture` (`WebApplicationFactory<Program>` + Testcontainers PostgreSQL 16), covering Auth, RBAC/User, Trading E2E, and Persistence Guarantees.
- **Frontend:** Implemented `/dashboard`, `/portfolios`, `/trading`, and `/transactions` pages along with `AppNav` and `RequireAuth` components.

### Security

- **Hardening:** Bound `docker-compose.yml` PostgreSQL (`5432`) and Redis (`6379`) ports to `127.0.0.1`, enforced `Jwt:Key` validation (minimum 32 bytes; rejects `DevOnly-` outside Development), and gated demo user seeding in `SeedData.SeedAsync` to `Development`.

---

## 2026-12-11 — Phase 5: Performance & Caching

### Added

- **Caching Abstractions (`FinancialPlatform.Application`):** `IMarketDataCache`, `IPortfolioSummaryCache`, `NullMarketDataCache`, `NullPortfolioSummaryCache`, and fail-open `SafeCache` helper.
- **Infrastructure Cache Stores (`FinancialPlatform.Infrastructure`):** `CacheOptions`, `ICacheStore`, `NullCacheStore`, `MemoryCacheStore` (fallback when `ConnectionStrings:Redis` is unset), zero-dependency RESP2 TCP `RedisCacheStore` (with connect/operation timeouts and fail-open circuit breaker), `MarketDataCache`, and `PortfolioSummaryCache` using O(1) version-key invalidation.
- **Docker & Config:** Added `redis:7-alpine` service to `docker-compose.yml` and `Caching` configuration section to `appsettings.json` / `appsettings.Development.json`.
- **Tests & Benchmarks:** Added `CachingTests` (unit tests), `RedisCachingIntegrationTests` (real PostgreSQL 16 + Redis 7-alpine Testcontainers, including unavailable/mid-flight outage failover), and `PerformanceBenchmarkIntegrationTests`.

### Changed

- **Query Optimizations:** Added `.AsNoTracking()` to read-only repository queries (`AssetRepository`, `PortfolioRepository`, `PositionRepository`, `OrderRepository`, `ExecutionRepository`, `TransactionRepository`, `AuditLogRepository`) and eliminated redundant `GetByIdsAsync` asset lookups in `ListOrdersQueryHandler` and `ListTransactionsQueryHandler` when filtering by `Symbol`.
- **Cache-Aside & Invalidation:** Wired cache-aside reads in `GetAssetBySymbolQueryHandler`, `ListAssetsQueryHandler`, `ListPortfoliosQueryHandler`, `GetPortfolioDetailQueryHandler`, `GetPortfolioPerformanceQueryHandler`, and `GetInvestorDashboardQueryHandler`; wired post-commit invalidation in asset, portfolio, and order write handlers while keeping all write/trading paths strictly authoritative on PostgreSQL.

---

## 2026-11-01 — Complete project, domain, API, security, testing, infrastructure, operations, and UI documentation

### Added

- Project roadmap in `docs/00-project/roadmap.md` detailing Phases 1–7 and current implementation status across layers.
- Architecture Decision Records in `docs/03-architecture/decisions/`: `ADR-001.md` (Modular Monolith & Clean Architecture), `ADR-002.md` (PostgreSQL with EF Core & InMemory Fallback), and `ADR-003.md` (Stateless JWT Bearer with Stateful Refresh Token Rotation).
- Complete REST API endpoint specifications in `docs/05-api/`: `account.md`, `asset.md`, `order.md`, `transaction.md`, `dashboard.md`, `user.md`, `role.md`, `permission.md`, and updated module tables in `api-design.md`.
- Security specifications in `docs/06-security/authentication.md` and `docs/06-security/authorization.md`.
- Testing strategy and per-module test scenarios in `docs/07-testing/testing-strategy.md`.
- Infrastructure and local setup guides in `docs/08-infrastructure/local-development.md`, `docker.md`, and `deployment.md`.
- Operations and runbook documentation in `docs/09-operations/logging.md`, `monitoring.md`, and `troubleshooting.md`.
- Frontend screen design specifications in `docs/10-frontend/`: `dashboard.md`, `portfolios.md`, `trading.md`, `transactions.md`, and updated `pages.md`.

### Changed

- Enriched `docs/02-domain/domain-model.md` and `docs/02-domain/business-rules.md` with exact domain entity contracts, weighted-average position arithmetic, realized/unrealized/total P/L formulas, and simulated `MARKET` vs. `LIMIT` order execution rules.

---

## 2026-08-29 — Portfolio & Trading domain entities

### Added

- Domain entities for the planned modules in `src/FinancialPlatform.Domain/Entities/`:
  - **Portfolio module:** `Portfolio` (rename/activate/disable), `Asset` (symbol normalized uppercase on write, price refresh, activate/deactivate), `Position` (weighted-average buy arithmetic, long-only sell with `Quantity >= sold`, realized PnL accumulation, closed-position reset).
  - **Trading module:** `Order` (full state machine `PENDING → PROCESSING → FILLED`, `PENDING/PROCESSING → REJECTED`, `PENDING → CANCELLED`, overfill guard `FilledQuantity <= Quantity`, market/limit contract), `Execution` (immutable, insert-only), `Transaction` (immutable financial snapshot with `GrossAmount` computed at creation).
  - **Identity / cross-cutting:** `Role`, `UserRole` (not a `BaseEntity` — composite key `(UserId, RoleId)` per physical spec), `AuditLog` (not a `BaseEntity` — `long` identity id, append-only factory).
- Enums in `src/FinancialPlatform.Domain/Enums/`: `PortfolioStatus`, `AssetType`, `AssetStatus`, `OrderSide`, `OrderType`, `OrderStatus` (stored as text in the eventual schema).
- Unit tests in `tests/FinancialPlatform.UnitTests/Domain/Entities/` covering creation validation, the order state machine (legal + illegal transitions), position arithmetic, portfolio/asset state transitions, symbol normalization, and snapshot entities — 138 new tests, full suite 175/175 green.

### Notes / scope

- Persistence (EF entity configurations, xmin concurrency tokens, migrations), repositories, handlers, controllers, and API endpoints for these modules are **not** part of this change — the DB model (`docs/04-database`) still marks those tables as Planned.
- `UserRole` deliberately does **not** extend `BaseEntity` (physical composite key; no `Id`/audit columns). `AuditLog` deliberately does **not** extend `BaseEntity` (`bigint` identity PK, no GUID).
- Design decision recorded from review: `Order.Fill` currently accepts a partial executed quantity and still marks the order `FILLED`; the MVP is strictly one full-fill execution per order — revisit when partial fills are introduced.