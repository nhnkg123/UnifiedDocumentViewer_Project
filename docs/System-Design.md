# Unified Document Viewer - System Design

## 1. Overview

The Unified Document Viewer provides a single API for searching vehicle documents across two dealership systems: Sales and Service.

The implementation is a modular monolith using Clean Architecture. It uses ASP.NET Core for the HTTP API, Entity Framework Core with SQLite for persistence, and separate application, domain, infrastructure, and API projects.

Primary in-scope capabilities are:

- Search-history CRUD
- VIN validation
- Normalized document-source integration design
- Concurrent external API requests
- Partial-failure handling
- Persistent audit and source-attempt records
- Swagger/OpenAPI documentation

## 2. Architecture

```mermaid
flowchart LR
    Client[API Consumer] --> Api[ASP.NET Core API]
    Api --> Controller[Search History Controller]
    Controller --> Service[Application Service]
    Service --> RepoPort[Repository Interface]
    RepoPort --> Repository[EF Core Repository]
    Repository --> DbContext[DocumentViewerDbContext]
    DbContext --> SQLite[(SQLite Database)]

    Api -. future .-> SalesClient[Sales API Client]
    Api -. future .-> ServiceClient[Service API Client]
    SalesClient -. parallel .-> SalesAPI[Mock Sales System API]
    ServiceClient -. parallel .-> ServiceAPI[Mock Service System API]

    Api --> Logs[Structured Logs]
    Api --> Swagger[Swagger/OpenAPI]
```

### Component responsibilities

| Component | Responsibility |
|---|---|
| API | HTTP endpoints, validation problem responses, Swagger, and dependency registration |
| Controller | Maps HTTP requests and status codes; contains no business logic |
| Application service | VIN validation, CRUD orchestration, DTO mapping, and business rules |
| Repository interface | Defines persistence operations independently of EF Core |
| EF repository | Implements asynchronous SQLite persistence and related entity loading |
| DbContext | Configures entities, indexes, and cascade deletion |
| Domain entities | Represent `SearchHistory` and `SourceAttempt` |
| SQLite | Stores search history and source-attempt audit metadata |

## 3. Request flow

1. A client sends a request to `/api/search-history`.
2. The controller validates route IDs and forwards the operation to the application service.
3. The service validates the VIN and required fields.
4. The service calls the repository interface.
5. The EF repository loads or modifies entities through `DocumentViewerDbContext`.
6. SQLite persists or returns the requested data.
7. The service maps entities to response DTOs.
8. The controller returns `200`, `201`, `204`, `400`, or `404` as appropriate.

EF entities are never returned directly by the API.

## 4. Data design

The initial migration creates:

### SearchHistories

| Column | Type | Purpose |
|---|---|---|
| Id | Guid/TEXT | Primary key |
| Vin | TEXT, maximum 17 characters | Validated vehicle identifier |
| SearchedAtUtc | DATETIME/TEXT | Search time |
| CorrelationId | TEXT, maximum 100 characters | Request correlation identifier |
| Outcome | TEXT, maximum 30 characters | Success, partial success, or failure |
| DocumentCount | INTEGER | Number of normalized documents |
| DurationMs | INTEGER | Overall search duration |

### SourceAttempts

| Column | Type | Purpose |
|---|---|---|
| Id | Guid/TEXT | Primary key |
| SearchHistoryId | Guid/TEXT | Foreign key to `SearchHistories` |
| SourceSystem | TEXT, maximum 30 characters | Sales or Service |
| Success | BOOLEAN/INTEGER | Whether the source succeeded |
| HttpStatus | INTEGER, nullable | External HTTP status |
| AttemptCount | INTEGER | Number of requests, including retries |
| DurationMs | INTEGER | Source response duration |
| ErrorCategory | TEXT, nullable | Timeout, HTTP failure, or invalid response |
| Cached | BOOLEAN/INTEGER | Whether the source result came from cache |

The relationship is one `SearchHistory` to many `SourceAttempts`, with cascade deletion.

Indexes support lookup by VIN and search time and lookup of attempts by parent history.

Search audit and source-attempt metadata are retained for operational observability. The current implementation does not store customer PII or external document bodies.

## 5. API design

| Method | Route | Success status |
|---|---|---|
| GET | `/api/search-history` | 200 |
| GET | `/api/search-history/{id}` | 200 |
| POST | `/api/search-history` | 201 |
| PUT | `/api/search-history/{id}` | 204 |
| DELETE | `/api/search-history/{id}` | 204 |

Invalid GUID or VIN values return `400`. Missing records return `404`.

Example create request:

```json
{
  "vin": "1HGCM82633A004352",
  "searchedAtUtc": "2026-12-25T00:00:00Z",
  "correlationId": "search-123",
  "outcome": "PartialSuccess",
  "documentCount": 1,
  "durationMs": 1200,
  "sourceAttempts": [
    {
      "sourceSystem": "SALES",
      "success": true,
      "httpStatus": 200,
      "attemptCount": 1,
      "durationMs": 800,
      "cached": false
    }
  ]
}
```

Clients do not supply child IDs or `SearchHistoryId`. Update operations replace the complete source-attempt collection and assign parent relationships server-side.

## 6. External API integration

The implementation currently uses in-memory mock HTTP handlers behind named `HttpClient`
instances. This keeps the external integration asynchronous and HTTP-shaped while avoiding
network dependencies during development and tests.

The public mock routes are available at:

- `GET /mock/sales/documents/{vin}`
- `GET /mock/service/documents/{vin}`

VIN `33333333333333333` makes both source mocks unavailable. VIN
`22222222222222222` makes the Service mock unavailable. Any other valid VIN returns
documents from both sources.

The application service uses `HttpClientFactory` with:

- Named clients for Sales and Service
- `async/await`
- `Task.WhenAll`
- A shared cancellation token
- Short overall timeout
- One retry for selected transient failures

Both external tasks must be created before awaiting `Task.WhenAll`. This allows the HTTP requests to remain concurrent asynchronous I/O.

Illustrative latency:

| Strategy | Expected latency |
|---|---|
| Sequential | 800 ms + 1,200 ms = 2,000 ms |
| Concurrent | Approximately 1,200 ms |

These values are assumptions, not benchmarks.

## 7. Reliability

- One successful source returns partial results with HTTP 200.
- Both unavailable sources return HTTP 503.
- Invalid VIN or malformed request returns HTTP 400.
- Invalid external responses are converted into source-specific failures.
- Timeouts cancel the affected source request.
- Permanent 4xx responses are not retried.
- Selected transient HTTP failures receive at most one retry.
- Caller cancellation is propagated.
- Database write failures should be logged and should not invalidate already retrieved external results.

Duplicates will be identified by source system plus source document ID. When an external ID is absent, a normalized fingerprint will be derived from document type, title, publication date, and source.

## 8. Observability

The implementation target includes:

- Structured application logs
- Correlation IDs
- Overall search duration
- Per-source duration
- Source success/failure status
- Attempt count
- Cache status
- Database health
- Swagger/OpenAPI

VINs should be masked in high-volume logs if they are considered sensitive. Distributed tracing is a future enhancement.

## 9. Scalability and maintainability

The modular monolith is appropriate for the assessment because it provides clear dependency boundaries without distributed infrastructure.

The design supports additional document sources by:

- Adding a source adapter implementation
- Reusing the normalized domain contract
- Including the source in concurrent orchestration
- Adding source status to the response

For production scale, SQLite can be replaced by PostgreSQL, while the repository interface and application service remain unchanged. Redis or a distributed cache can be added only if cache usage becomes necessary.

## 10. Technology choices

| Technology | Reason |
|---|---|
| .NET 8 / ASP.NET Core | REST API framework aligned with existing C# experience |
| EF Core 8.0.22 | Persistence and migrations |
| SQLite | Zero-server, persistent local database suitable for assessment |
| Swagger | API contract and endpoint verification |
| xUnit | Unit and integration test framework |
| Clean Architecture | Separates API, business, domain, and infrastructure concerns |

## 11. Assumptions

- A VIN must contain exactly 17 uppercase alphanumeric characters.
- VIN characters I, O, and Q are excluded.
- External mock responses contain document metadata, not sensitive document bodies.
- Search records are audit and operational data, not the document source of truth.
- Cache entries, if implemented, are short-lived and clearly identified as stale or cached.
- SQLite is sufficient for demonstration and development.

## 12. Verification status

- Solution build completed successfully.
- EF model has no pending migration changes.
- Unit tests passed.
- SQLite integration tests passed for CRUD, source-attempt loading, replacement, and cascade deletion.
- A live HTTP/Swagger smoke test was not performed.
