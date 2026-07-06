# Plan Management System - Interview Preparation Guide

A complete walkthrough of how to run, demo, and defend this solution in a technical interview.

---

## Part 1: How to Run the Solution

### Prerequisites
- **.NET 9 SDK** (project pins `9.0.201` via `global.json`)
- Verify: `dotnet --version` should print `9.0.x`

### Step 1: Build
```powershell
cd C:\Users\ramku\source\repos\PlanManagementSystem
dotnet build
```
Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`

### Step 2: Run all tests
```powershell
dotnet test
```
Expected output (3 test assemblies):
```
Passed!  - Failed: 0, Passed: 92 ... Domain.Tests
Passed!  - Failed: 0, Passed: 20 ... Application.Tests
Passed!  - Failed: 0, Passed: 14 ... IntegrationTests
```

### Step 3: Run the API
```powershell
dotnet run --project src/PlanManagementSystem.Api
```
- Listens on `http://localhost:5000`
- GraphQL endpoint: `http://localhost:5000/graphql`
- Health endpoint: `http://localhost:5000/health`
- A `plans.db` SQLite file is created next to the binary on first run

### Step 4: Open Banana Cake Pop (built-in GraphQL IDE)
Open `http://localhost:5000/graphql` in a browser. You get:
- Schema explorer
- Query/mutation/subscription playground
- SDL download: append `?sdl` → `http://localhost:5000/graphql?sdl`

### Step 5: Demo script (copy/paste into the IDE)

**a) Create a plan**
```graphql
mutation {
  createPlan(input: { name: "Sprint 42" }) {
    plan { id name createdAt }
  }
}
```
Copy the returned `id`.

**b) Add three steps**
```graphql
mutation AddDesign {
  addStep(input: {
    planId: "<paste-plan-id>",
    name: "Design",
    estimatedTime: "1h 30m"
  }) {
    step { id name order estimatedTime { totalMinutes display } }
  }
}

mutation AddBuild {
  addStep(input: {
    planId: "<paste-plan-id>",
    name: "Build",
    estimatedTime: "45m"
  }) { step { id order } }
}

mutation AddDeploy {
  addStep(input: {
    planId: "<paste-plan-id>",
    name: "Deploy",
    estimatedTime: "20m"
  }) { step { id order } }
}
```

**c) Reorder a step (move Deploy to top)**
```graphql
mutation {
  reorderStep(input: {
    planId: "<paste-plan-id>",
    stepId: "<deploy-step-id>",
    newOrder: 1
  }) {
    plan { steps { name order } }
  }
}
```

**d) Update estimated time**
```graphql
mutation {
  updateStepEstimatedTime(input: {
    planId: "<paste-plan-id>",
    stepId: "<some-step-id>",
    estimatedTime: "2h"
  }) {
    step { estimatedTime { display } }
  }
}
```

**e) Query all plans**
```graphql
query {
  plans {
    id name
    steps { name order estimatedTime { display } }
  }
}
```

**f) Demonstrate domain validation (returns GraphQL error)**
```graphql
mutation {
  addStep(input: {
    planId: "<paste-plan-id>",
    name: "Bad step",
    estimatedTime: "abc"
  }) { step { id } }
}
```
Expected response:
```json
{
  "errors": [{
    "message": "Estimated time 'abc' is not a recognized duration. Accepted forms: '45m', '1h', '1h 30m'.",
    "extensions": { "code": "VALIDATION_ERROR" }
  }],
  "data": null
}
```

---

## Part 2: How the Solution Works (Architecture Walkthrough)

### Layered Architecture

```
┌─────────────────────────────────────────────────────────────┐
│ PlanManagementSystem.Api (composition root)                  │
│ - Program.cs wires Application + Infrastructure + GraphQL   │
│ - Maps /graphql and /health endpoints                       │
└───────────────────────────┬─────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────┐
│ PlanManagementSystem.Presentation.GraphQL                   │
│ - Resolvers (Query/Mutation/Subscription)                   │
│ - Schema types, inputs, payloads                            │
│ - IErrorFilter → maps DomainException → GraphQL errors      │
│ - HotChocolateTopicEventPublisher implements IEventPublisher│
└───────────────────────────┬─────────────────────────────────┘
                            │ depends on Application
┌───────────────────────────▼─────────────────────────────────┐
│ PlanManagementSystem.Application                            │
│ - MediatR commands/queries                                  │
│ - FluentValidation validators                               │
│ - Pipeline behaviors (Validation, Logging)                  │
│ - DTOs + integration events                                 │
│ - Ports: IApplicationDbContext, IPlanRepository,            │
│   IEventPublisher                                           │
└───────────────────────────┬─────────────────────────────────┘
                            │ depends on Domain
┌───────────────────────────▼─────────────────────────────────┐
│ PlanManagementSystem.Domain (pure, no framework deps)       │
│ - Value Objects: PlanName, StepName, EstimatedTime          │
│ - Aggregate: Plan (controls Step lifecycle)                 │
│ - Entity: Step                                              │
│ - Common: Entity, AggregateRoot, ValueObject, DomainException│
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│ PlanManagementSystem.Infrastructure                         │
│ - AppDbContext (implements IApplicationDbContext)           │
│ - EF Core configurations + value converters                 │
│ - Repository (via AppDbContext)                             │
│ - SystemClock implementation                                │
│ - Migrations                                                │
└─────────────────────────────────────────────────────────────┘
```

### Request Lifecycle (e.g., addStep mutation)

```
HTTP POST /graphql (mutation addStep)
        │
        ▼
GraphQL resolver (AddStep)
        │ uses MediatR.Send
        ▼
MediatR pipeline:
   LoggingBehavior  → "Handling AddStepCommand"
   ValidationBehavior → rejects if AddStepCommandValidator fails
   ▼
AddStepCommandHandler
   ├── _dbContext.Plans.GetByIdAsync(planId) → load Plan
   ├── StepName.Create(name)         ← domain VO validation
   ├── EstimatedTime.Parse("1h 30m") ← domain VO validation
   ├── plan.AddStep(...)             ← aggregate behavior, Order assigned
   ├── SaveChangesAsync              ← EF Core INSERT Steps row
   ├── _eventPublisher.PublishAsync(StepAddedIntegrationEvent)
   │       │
   │       ▼
   │   HotChocolateTopicEventPublisher
   │       │ uses ITopicEventSender
   │       ▼
   │   Topic: "StepAdded:{planId}"
   │       │
   │       ▼
   │   WebSocket subscribers receive StepAddedEvent
   ▼
Return AddStepResult → mapped to GraphQL AddStepPayload
        │
        ▼
JSON response to client
```

### Key Design Patterns

**1. Aggregate Root (Plan)**
- Owns the collection of `Step` entities
- `private readonly List<Step> _steps` — only the aggregate can mutate it
- Public getter exposes `IReadOnlyCollection<Step> Steps`
- All behavior (AddStep, RemoveStep, ReorderStep, etc.) lives on `Plan`
- Reorder automatically resequences `Order` to contiguous 1..N positive integers

**2. Value Objects**
- `PlanName`, `StepName`, `EstimatedTime` are immutable
- Constructed via factory methods (`Create`, `Parse`) that enforce invariants
- Structural equality (two `EstimatedTime.FromMinutes(90)` are equal regardless of "1h 30m" vs "90m")
- Persisted via EF Core ValueConverters (e.g., `EstimatedTime ↔ int TotalMinutes`)

**3. CQRS with MediatR**
- Commands (`CreatePlanCommand`, `AddStepCommand`, ...) represent write intent
- Queries (`GetPlanByIdQuery`, `GetPlansQuery`) represent read intent
- Handlers are thin: load aggregate, invoke domain method, persist, publish event

**4. Pipeline Behaviors**
- `LoggingBehavior` wraps every request, logging timing + outcome
- `ValidationBehavior` runs FluentValidation rules before the handler
- Both registered as open behaviors (`<,>`) so they apply to all request types

**5. Repository Pattern**
- `IPlanRepository` is a port in Application
- `AppDbContext` implements it directly (single instance per scope)
- Encapsulates `DbSet<Plan>`, Includes for eager loading, etc.

**6. Event Publication After Commit**
- Handlers call `SaveChangesAsync` first
- Then publish the integration event
- Subscribers only see committed state

**7. Topic-Based Pub/Sub**
- Topics partitioned by `planId` for step events: `StepAdded:{guid}`
- Global topic for `PlanCreated`
- HotChocolate's `ITopicEventSender` (in-memory now, swap to Redis for scale-out)

**8. Error Filter**
- `DomainExceptionErrorFilter` walks the exception chain
- Classifies errors: `VALIDATION_ERROR`, `NOT_FOUND`, `CONFLICT`
- Replaces the GraphQL error entirely with a clean one (no stack trace leaked)

### Database Schema (SQLite)

```sql
CREATE TABLE Plans (
  Id TEXT NOT NULL PRIMARY KEY,
  Name TEXT NOT NULL,            -- PlanName VO via converter
  CreatedAt TEXT NOT NULL         -- ISO-8601 UTC
);

CREATE TABLE Steps (
  Id TEXT NOT NULL PRIMARY KEY,
  PlanId TEXT NOT NULL,           -- FK → Plans with CASCADE DELETE
  Name TEXT NOT NULL,             -- StepName VO via converter
  [Order] INTEGER NOT NULL,       -- contiguous 1..N (managed by aggregate)
  EstimatedMinutes INTEGER NOT NULL,
  FOREIGN KEY (PlanId) REFERENCES Plans(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Plans_Name ON Plans(Name);
CREATE INDEX IX_Steps_PlanId ON Steps(PlanId);
CREATE INDEX IX_Steps_PlanId_Order ON Steps(PlanId, [Order]);
```

### EstimatedTime Grammar (strict)

Accepted forms (whitespace trimmed):
- `45m`, `1m`, `479m` — minutes only
- `1h`, `7h` — hours only
- `1h 30m`, `2h 15m` — hours + minutes

Invariants:
- `0 < totalMinutes < 480` (max 7h 59m)
- Rejects: `0m`, `8h`, `-30m`, `1h 60m`, `1h30m` (no space), `abc`, `01:30`

---

## Part 3: Interview Q&A Prep

### Architecture & Design Questions

**Q1: Why DDD + Clean Architecture for this scope? Isn't it overkill?**
> A: For an interview, it's about demonstrating senior judgment. The codebase models a real domain (plans with ordered steps) where invariants matter — reordering must keep `Order` contiguous, names must validate, durations must parse strictly. An anemic CRUD service would scatter these checks. Clean Architecture keeps the domain independent so I can unit-test 92 cases in milliseconds without any framework. The cost is more projects; the payoff is correctness and longevity.

**Q2: Why is `Plan` an aggregate root and not `Step`?**
> A: Because ordering is an invariant that spans steps. If `Step` were its own aggregate, two concurrent reorders could produce `Order = 1, 1, 2` violating uniqueness. By making `Plan` the boundary, all steps of a plan are loaded and saved together, and `Resequence()` enforces contiguous positive integers in one transaction.

**Q3: Why use private setters and factory methods instead of public constructors?**
> A: Two reasons. First, EF Core requires a parameterless constructor for materialization; private setters prevent external code from mutating invariants after materialization. Second, factory methods (`PlanName.Create`) are the authoritative validation gate. Even if invalid data sneaks into the DB (e.g., empty Name), the value converter calls `PlanName.Create` on read and rejects it.

**Q4: Why use value converters instead of owned entity types for VOs?**
> A: `PlanName`, `StepName`, `EstimatedTime` each map to a single scalar column. Owned types would create separate columns or a JSON blob, increasing schema complexity for no benefit. Value converters preserve the VO abstraction in code while keeping the relational schema simple (single TEXT/INTEGER column). If `EstimatedTime` later needs multiple columns (start/end), I'd switch to an owned type.

**Q5: How does EF Core map the encapsulated `private readonly List<Step> _steps` without a public setter?**
> A: In `PlanConfiguration` I set `PropertyAccessMode(PropertyAccessMode.Field)` on the `Steps` navigation. EF reads from and writes to the `_steps` field directly. The public `Steps` getter returns `IReadOnlyCollection<Step>` so callers can't bypass the aggregate's behavior methods.

**Q6: Why CQRS if reads and writes share the same SQLite database?**
> A: CQRS is a logical separation, not a physical one. Commands enforce domain behavior and invariants (rich model); queries can be optimized projections later (e.g., a denormalized read model) without breaking the API contract. Today both share SQLite; tomorrow I can add a read-optimized store behind `IPlanRepository` without touching handlers.

**Q7: Why publish integration events from the handler instead of using domain events from the aggregate?**
> A: Two reasons. First, the aggregate stays pure (no MediatR dependency). Second, events are published *after* `SaveChangesAsync` succeeds — only committed state triggers notifications. If I used in-aggregate domain events, subscribers could see state that was never persisted if the save rolled back.

### Persistence & EF Core Questions

**Q8: How do you prevent invalid `EstimatedTime` formats from bypassing validation?**
> A: Validation is layered. GraphQL inputs are strings, command validators check `NotEmpty`, but the authoritative validation is `EstimatedTime.Parse(input)` in the handler — which throws `DomainException` for any malformed input. The EF Core ValueConverter also calls `EstimatedTime.FromMinutes(int)` on read, so a corrupted DB value (0 or 480) would fail materialization rather than silently load.

**Q9: Why don't you use a unique index on `(PlanId, Order)`?**
> A: I initially did, and EF Core threw a "circular dependency" error during reorders. When you move Step C from Order 3 to Order 1, EF tries to UPDATE Steps in some order; intermediate state would violate the unique constraint, but SQLite doesn't support deferred constraints. The domain's `Resequence()` already guarantees contiguous unique positive integers, so the index is redundant. The non-unique index on `(PlanId, Order)` still gives fast lookups.

**Q10: Why use `ValueGeneratedNever()` on Plan.Id and Step.Id?**
> A: The domain assigns Guids (`Guid.NewGuid()` in `Plan.Create` and `Step.Create`). Without `ValueGeneratedNever`, EF Core 9 sees the Id is set and treats the entity as Modified rather than Added, generating UPDATE statements that affect 0 rows (concurrency exception). Explicitly marking the Id as never-database-generated tells EF to always INSERT.

**Q11: How do you handle concurrent reorders?**
> A: Within a single aggregate, reorders are serialized because the entire Plan is loaded, mutated, and saved within one DbContext scope. Across instances, SQLite uses file-level locking — for higher concurrency I'd switch to PostgreSQL or add optimistic concurrency tokens (a `Version` column incremented on each save).

**Q12: Why not use the Unit of Work pattern explicitly?**
> A: EF Core's `DbContext` is already a Unit of Work. Each handler resolves `IApplicationDbContext` per request scope, makes changes, and calls `SaveChangesAsync` once. Multiple repositories would share the same DbContext instance, so changes are persisted atomically.

### GraphQL & API Questions

**Q13: How do subscriptions scale beyond a single instance?**
> A: Today: in-memory topic provider (single process only). Tomorrow: swap `AddInMemorySubscriptions()` for `AddRedisSubscriptions()` and point at a Redis cluster. Topics are already partitioned by `planId` to reduce fan-out — only clients subscribed to that specific plan receive its events.

**Q14: Why use HotChocolate subscriptions instead of SignalR or raw WebSockets?**
> A: HotChocolate implements the standardized `graphql-ws` (or `graphql-transport-ws`) protocol, so any GraphQL client (Apollo, urql, Banana Cake Pop) can connect without bespoke protocol code. SignalR would couple us to .NET clients and require custom message formats.

**Q15: How do you map domain exceptions to GraphQL errors?**
> A: `DomainExceptionErrorFilter` implements `IErrorFilter`. When HotChocolate surfaces any error, the filter walks `error.Exception` and `InnerException` looking for `DomainException`. If found, it returns a fresh `ErrorBuilder` with:
> - `SetMessage(domainException.Message)` — the descriptive domain message
> - `SetCode(Classify(...))` — `VALIDATION_ERROR` / `NOT_FOUND` / `CONFLICT`
> - Path and location preserved
>
> Clients see a stable contract with an explicit `code` they can branch on.

**Q16: Why are GraphQL resolvers instance methods, not static?**
> A: HotChocolate 13 requires resolvers to be instance methods of the type registered via `AddQueryType<T>()`. Static methods aren't discovered. CA1822 ("can be static") is suppressed in the GraphQL project to allow this pattern.

**Q17: How do you prevent N+1 queries on nested types like Plan → Steps?**
> A: I use `Include(p => p.Steps)` in `IPlanRepository.GetByIdAsync` and `GetAllAsync`, so Steps are loaded in a single LEFT JOIN. For deeper nesting (e.g., Plan → Steps → Comments), I'd add HotChocolate DataLoaders (`[DataLoader]`).

### Testing Questions

**Q18: How many tests do you have, and what's the testing pyramid?**
> A: 126 tests total:
> - **92 domain unit tests** (largest layer, no I/O) — pure logic
> - **20 application handler tests** — use mocked `IApplicationDbContext`, `IEventPublisher`, `IClock`
> - **14 integration tests** — full `WebApplicationFactory<Program>` with real SQLite in-memory
>
> The pyramid: many fast unit tests, moderate handler tests, fewer but critical integration tests covering end-to-end flows and error mapping.

**Q19: How do you test handlers without a real database?**
> A: Handlers depend on `IApplicationDbContext` (a port). In tests I use NSubstitute to mock it. The mock returns pre-built domain aggregates (built via real `Plan.Create(...)` factory methods), so I'm testing the handler logic against real domain state, not against an in-memory DB. For full persistence behavior, the integration tests use real SQLite.

**Q20: How do integration tests configure the API?**
> A: `WebApplicationFactory<Program>` boots the actual `Program.cs`. I subclass it with a `Factory` that uses `ConfigureWebHost` to inject a unique in-memory SQLite connection string. Each test class gets its own factory (via `IClassFixture`) so tests are isolated.

### Code Quality & DevOps Questions

**Q21: How do you enforce code quality?**
> A:
> - `Directory.Build.props` sets `TreatWarningsAsErrors=true`, `Nullable=enable`, `EnforceCodeStyleInBuild=true`, latest C#, deterministic builds
> - `.editorconfig` enforces C# style (braces, naming, var preferences) and private field naming `_camelCase`
> - Test projects suppress `CA1707` (xUnit underscore convention) and `CA2007` (`ConfigureAwait`)

**Q22: How would you deploy this to production?**
> A: Three options:
> 1. `dotnet publish` → run as a systemd service / Windows Service
> 2. Container: add a `Dockerfile` based on `mcr.microsoft.com/dotnet/aspnet:9.0`, copy published output
> 3. Cloud-native: Azure Container Apps, AWS Fargate, etc.
>
> Set `ConnectionStrings:DefaultConnection` to a managed PostgreSQL or keep SQLite with a persistent volume. Disable `Database:ApplyMigrationsOnStartup` and run `dotnet ef database update` as a release step.

**Q23: What's missing for a production-ready system?**
> A: Honest gaps:
> - No optimistic concurrency token (relies on aggregate serialization per scope)
> - Subscriptions are in-memory — need Redis for multi-instance
> - No authentication/authorization (any caller can mutate any plan)
> - CORS is wide-open for dev — needs tightening
> - No rate limiting, no request correlation IDs in logs
> - Pagination missing on `plans` query (would OOM at scale)

### "Tough" Scenario Questions

**Q24: How would you add authentication?**
> A: I'd introduce a `User` aggregate, issue JWTs via an auth endpoint, validate via `Microsoft.AspNetCore.Authentication.JwtBearer`, and use HotChocolate's `[Authorize]` attribute on resolvers. `Plan.CreatedByUserId` would be set in `Plan.Create`. Authorization rules (who can mutate a plan) live in the handler or domain service, not in the resolver.

**Q25: How would you migrate from SQLite to PostgreSQL?**
> A: 1. Replace `Microsoft.EntityFrameworkCore.Sqlite` with `Npgsql.EntityFrameworkCore.PostgreSQL`. 2. Update the connection string. 3. Adjust column types: SQLite uses `TEXT` for Guid; PostgreSQL prefers `uuid`. 4. Regenerate migrations (`dotnet ef migrations remove` then `add InitialCreate`). 5. Test the round-trip mapping. The domain layer is unchanged.

**Q26: How would you add a new feature, say, "due dates" on a plan?**
> A: 1. Add `DueDate` value object in Domain with `Create(DateOnly)` factory. 2. Add `Plan.DueDate` property + `Plan.SetDueDate(...)` method (enforces invariants like "due date must be in the future"). 3. Update `PlanConfiguration` to map the column. 4. Update `PlanDto` and GraphQL `PlanView`. 5. Add `SetDueDate` mutation + handler + validator. 6. Write domain tests, handler tests, integration tests.

**Q27: Why MediatR instead of injecting handlers directly?**
> A: Pipeline behaviors (logging, validation, future transactions) only work cleanly with a mediator. If I injected `IAddStepHandler` directly into the resolver, I'd have to wrap each call with logging/validation code, or duplicate it via decorators. MediatR centralizes cross-cutting concerns. The trade-off: indirection — when debugging you have to jump through more layers. For a system this size it's worth it.

**Q28: Walk me through what happens when two clients reorder the same plan at the same time.**
> A: Both requests load the same Plan state from SQLite. Each computes a new order and calls `SaveChangesAsync`. SQLite's writer lock serializes the writes — the second UPDATE sees the first commit's changes. With `Include(Steps)` loaded eagerly, EF tracks all steps and generates UPDATE statements for the ones whose `Order` changed. The result is consistent because the second request's read happened after the first commit (SQLite's default isolation). If we needed true optimistic concurrency across instances, I'd add a `Version` column and configure it as `[ConcurrencyToken]`.

**Q29: Why is the test count high (126)? What does that signal to you as an interviewer?**
> A: It signals I prioritized invariant coverage over line coverage. The 92 domain tests include exhaustive edge cases for `EstimatedTime.Parse` — every documented invalid format has an explicit test. That's the value: when someone changes the parser, they get immediate feedback on every rule. The integration tests are fewer but cover the *seams* — error mapping, end-to-end mutation flows, persistence round-trips.

---

## Part 4: Demo Checklist

Before the interview, have these ready:

- [ ] Solution builds clean (`dotnet build`)
- [ ] All tests pass (`dotnet test`)
- [ ] API runs locally (`dotnet run --project src/PlanManagementSystem.Api`)
- [ ] Banana Cake Pop opens at `/graphql`
- [ ] `/health` returns 200
- [ ] Sample plan with 3 steps created and verified
- [ ] Reorder works (show contiguity)
- [ ] Bad estimate returns `VALIDATION_ERROR` with code
- [ ] `dotnet ef migrations list` shows `InitialCreate`
- [ ] Show the file tree at a high level
- [ ] Mention the 126-test count and the testing pyramid
- [ ] Have this Q&A open for quick reference

### Talking Points (60-second pitch)

> "This is a DDD + Clean Architecture + CQRS Plan Management System. The domain layer owns all business rules — `PlanName` enforces length 3-100, `EstimatedTime` strictly parses formats like '1h 30m', and the `Plan` aggregate ensures steps are always ordered contiguously. The application layer uses MediatR with logging and validation pipeline behaviors. The infrastructure layer persists via EF Core with value converters mapping VOs to columns. The presentation layer is HotChocolate GraphQL with queries, mutations, and WebSocket subscriptions partitioned by plan. 126 tests cover invariants, handlers, and end-to-end flows. I chose SQLite for portability and used single-file migrations for reproducibility."

---

Good luck with your interview! You have a clean, well-tested, professional codebase. Walk through the architecture calmly, run a live demo, and use the Q&A to demonstrate depth.