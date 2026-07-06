# Plan Management System - Implementation Planning Document

## 1) System and Folder Architecture

### 1.1 Architectural style and rationale

This solution uses **DDD + Clean Architecture + CQRS** with strict separation of concerns:

- **Domain**: Pure business model and invariants (no EF Core, no GraphQL, no MediatR dependencies).
- **Application**: Use cases (commands/queries), orchestration, transaction boundaries, validation, DTOs, ports.
- **Infrastructure**: EF Core, SQLite persistence, repository/UoW implementations, value conversions, pub/sub wiring.
- **Presentation (API)**: HotChocolate GraphQL schema/resolvers, transport concerns, subscription endpoints.

Core principles:

- Rich domain model with behavior-centric aggregates.
- Invariants enforced in constructors/factory methods and aggregate methods.
- CQRS separating read intent from write intent, while allowing same SQLite DB for both.
- Thin resolvers that delegate to MediatR.
- Database mappings that preserve encapsulation (private backing fields for collections).

---

### 1.2 Proposed solution structure

```text
PlanManagementSystem.sln
src/
  PlanManagementSystem.Domain/
    Common/
      Entity.cs
      AggregateRoot.cs
      ValueObject.cs
      DomainException.cs
      Guard.cs
    Plans/
      Plan.cs
      PlanName.cs
      Step.cs
      StepName.cs
      EstimatedTime.cs
      Events/
        PlanCreatedDomainEvent.cs
        StepAddedDomainEvent.cs
        StepReorderedDomainEvent.cs
        StepRenamedDomainEvent.cs
        StepEstimatedTimeChangedDomainEvent.cs
        StepRemovedDomainEvent.cs
    Abstractions/
      IClock.cs

  PlanManagementSystem.Application/
    Abstractions/
      Persistence/
        IApplicationDbContext.cs
        IPlanRepository.cs
      Messaging/
        IEventPublisher.cs
    Common/
      Behaviors/
        ValidationBehavior.cs
        LoggingBehavior.cs
        TransactionBehavior.cs
    Plans/
      Dtos/
        PlanDto.cs
        StepDto.cs
      Commands/
        CreatePlan/
          CreatePlanCommand.cs
          CreatePlanCommandHandler.cs
          CreatePlanCommandValidator.cs
        RenamePlan/
          RenamePlanCommand.cs
          RenamePlanCommandHandler.cs
        AddStep/
          AddStepCommand.cs
          AddStepCommandHandler.cs
          AddStepCommandValidator.cs
        ReorderStep/
          ReorderStepCommand.cs
          ReorderStepCommandHandler.cs
        UpdateStepEstimatedTime/
          UpdateStepEstimatedTimeCommand.cs
          UpdateStepEstimatedTimeCommandHandler.cs
        RemoveStep/
          RemoveStepCommand.cs
          RemoveStepCommandHandler.cs
      Queries/
        GetPlanById/
          GetPlanByIdQuery.cs
          GetPlanByIdQueryHandler.cs
        GetPlans/
          GetPlansQuery.cs
          GetPlansQueryHandler.cs
    DependencyInjection.cs

  PlanManagementSystem.Infrastructure/
    Persistence/
      AppDbContext.cs
      Configurations/
        PlanConfiguration.cs
        StepConfiguration.cs
      Converters/
        PlanNameValueConverter.cs
        StepNameValueConverter.cs
        EstimatedTimeValueConverter.cs
      Migrations/
    Repositories/
      PlanRepository.cs
    Services/
      SystemClock.cs
      HotChocolateTopicEventPublisher.cs
    DependencyInjection.cs

  PlanManagementSystem.Presentation.GraphQL/
    Schema/
      Types/
        PlanType.cs
        StepType.cs
        EstimatedTimeType.cs
      Inputs/
        CreatePlanInput.cs
        AddStepInput.cs
        ReorderStepInput.cs
        UpdateStepEstimatedTimeInput.cs
      Payloads/
        CreatePlanPayload.cs
        AddStepPayload.cs
        ReorderStepPayload.cs
        UpdateStepEstimatedTimePayload.cs
        RemoveStepPayload.cs
    Resolvers/
      Query.cs
      Mutation.cs
      Subscription.cs
    DependencyInjection.cs

  PlanManagementSystem.Api/
    Program.cs
    appsettings.json

tests/
  PlanManagementSystem.Domain.Tests/
    Plans/
      PlanNameTests.cs
      StepNameTests.cs
      EstimatedTimeTests.cs
      PlanAggregateTests.cs
  PlanManagementSystem.Application.Tests/
    Plans/
      CreatePlanCommandHandlerTests.cs
      AddStepCommandHandlerTests.cs
      ReorderStepCommandHandlerTests.cs
  PlanManagementSystem.IntegrationTests/
    GraphQL/
      QueryTests.cs
      MutationTests.cs
      SubscriptionTests.cs
    Persistence/
      SqliteMappingTests.cs
```

---

### 1.3 Responsibility map

- **Value Objects**: Domain layer (`PlanName`, `StepName`, `EstimatedTime`) with complete validation and equality semantics.
- **Entities/Aggregates**: Domain layer (`Plan`, `Step`) encapsulating behavior and invariants.
- **Command/Query Handlers**: Application layer with MediatR handlers.
- **EF Core configurations and converters**: Infrastructure layer.
- **GraphQL resolvers/types/inputs/payloads**: Presentation GraphQL layer.
- **Composition root and host setup**: API layer (`Program.cs`).

---

## 2) Phase-by-Phase Implementation Roadmap

## Phase 0 - Foundation and Solution Bootstrap

### Goals

- Create solution and project boundaries aligned with Clean Architecture.
- Establish package references and baseline CI-friendly conventions.

### Files to create/modify

- `PlanManagementSystem.sln`
- `src/*/*.csproj` for all projects
- `tests/*/*.csproj` for test projects
- `Directory.Build.props` (nullable, analyzers, warnings-as-errors policy)
- `.editorconfig`

### Design patterns and technical decisions

- Solution-level package version centralization.
- Enforce nullable reference types and deterministic builds.
- Add MediatR pipeline behavior scaffolding early for consistency.

### Edge cases to consider

- None business-specific yet; ensure all projects target .NET 8 or .NET 9 consistently.

---

## Phase 1 - Domain Modeling and Invariants

### Goals

- Implement all core business invariants in Domain.
- Make aggregate behavior explicit and mutation-safe.

### Files to create/modify

- Domain common primitives:
  - `src/PlanManagementSystem.Domain/Common/ValueObject.cs`
  - `src/PlanManagementSystem.Domain/Common/Entity.cs`
  - `src/PlanManagementSystem.Domain/Common/AggregateRoot.cs`
  - `src/PlanManagementSystem.Domain/Common/DomainException.cs`
  - `src/PlanManagementSystem.Domain/Common/Guard.cs`
- Domain model:
  - `src/PlanManagementSystem.Domain/Plans/PlanName.cs`
  - `src/PlanManagementSystem.Domain/Plans/StepName.cs`
  - `src/PlanManagementSystem.Domain/Plans/EstimatedTime.cs`
  - `src/PlanManagementSystem.Domain/Plans/Step.cs`
  - `src/PlanManagementSystem.Domain/Plans/Plan.cs`

### Design patterns to implement

- **Value Object pattern** with immutable state and structural equality.
- **Aggregate Root pattern** where `Plan` controls `Step` lifecycle.
- **Factory methods** for parsing/creation (`EstimatedTime.Parse(...)`).
- **Encapsulated collections** (`private readonly List<Step> _steps`).

### Domain invariants

- `PlanName` and `StepName`:
  - Trim input before validation.
  - Reject null, empty, whitespace-only.
  - Length 3 to 100 after trim.
  - Equality by normalized string value.
- `EstimatedTime`:
  - Accepted patterns only:
    - `^\s*(\d+)m\s*$`
    - `^\s*(\d+)h\s*$`
    - `^\s*(\d+)h\s+(\d+)m\s*$`
  - Allow uppercase/lowercase suffix normalization optionally (decide once and document).
  - Convert to `TotalMinutes` integer.
  - Must satisfy `0 < TotalMinutes < 480`.
  - Reject invalid mixed formats (`1m 1h`, `h`, `1h30m` if strict spacing required, `01:30`, negative values).
- `Step.Order`:
  - Managed by aggregate methods only.
  - Reorder operations re-sequence all steps to contiguous positive integers.

### Edge cases for `EstimatedTime`

- Valid: `45m`, `1h`, `1h 30m`, `90m`, potentially ` 1h 30m ` (after trim).
- Invalid: `0m`, `480m`, `8h`, `-30m`, `1h -5m`, `abc`, `1 h`, `1hour`, `1h30m` (if strict grammar), `1h 60m` (choose: reject or normalize to 2h; recommended reject for unambiguous input).

### Test coverage

- Exhaustive unit tests for all Value Objects.
- Aggregate tests for add/remove/reorder behavior and invariant enforcement.

---

## Phase 2 - Application Layer with CQRS

### Goals

- Implement use cases as MediatR commands/queries.
- Keep handlers thin and domain-driven.

### Files to create/modify

- Interfaces/ports:
  - `src/PlanManagementSystem.Application/Abstractions/Persistence/IPlanRepository.cs`
  - `src/PlanManagementSystem.Application/Abstractions/Persistence/IApplicationDbContext.cs`
  - `src/PlanManagementSystem.Application/Abstractions/Messaging/IEventPublisher.cs`
- CQRS features:
  - `CreatePlanCommand` + handler + validator
  - `AddStepCommand` + handler + validator
  - `ReorderStepCommand` + handler
  - `UpdateStepEstimatedTimeCommand` + handler
  - `RemoveStepCommand` + handler
  - `GetPlanByIdQuery` + handler
  - `GetPlansQuery` + handler
- Pipeline behaviors:
  - Validation, logging, transaction behaviors

### Design patterns to implement

- **CQRS** with separate request models for reads/writes.
- **Pipeline behaviors** for cross-cutting concerns.
- **Repository abstraction** to isolate persistence.

### Validation rules in Application vs Domain

- **Domain** remains source of truth for invariants.
- **Application validators** provide early, friendly feedback and protect handler entry points.
- Avoid duplicated business logic; use lightweight syntactic checks in validators and defer semantic checks to domain constructors/methods.

### Edge cases to account for

- Plan not found scenarios.
- Step not found within plan.
- Duplicate step names policy:
  - Either allow duplicates or enforce uniqueness within a plan; choose and document. Recommended for interview: allow duplicates unless business requirement states otherwise.
- Concurrent reordering conflicts.

---

## Phase 3 - Infrastructure Persistence with EF Core + SQLite

### Goals

- Persist domain model without leaking infrastructure concerns into Domain.
- Map Value Objects and aggregate encapsulation correctly.

### Files to create/modify

- `src/PlanManagementSystem.Infrastructure/Persistence/AppDbContext.cs`
- `src/PlanManagementSystem.Infrastructure/Persistence/Configurations/PlanConfiguration.cs`
- `src/PlanManagementSystem.Infrastructure/Persistence/Configurations/StepConfiguration.cs`
- `src/PlanManagementSystem.Infrastructure/Persistence/Converters/*.cs`
- `src/PlanManagementSystem.Infrastructure/Repositories/PlanRepository.cs`
- `src/PlanManagementSystem.Infrastructure/DependencyInjection.cs`
- `src/PlanManagementSystem.Api/appsettings.json` (SQLite connection string)

### Design patterns to implement

- **Fluent API configurations** per aggregate/entity.
- **Value converters** for Value Objects:
  - `PlanName <-> string`
  - `StepName <-> string`
  - `EstimatedTime <-> int` (`TotalMinutes`)
- **Backing field mapping** for steps collection:
  - EF maps `_steps` field directly.
  - `UsePropertyAccessMode(PropertyAccessMode.Field)`.
- **Optimistic concurrency token** (optional but recommended):
  - Add row version or shadow timestamp strategy (SQLite caveat: no native rowversion; emulate with integer/version column).

### Migration strategy

- Initial migration creates `Plans` and `Steps`.
- Add indexes:
  - `Plans(Name)` for lookup and equality semantics.
  - `Steps(PlanId, [Order])` unique for deterministic sequence.
  - `Steps(PlanId)` FK index.

### Edge cases to account for

- SQLite DateTimeOffset handling consistency (store ISO8601 text or UTC ticks).
- Cascading delete behavior for steps when plan removed.
- Ordering persistence and reordering updates in a single transaction.

---

## Phase 4 - GraphQL API (HotChocolate) with Queries/Mutations/Subscriptions

### Goals

- Expose use cases through GraphQL with real-time updates.
- Keep GraphQL layer transport-centric and free of business logic.

### Files to create/modify

- `src/PlanManagementSystem.Presentation.GraphQL/Resolvers/Query.cs`
- `src/PlanManagementSystem.Presentation.GraphQL/Resolvers/Mutation.cs`
- `src/PlanManagementSystem.Presentation.GraphQL/Resolvers/Subscription.cs`
- `src/PlanManagementSystem.Presentation.GraphQL/Schema/Types/*.cs`
- `src/PlanManagementSystem.Presentation.GraphQL/Schema/Inputs/*.cs`
- `src/PlanManagementSystem.Presentation.GraphQL/Schema/Payloads/*.cs`
- `src/PlanManagementSystem.Api/Program.cs`

### Design patterns to implement

- **Resolver-as-orchestrator** delegating to MediatR.
- **Topic-based pub/sub** using HotChocolate `ITopicEventSender/Receiver`.
- **Event-driven subscriptions** published from command side after successful commit.

### Subscription event strategy

- Emit domain/application integration events after writes:
  - `planCreated`
  - `stepAdded`
  - `stepReordered`
  - `stepEstimatedTimeUpdated`
  - `stepRemoved`
- Include `planId` as topic partition key to reduce fan-out.

### Edge cases to account for

- WebSocket transport configuration and keepalive.
- Ensuring publication occurs only after transaction commit.
- Preventing N+1 queries by DataLoader for nested plan/steps retrieval.

---

## Phase 5 - Testing Strategy and Non-Functional Hardening

### Goals

- Validate business invariants and API contract stability.
- Ensure production readiness for reliability and observability.

### Files to create/modify

- Unit tests for all Value Objects and aggregate behavior.
- Integration tests for GraphQL schema operations.
- Persistence tests against SQLite (prefer file-backed for realistic behavior, in-memory only when appropriate).

### Design patterns to implement

- **Test pyramid**:
  - Many domain unit tests.
  - Moderate application handler tests with mocked ports.
  - Fewer but critical integration and subscription tests.
- **Contract snapshot testing** for GraphQL SDL changes.

### Edge cases to account for

- Mutation rollback when one step update fails mid-reorder.
- GraphQL error mapping (domain exceptions to explicit error codes).
- Subscription reliability under rapid successive mutations.

---

## Phase 6 - Deployment and Operational Readiness

### Goals

- Package and run reliably with SQLite persistence in interview/demo environment.
- Add diagnostics and documentation.

### Files to create/modify

- `README.md` (runbook, migration commands, subscription usage)
- `appsettings.*.json` (connection and logging)
- Optional Docker artifacts if requested

### Design patterns to implement

- Graceful startup migration strategy (controlled by env flag).
- Health checks for DB file accessibility.

### Edge cases

- SQLite file lock/contention in multi-process scenarios.
- File path resolution in local/dev/test CI environments.

---

## 3) Database Schema and Mapping Design

### 3.1 SQLite physical schema (proposed)

```sql
CREATE TABLE Plans (
  Id TEXT NOT NULL PRIMARY KEY,
  Name TEXT NOT NULL,
  CreatedAt TEXT NOT NULL,
  Version INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE Steps (
  Id TEXT NOT NULL PRIMARY KEY,
  PlanId TEXT NOT NULL,
  Name TEXT NOT NULL,
  [Order] INTEGER NOT NULL,
  EstimatedMinutes INTEGER NOT NULL,
  FOREIGN KEY (PlanId) REFERENCES Plans(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Plans_Name ON Plans(Name);
CREATE INDEX IX_Steps_PlanId ON Steps(PlanId);
CREATE UNIQUE INDEX UX_Steps_PlanId_Order ON Steps(PlanId, [Order]);
```

Notes:

- GUIDs stored as `TEXT` for portability and readability.
- `CreatedAt` as ISO8601 UTC text for stable round-tripping.
- `EstimatedTime` persisted as `EstimatedMinutes INTEGER`.

---

### 3.2 Domain-to-relational mapping details

- **Plan.Name (`PlanName`)**
  - Use `ValueConverter<PlanName, string>`:
    - To provider: `vo.Value`
    - From provider: `PlanName.Create(value)`
- **Step.Name (`StepName`)**
  - Similar converter.
- **Step.EstimatedTime (`EstimatedTime`)**
  - Converter to `int` minutes:
    - To provider: `vo.TotalMinutes`
    - From provider: `EstimatedTime.FromMinutes(value)`
- **Plan.Steps encapsulation**
  - Public `IReadOnlyCollection<Step> Steps => _steps.AsReadOnly();`
  - EF maps `_steps` field as navigation collection.
- **Owned type vs converter trade-off**
  - Converter is simpler for single-scalar value objects.
  - Owned types are heavier but useful when VO has multiple columns.

---

### 3.3 Transaction and consistency boundaries

- Aggregate boundary: one `Plan` and its `Steps`.
- One command updates one aggregate inside one transaction.
- Publish subscription events after successful save/commit.
- For reorder command, update all impacted `Order` values atomically.

---

## 4) GraphQL API Design (SDL + contract)

### 4.1 Scalars and shared types

```graphql
scalar DateTime
scalar UUID

"Input string preserving original duration format (e.g. 1h 30m)"
scalar DurationInput
```

---

### 4.2 Object types

```graphql
type Plan {
  id: UUID!
  name: String!
  createdAt: DateTime!
  steps: [Step!]!
}

type Step {
  id: UUID!
  name: String!
  order: Int!
  estimatedTime: EstimatedTime!
}

type EstimatedTime {
  totalMinutes: Int!
  display: String!
}
```

---

### 4.3 Query operations

```graphql
type Query {
  plans: [Plan!]!
  planById(planId: UUID!): Plan
}
```

Behavior:

- `plans`: returns all plans ordered by `createdAt DESC` or by name (define and document deterministic ordering).
- `planById`: nullable result for not found.

---

### 4.4 Mutation inputs and payloads

```graphql
input CreatePlanInput {
  name: String!
}

type CreatePlanPayload {
  plan: Plan!
}

input AddStepInput {
  planId: UUID!
  name: String!
  estimatedTime: DurationInput!
}

type AddStepPayload {
  plan: Plan!
  step: Step!
}

input ReorderStepInput {
  planId: UUID!
  stepId: UUID!
  newOrder: Int!
}

type ReorderStepPayload {
  plan: Plan!
}

input UpdateStepEstimatedTimeInput {
  planId: UUID!
  stepId: UUID!
  estimatedTime: DurationInput!
}

type UpdateStepEstimatedTimePayload {
  plan: Plan!
  step: Step!
}

input RemoveStepInput {
  planId: UUID!
  stepId: UUID!
}

type RemoveStepPayload {
  plan: Plan!
  removedStepId: UUID!
}

type Mutation {
  createPlan(input: CreatePlanInput!): CreatePlanPayload!
  addStep(input: AddStepInput!): AddStepPayload!
  reorderStep(input: ReorderStepInput!): ReorderStepPayload!
  updateStepEstimatedTime(input: UpdateStepEstimatedTimeInput!): UpdateStepEstimatedTimePayload!
  removeStep(input: RemoveStepInput!): RemoveStepPayload!
}
```

Validation behavior:

- Domain exceptions map to GraphQL errors with explicit `code` extensions (`VALIDATION_ERROR`, `NOT_FOUND`, `CONFLICT`).

---

### 4.5 Subscriptions

```graphql
type Subscription {
  planCreated: Plan!
  stepAdded(planId: UUID!): StepAddedEvent!
  stepReordered(planId: UUID!): StepReorderedEvent!
  stepEstimatedTimeUpdated(planId: UUID!): StepEstimatedTimeUpdatedEvent!
  stepRemoved(planId: UUID!): StepRemovedEvent!
}

type StepAddedEvent {
  planId: UUID!
  step: Step!
}

type StepReorderedEvent {
  planId: UUID!
  plan: Plan!
}

type StepEstimatedTimeUpdatedEvent {
  planId: UUID!
  step: Step!
}

type StepRemovedEvent {
  planId: UUID!
  removedStepId: UUID!
  plan: Plan!
}
```

Transport:

- Enable GraphQL over WebSocket (`graphql-transport-ws`).
- Configure keepalive and authentication hooks if security is added.

---

### 4.6 GraphQL resolver-to-CQRS mapping

- `Mutation.createPlan` -> `CreatePlanCommand`
- `Mutation.addStep` -> `AddStepCommand`
- `Mutation.reorderStep` -> `ReorderStepCommand`
- `Mutation.updateStepEstimatedTime` -> `UpdateStepEstimatedTimeCommand`
- `Mutation.removeStep` -> `RemoveStepCommand`
- `Query.planById` -> `GetPlanByIdQuery`
- `Query.plans` -> `GetPlansQuery`

Resolvers should not call DbContext directly; they dispatch MediatR requests.

---

## 5) Technical Interview Preparation and Defense Guide

### 5.1 Key architectural decisions and trade-offs

1. **DDD aggregate consistency over anemic entities**
- Decision: Put rules in `Plan` aggregate and Value Objects.
- Trade-off: More domain code up-front, but high correctness and testability.

2. **CQRS with single SQLite database**
- Decision: Separate command/query models logically while sharing one DB physically.
- Trade-off: Simpler operationally now; can split read store later without API break.

3. **GraphQL for flexible client querying**
- Decision: Use HotChocolate for schema-first/contract-first capabilities and subscriptions.
- Trade-off: Requires careful N+1 mitigation and query complexity governance.

4. **ValueConverters for scalar Value Objects**
- Decision: Use converters instead of owned types for `Name` and `EstimatedTime`.
- Trade-off: Minimal schema complexity; less column-level expressiveness than owned types.

5. **Subscription publication after commit**
- Decision: Publish events only after successful transaction completion.
- Trade-off: Slightly more orchestration complexity, but prevents phantom update notifications.

6. **SQLite selection**
- Decision: Lightweight file DB for interview/demo and local portability.
- Trade-off: Limited high-concurrency capabilities versus server-grade RDBMS.

---

### 5.2 Likely tough interview questions with professional answers

1. **Question**: How do you preserve DDD invariants when EF Core materializes entities?

**Answer**:
I keep invariant checks in constructors/factories and expose only behavior methods on the aggregate. For EF, I use private parameterless constructors strictly for materialization and map backing fields for encapsulated collections. Even after materialization, all mutations go through aggregate methods that enforce invariants. Value Objects are reconstructed through converters, so invalid primitive values cannot leak into the domain.

2. **Question**: Why use CQRS if reads and writes share the same SQLite database?

**Answer**:
CQRS here is a logical separation for maintainability and future scalability, not necessarily immediate physical separation. Commands enforce domain behavior and invariants; queries optimize data retrieval and projection independently. Keeping one DB initially reduces complexity while preserving a migration path to split read models later without redesigning API contracts.

3. **Question**: How do you handle DbContext lifetime and threading with HotChocolate resolvers and subscriptions?

**Answer**:
I register DbContext with scoped lifetime per request/operation and avoid sharing DbContext across threads. Resolver methods receive services per-operation scope. For subscriptions, I publish immutable payload events through HotChocolate topic sender after command commit; subscription resolvers should not hold DbContext state between messages. If data enrichment is needed, I create a fresh scope per event delivery.

4. **Question**: How do you prevent invalid `EstimatedTime` formats from bypassing API validation?

**Answer**:
Validation is layered. GraphQL and command validators perform early syntactic checks for better error messages, but domain `EstimatedTime.Parse` is the authoritative validation gate. Handlers only construct domain objects using domain factories. Any invalid format is rejected by domain logic with domain-specific exceptions, guaranteeing consistency regardless of entry point.

5. **Question**: How do subscriptions scale, and what changes when moving beyond a single instance?

**Answer**:
In single-node mode, in-memory topic provider is sufficient. For scale-out, I switch HotChocolate pub/sub backend to Redis (or equivalent) so events propagate across nodes. I partition topics by `planId` to reduce unnecessary fan-out. I also add idempotent client handling and backpressure/timeout policies for burst scenarios.

---

### 5.3 Additional talking points to demonstrate senior-level judgment

- Why aggregate boundary is `Plan` and not separate `Step` aggregate (ordering invariants require consistency across all steps of a plan).
- Why parse-and-normalize duration to minutes (stable equality, straightforward persistence/indexing).
- Why keep domain independent from GraphQL/EF (testability and longevity of business rules).
- How to evolve toward event sourcing or outbox without breaking public API.

---

## 6) Detailed Step-by-Step Execution Checklist

1. Create solution/projects and set references by dependency rule:
   - Domain <- none
   - Application <- Domain
   - Infrastructure <- Application + Domain
   - Presentation.GraphQL <- Application
   - Api <- Presentation.GraphQL + Infrastructure

2. Implement domain primitives and Value Objects with exhaustive tests.

3. Implement `Plan` aggregate behavior:
   - Create plan
   - Add step (append order)
   - Remove step (re-sequence)
   - Reorder step (re-sequence)
   - Update estimated time

4. Implement application commands/queries and validators.

5. Implement EF Core DbContext, configurations, converters, migrations.

6. Implement repository and transaction behavior.

7. Add GraphQL schema, resolvers, and MediatR wiring.

8. Add subscriptions and publish events after successful command commits.

9. Add integration tests for GraphQL queries/mutations/subscriptions.

10. Add logging, error mapping, and health checks.

11. Final interview hardening:
   - Prepare architecture walkthrough narrative.
   - Prepare trade-off matrix.
   - Practice answering tough questions above with implementation references.

---

## 7) Definition of Done (Interview-Ready)

- All domain invariants are enforced and covered by tests.
- Commands and queries are separate and tested.
- GraphQL API exposes queries, mutations, and subscriptions with stable schema.
- SQLite migrations run cleanly from scratch.
- Subscription events reflect committed state only.
- Solution demonstrates clear Clean Architecture boundaries and professional naming/organization.
- Documentation and rationale are strong enough for architecture-defense discussion.

---

## 8) Risks and Mitigations

- **Risk**: Over-engineering for interview scope.
  - **Mitigation**: Keep vertical slice minimal first (create plan + add step + query), then expand.

- **Risk**: GraphQL subscription complexity consuming timeline.
  - **Mitigation**: Implement one event first (`stepAdded`), then generalize.

- **Risk**: EF mapping complexity with backing fields and Value Objects.
  - **Mitigation**: Validate mappings early with integration tests and migration smoke tests.

- **Risk**: Ambiguity in duration grammar.
  - **Mitigation**: Document strict accepted grammar and keep parser deterministic.

---

## 9) Recommended First Vertical Slice

To de-risk the implementation quickly, deliver this order first:

1. `CreatePlan` mutation + `planById` query
2. `AddStep` mutation with `EstimatedTime` parsing
3. `stepAdded` subscription
4. `reorderStep` mutation
5. Remaining mutations and optimizations

This approach proves end-to-end architecture early (Domain -> CQRS -> EF -> GraphQL -> Subscription) and gives strong interview demonstration value.
