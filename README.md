# HackerNews - Best Stories API

[![CI](https://github.com/waltermillan/HackerNews/actions/workflows/ci.yml/badge.svg)](https://github.com/waltermillan/HackerNews/actions/workflows/ci.yml)

A RESTful API built with **ASP.NET Core 8** that returns the best *n* stories from the
[Hacker News API](https://github.com/HackerNews/API), sorted by score in descending order.

It is designed to **serve a large number of requests without overloading the Hacker News API**:
incoming requests are answered from an in-memory snapshot that a background service refreshes
on a fixed schedule, so the traffic sent to Hacker News does not grow with the traffic this API receives.

---

## 📝 Changelog
- **07/04/2026**: Initial project setup and solution structure (Clean Architecture).
- **08/04/2026**: First implementation: `IMemoryCache` for the story ids, `Task.WhenAll` for the details, xUnit + Moq tests.
- **07/12/2026**: Refactor:
  - Full snapshot of the best stories kept in memory and refreshed by a `BackgroundService` (requests never call Hacker News).
  - Bounded concurrency (`Parallel.ForEachAsync`) for the calls to Hacker News.
  - Stories are sorted **after** loading all of them (`beststories.json` is not strictly ordered by score).
  - Resilience: retries, timeouts and circuit breaker (`Microsoft.Extensions.Http.Resilience`), and fallback to the last known version of a story.
  - Validation of `n` (1-200), `ProblemDetails` errors, `503 + Retry-After` before the first load, `/health` endpoint.
  - Strongly typed, validated configuration (`IOptions<HackerNewsOptions>`).
  - Unit and integration tests (`WebApplicationFactory`) with hand-written fakes.
- **07/12/2026**: CI with GitHub Actions (restore, build and test on every push and pull request to `main`).

---

## ⚙️ How to run

### Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run the API
```bash
git clone https://github.com/waltermillan/HackerNews.git
cd HackerNews
dotnet run --project API --launch-profile http
```

The API listens on `http://localhost:5184` (Swagger UI at `http://localhost:5184/swagger` in Development).

### Try it
```bash
curl http://localhost:5184/api/stories/best/10
curl http://localhost:5184/health
```

You can also use `API/API.http` from Visual Studio / VS Code / Rider.

### Run the tests
```bash
dotnet test
```

---

## 🔌 API

### `GET /api/stories/best/{n}`

Returns the best `n` stories (1 ≤ `n` ≤ 200) in descending order of score.

```json
[
  {
    "title": "A uBlock Origin update was rejected from the Chrome Web Store",
    "uri": "https://github.com/uBlockOrigin/uBlock-issues/issues/745",
    "postedBy": "ismaildonmez",
    "time": "2019-10-12T13:43:01+00:00",
    "score": 1716,
    "commentCount": 572
  }
]
```

| Status | When |
|--------|------|
| `200 OK` | The stories are returned. If fewer than `n` stories exist, all of them are returned. |
| `400 Bad Request` | `n` is outside 1-200 (`ValidationProblemDetails`). |
| `404 Not Found` | `n` is not an integer. |
| `503 Service Unavailable` | The first snapshot could not be loaded yet (e.g. Hacker News unreachable at start-up). Includes a `Retry-After` header. |

### `GET /health`

`Healthy` (200) once the first snapshot is loaded, `Unhealthy` (503) before that. It can be used as a readiness probe.

---

## 🏗️ Architecture

The solution follows **Clean Architecture**: dependencies point inwards, and `Core` does not depend on any framework.

```
HackerNews.sln
├── Core            Domain and application logic (no external dependencies)
│   ├── Entities/Story                 Immutable domain model
│   ├── Interfaces/                    Ports: IHackerNewsClient, IStoryCache, IStoryService
│   ├── Services/StoryService          Use case: "give me the best n stories"
│   └── Exceptions/                    StoriesUnavailableException
├── Infrastructure  Adapters
│   ├── Clients/HackerNewsClient       Typed HttpClient + resilience handler
│   ├── Caching/BestStoriesLoader      Downloads ids + details with bounded concurrency, sorts by score
│   ├── Caching/StoryCacheRefresher    BackgroundService that refreshes the snapshot periodically
│   ├── Caching/InMemoryStoryCache     Lock-free snapshot (atomic reference swap)
│   └── HealthChecks/                  Readiness check
├── API             ASP.NET Core Web API (controller, DTO, error handling, composition root)
└── Tests           Unit + integration tests
```

### How a request is served

```
Client ──► StoriesController ──► StoryService ──► InMemoryStoryCache ──► Take(n)
                                                        ▲
                                     (no call to Hacker News on the request path)
```

### How the snapshot is refreshed

```
StoryCacheRefresher (every RefreshInterval)
   └─► BestStoriesLoader
         ├─► GET beststories.json                          (1 call)
         ├─► GET item/{id}.json × ≤200, max N in parallel  (≤200 calls)
         ├─► sort by score (descending)
         └─► InMemoryStoryCache.Update(snapshot)           (atomic swap)
```

### Key design decisions

| Concern | Decision |
|---------|----------|
| **Not overloading Hacker News** | Requests read only from memory. Outgoing traffic is fixed at about **201 calls per refresh interval** (1 minute by default), whether the API receives 1 or 10,000 requests. The previous version made up to 200 calls *per request*. |
| **Bounded concurrency** | `Parallel.ForEachAsync` with `MaxDegreeOfParallelism` (10 by default) instead of firing 200 requests at once. |
| **Correct ordering** | All ~200 best stories are loaded and sorted before taking `n`, because `beststories.json` is not strictly ordered by score. |
| **Resilience** | Standard resilience handler (retries with backoff and jitter, per-attempt and total timeouts, circuit breaker). If a single story fails, its previous version is kept; if the whole refresh fails, the previous snapshot keeps being served. |
| **No cache stampede** | Only the background service loads data, so concurrent requests can never trigger duplicate loads. |
| **Thread safety** | The snapshot is an immutable array replaced atomically (`Volatile.Read/Write`), so readers never lock. |
| **Start-up** | Requests that arrive before the first load wait up to `InitialLoadTimeout` and then get `503 + Retry-After`. The first load is retried every `InitialRetryDelay`. |
| **HttpClient lifetime** | The typed client is resolved in a new scope on each refresh, so it is never captured by the singleton background service. |

---

## 🔧 Configuration

`API/appsettings.json` (section `HackerNews`). The values are validated on start-up.

| Setting | Default | Description |
|---------|---------|-------------|
| `BaseUrl` | `https://hacker-news.firebaseio.com/v0/` | Hacker News API base URL. |
| `RefreshInterval` | `00:01:00` | How often the snapshot is rebuilt. |
| `InitialRetryDelay` | `00:00:05` | Retry delay while no snapshot has been loaded yet. |
| `InitialLoadTimeout` | `00:00:10` | How long a request waits for the first load before returning 503. |
| `MaxConcurrency` | `10` | Maximum parallel item requests to Hacker News (1-50). |

Any setting can be overridden with environment variables, e.g. `HackerNews__RefreshInterval=00:00:30`.

---

## 🧪 Tests

- **Unit tests** (`Tests/UnitTests`)
  - `HackerNewsClient`: mapping of every field, Unix time → `DateTimeOffset`, stories without `url`, filtering of comments / deleted / dead items and unknown ids.
  - `BestStoriesLoader`: sorting by score, concurrency never above the limit, max 200 items and no duplicates, skip vs. stale fallback for failing items, error when everything fails.
  - `InMemoryStoryCache`: returns the latest snapshot, waits for the first load, times out.
  - `StoryService`: returns the first `n`, validates `n`, throws when no data is available.
- **Integration tests** (`Tests/IntegrationTests`), using `WebApplicationFactory` with a fake Hacker News client:
  - Exact JSON contract (`title`, `uri`, `postedBy`, `time`, `score`, `commentCount`) and ordering.
  - 200 concurrent requests cause **zero** additional calls to Hacker News.
  - `400` for an invalid `n`, `404` for a non-numeric `n`, `503 + Retry-After` when Hacker News is down at start-up, `/health`.

Hand-written fakes are used instead of a mocking library: they are easier to read and do not depend on the order of the HTTP calls.

---

## 📌 Assumptions

- `beststories.json` returns at most 200 ids, so `n` is limited to 1-200. If fewer stories are available, all of them are returned.
- Data up to `RefreshInterval` old (1 minute by default) is acceptable. Hacker News scores change slowly enough for that.
- Only items of type `story` that are not deleted or dead are returned. Stories without a URL (e.g. *Ask HN*) return `"uri": null`.
- `commentCount` is the `descendants` field of the item (total number of comments).
- `time` is returned in ISO 8601 with offset (UTC), as in the example of the assessment.
- The API runs as a single instance, or as a few instances where each one refreshing on its own is acceptable (each instance makes about 201 calls per interval).

---

## 🚀 Enhancements given more time

- **Multiple instances**: refresh in a single worker and share the snapshot through a distributed cache (e.g. Redis), so the load on Hacker News does not grow with the number of instances.
- **Incremental refresh**: use the `updates.json` endpoint, or the Firebase streaming API, to download only the items that changed.
- **HTTP caching**: `ETag` / `Cache-Control` headers (or Output Caching) so clients and proxies can reuse responses.
- **Rate limiting** per client (`Microsoft.AspNetCore.RateLimiting`) to protect this API itself.
- **Observability**: OpenTelemetry traces and metrics (refresh duration, failures, snapshot age), structured logging.
- **Delivery**: Dockerfile, code coverage report in the CI pipeline, API versioning.

---

## 🧰 Tech stack
- .NET 8 / ASP.NET Core Web API
- `IHttpClientFactory` (typed client) + `Microsoft.Extensions.Http.Resilience`
- `BackgroundService`, Options pattern with validation, Health Checks, ProblemDetails
- xUnit, `WebApplicationFactory`
- GitHub Actions (CI)
- Swagger / OpenAPI
