# Plan Management System — Solution Wiki

A complete reference document covering architecture, system flows, data model, modules, and operational details.

---

## Table of Contents

1. [Solution Overview](#1-solution-overview)
2. [Architecture Diagrams](#2-architecture-diagrams)
3. [System Flow Diagrams](#3-system-flow-diagrams)
4. [Data Model](#4-data-model)
5. [Layer-by-Layer Reference](#5-layer-by-layer-reference)
6. [Request Lifecycle Examples](#6-request-lifecycle-examples)
7. [Cross-Cutting Concerns](#7-cross-cutting-concerns)
8. [Deployment & Operations](#8-deployment--operations)
9. [Testing Strategy](#9-testing-strategy)
10. [Glossary](#10-glossary)

---

## 1. Solution Overview

### Purpose
A reference implementation of a **Plan Management** system that lets users create plans, add ordered steps to them with time estimates, reorder, update, and remove steps — all through a real-time GraphQL API.

### Architectural Style
- **DDD** (Domain-Driven Design) — rich domain model with explicit invariants
- **Clean Architecture** — concentric layers with strict dependency direction
- **CQRS** (Command Query Responsibility Segregation) — separate read/write intent
- **Repository + Unit of Work** — EF Core `DbContext` serves both
- **Pub/Sub** — HotChocolate topic-based subscriptions

### Technology Stack

| Concern              | Choice                                        | Version |
|----------------------|-----------------------------------------------|---------|
| Runtime              | .NET                                          | 9.0     |
| Web framework        | ASP.NET Core                                  | 9.0     |
| GraphQL              | HotChocolate                                  | 13.9.16 |
| ORM                  | Entity Framework Core                         | 9.0     |
| Database             | SQLite (via `Microsoft.EntityFrameworkCore.Sqlite`) | 9.0 |
| Mediation            | MediatR                                       | 12.4.1  |
| Validation           | FluentValidation                              | 11.10.0 |
| Testing              | xUnit + FluentAssertions + NSubstitute        | 2.9.2 / 6.12.1 / 5.3.0 |

---

## 2. Architecture Diagrams

### 2.1 High-Level Solution Architecture

```mermaid
flowchart TB
    subgraph API["PlanManagementSystem.Api (Composition Root / Host)"]
        API1["Program.cs wires DI"]
        API2["ASP.NET Core pipeline"]
        API3["/graphql, /health endpoints"]
    end

    subgraph PG["PlanManagementSystem.Presentation.GraphQL"]
        PG1["Resolvers (Query / Mutation / Subscription)"]
        PG2["Schema types, inputs, payloads"]
        PG3["DomainExceptionErrorFilter"]
        PG4["HotChocolateTopicEventPublisher"]
    end

    subgraph INF["PlanManagementSystem.Infrastructure"]
        INF1["EF Core / AppDbContext"]
        INF2["SQLite + Migrations"]
        INF3["SystemClock"]
        INF4["Value Converters"]
    end

    subgraph APP["PlanManagementSystem.Application"]
        APP1["MediatR commands & queries"]
        APP2["Validators"]
        APP3["Pipeline Behaviors"]
        APP4["DTOs + Ports"]
    end

    subgraph DOM["PlanManagementSystem.Domain (pure, no framework deps)"]
        DOM1["Value Objects: PlanName, StepName, EstimatedTime"]
        DOM2["Aggregate: Plan"]
        DOM3["Entity: Step"]
        DOM4["Common: Entity, AggregateRoot, ValueObject, DomainException"]
    end

    API --> PG
    API --> INF
    API --> APP
    API --> DOM
    PG --> APP
    PG --> DOM
    INF --> APP
    INF --> DOM
    APP --> DOM
```
**Dependency rule:** Arrows point inward. `Domain` has zero dependencies. `Application` depends only on `Domain`. `Infrastructure` and `Presentation.GraphQL` depend on `Application` + `Domain`. `Api` references all four.

### 2.2 Project References

```mermaid
graph TD
    API["PlanManagementSystem.Api"] --> PG["Presentation.GraphQL"]
    API --> INF["Infrastructure"]
    API --> APP["Application"]
    API --> DOM["Domain"]
    PG --> APP
    PG --> DOM
    INF --> APP
    INF --> DOM
    APP --> DOM
```
### 2.3 NuGet Package Dependency Graph

```mermaid
graph LR
    subgraph DOM["Domain"]
        DOM_PKG["(no NuGet deps)"]
    end

    subgraph APP["Application"]
        APP_PKG["MediatR 12.4.1<br/>FluentValidation 11.10<br/>MS.Extensions.*"]
    end

    subgraph INF["Infrastructure"]
        INF_PKG["EF Core 9.0<br/>EF Core Sqlite 9.0<br/>HealthChecks"]
    end

    subgraph PG["Presentation.GraphQL"]
        PG_PKG["HotChocolate 13.9.16<br/>HotChocolate.Subscriptions<br/>HotChocolate.AspNetCore"]
    end

    subgraph API["Api"]
        API_PKG["HotChocolate.AspNetCore<br/>EF Core Design"]
    end

    APP --> DOM
    INF --> APP
    INF --> DOM
    PG --> APP
    PG --> DOM
    API --> PG
    API --> INF
```
### 2.4 Domain Model (Class Diagram)

```mermaid
classDiagram
    class AggregateRoot~Guid~ {
        <<abstract>>
    }
    class Entity~Guid~ {
        <<abstract>>
        +Guid Id
    }

    class Plan {
        -Guid Id
        -PlanName Name
        -DateTimeOffset CreatedAt
        -List~Step~ _steps
        +IReadOnlyCollection~Step~ Steps
        +Create(name, clock)$
        +Rename(newName)
        +AddStep(name, estTime) Step
        +RemoveStep(stepId)
        +RenameStep(stepId, newName)
        +ReorderStep(stepId, newOrder)
        +UpdateStepEstimatedTime(...)
    }

    class Step {
        -Guid Id
        -StepName Name
        -EstimatedTime EstimatedTime
        -int Order
        +AssignOrder(int) <<internal>>
        +Rename(StepName) <<internal>>
        +ChangeEstimatedTime(EstimatedTime) <<internal>>
    }

    class PlanName {
        <<value object>>
        +string Value
        +Create(string)$ PlanName
        -MinLength = 3
        -MaxLength = 100
    }

    class StepName {
        <<value object>>
        +string Value
        +Create(string)$ StepName
        -MinLength = 3
        -MaxLength = 100
    }

    class EstimatedTime {
        <<value object>>
        +int TotalMinutes
        +string Display
        +Parse(string)$ EstimatedTime
        +FromMinutes(int)$ EstimatedTime
        -Min = 1, Max = 479
    }

    AggregateRoot <|-- Entity
    AggregateRoot <|-- Plan
    Entity <|-- Step
    Plan "1" o-- "*" Step : contains
    Plan --> PlanName
    Plan --> "*" Step : _steps
    Step --> StepName
    Step --> EstimatedTime
```
### 2.5 Application Layer Components

```mermaid
graph TB
    subgraph APP["PlanManagementSystem.Application"]
        subgraph PORTS["Ports (Abstractions/)"]
            P1["IApplicationDbContext<br/>IPlanRepository<br/>IEventPublisher<br/>IIntegrationEvent"]
        end

        subgraph HANDLERS["MediatR Handlers"]
            H1["Commands:<br/>CreatePlan<br/>AddStep<br/>ReorderStep<br/>UpdateStepEstimatedTime<br/>RemoveStep<br/>RenamePlan"]
            H2["Queries:<br/>GetPlanById<br/>GetPlans"]
        end

        subgraph VAL["Validators"]
            V1["CreatePlanCommandValidator"]
            V2["AddStepCommandValidator"]
            V3["ReorderStepCommandValidator"]
            V4["UpdateStepEstimatedTimeCommandValidator"]
        end

        subgraph BEH["Pipeline Behaviors"]
            B1["LoggingBehavior"]
            B2["ValidationBehavior"]
        end

        subgraph DTO["DTOs & Events"]
            D1["PlanDto<br/>StepDto"]
            D2["PlanCreatedIntegrationEvent<br/>StepAddedIntegrationEvent<br/>StepReorderedIntegrationEvent<br/>StepEstimatedTimeUpdatedIntegrationEvent<br/>StepRemovedIntegrationEvent"]
        end
    end

    H1 --> PORTS
    H2 --> PORTS
    H1 --> VAL
    BEH --> H1
    BEH --> H2
    H1 --> DTO
    H2 --> DTO
```
### 2.6 Infrastructure Layer

```mermaid
graph TB
    subgraph INF["PlanManagementSystem.Infrastructure"]
        subgraph PERS["Persistence"]
            PE1["AppDbContext (DbContext)<br/>implements IApplicationDbContext<br/>implements IPlanRepository"]
            PE2["AppDbContextDesignTimeFactory"]
        end

        subgraph CFG["Configurations"]
            C1["PlanConfiguration<br/>table Plans, FK cascade,<br/>backing-field access on Steps"]
            C2["StepConfiguration<br/>table Steps, indexes,<br/>IX_Steps_PlanId, IX_Steps_PlanId_Order"]
        end

        subgraph CONV["Value Converters"]
            V1["PlanNameValueConverter<br/>PlanName ↔ string"]
            V2["StepNameValueConverter<br/>StepName ↔ string"]
            V3["EstimatedTimeValueConverter<br/>EstimatedTime ↔ int"]
        end

        subgraph SVC["Services"]
            S1["SystemClock<br/>implements IClock"]
        end

        MIG["Migrations/InitialCreate<br/>(generated)"]
    end

    PE1 --> C1
    PE1 --> C2
    PE1 --> CONV
```
### 2.7 Presentation.GraphQL Layer

```mermaid
graph TB
    subgraph PG["Presentation.GraphQL"]
        subgraph RES["Resolvers"]
            R1["Query<br/>GetPlans<br/>GetPlanById"]
            R2["Mutation<br/>CreatePlan, AddStep, ReorderStep,<br/>UpdateStepEstimatedTime, RemoveStep"]
            R3["Subscription<br/>PlanCreated<br/>StepAdded<br/>StepReordered<br/>StepEstimatedTimeUpdated<br/>StepRemoved"]
        end

        subgraph SCHEMA["Schema"]
            S1["Object Types:<br/>PlanView, StepView, EstimatedTimeView"]
            S2["Inputs:<br/>CreatePlanInput, AddStepInput,<br/>ReorderStepInput, UpdateStepEstimatedTimeInput,<br/>RemoveStepInput"]
            S3["Mutation Payloads:<br/>CreatePlanPayload, AddStepPayload,<br/>ReorderStepPayload, UpdateStepEstimatedTimePayload,<br/>RemoveStepPayload"]
            S4["Event Payloads:<br/>StepAddedEvent, StepReorderedEvent,<br/>StepEstimatedTimeUpdatedEvent, StepRemovedEvent"]
        end

        subgraph SUPPORT["Support"]
            SU1["DomainExceptionErrorFilter<br/>→ VALIDATION_ERROR / NOT_FOUND / CONFLICT"]
            SU2["HotChocolateTopicEventPublisher<br/>implements IEventPublisher"]
            SU3["TopicNames constants:<br/>PlanCreated,<br/>StepAdded:{planId}, etc."]
        end
    end

    RES --> SCHEMA
    R2 --> SU2
    R1 --> SU1
    R3 --> SU3
```
---

## 3. System Flow Diagrams

### 3.1 End-to-End Mutation Flow (addStep)

```mermaid
sequenceDiagram
    autonumber
    participant Client as Browser (Banana Cake Pop)
    participant Pipeline as ASP.NET Core Pipeline
    participant HC as HotChocolate
    participant Mutation as Mutation.AddStep
    participant Mediator as MediatR Pipeline
    participant LB as LoggingBehavior
    participant VB as ValidationBehavior
    participant Handler as AddStepCommandHandler
    participant DB as AppDbContext (SQLite)
    participant Pub as HotChocolateTopicEventPublisher
    participant Sender as ITopicEventSender
    participant Sub as WebSocket Subscribers

    Client->>Pipeline: POST /graphql {mutation addStep}
    Pipeline->>HC: CORS → WebSockets → HttpPostMiddleware
    HC->>HC: Parse & validate query
    HC->>Mutation: Resolve AddStep field
    Mutation->>Mediator: mediator.Send(AddStepCommand)
    Mediator->>LB: Handle(command, next)
    LB->>LB: Log "Handling AddStepCommand"
    LB->>VB: next()
    VB->>VB: FluentValidation checks pass
    VB->>Handler: next()
    Handler->>DB: Plans.GetByIdAsync(planId)
    DB-->>Handler: Plan aggregate + Steps
    Handler->>Handler: StepName.Create(name)
    Handler->>Handler: EstimatedTime.Parse("1h 30m")
    Handler->>Handler: plan.AddStep(name, et) → Order = N+1
    Handler->>DB: SaveChangesAsync → INSERT INTO Steps
    Handler->>Pub: PublishAsync(StepAddedIntegrationEvent)
    Pub->>Sender: SendAsync("StepAdded:{planId}", StepAddedEvent)
    Sender->>Sub: Notify all subscribers on topic
    Handler-->>Mediator: Return AddStepResult
    Mediator-->>Mutation: Return AddStepResult
    Mutation->>HC: Map to AddStepPayload
    HC-->>Client: JSON { data, errors }
```
### 3.2 WebSocket Subscription Lifecycle

```mermaid
sequenceDiagram
    autonumber
    participant Client
    participant Server as HotChocolate Server
    participant Sub as Subscription.OnStepAdded
    participant Receiver as ITopicEventReceiver
    participant Sender as ITopicEventSender
    participant Handler as Command Handler

    Client->>Server: WS upgrade /graphql<br/>Sec-WebSocket-Protocol: graphql-transport-ws
    Server-->>Client: 101 Switching Protocols
    Client->>Server: { type: "connection_init" }
    Server-->>Client: { type: "connection_ack" }
    Client->>Server: { type: "subscribe", id: "1",<br/>payload: { query: "subscription {<br/>stepAdded(planId) { ... } }" } }
    Server->>Sub: Resolve OnStepAdded(planId, receiver)
    Sub->>Receiver: SubscribeAsync("StepAdded:{planId}")
    Receiver-->>Sub: ISourceStream
    Note over Sub,Handler: --- Later, mutation fires ---
    Handler->>Sender: SendAsync("StepAdded:{planId}", payload)
    Sender-->>Server: Notify stream
    Server->>Client: { type: "next", id: "1", payload: { data } }
    Client->>Server: { type: "complete", id: "1" }
    Server->>Sub: stream.Dispose()
```
### 3.3 Aggregate Mutation Flow (Reorder)

```mermaid
flowchart TD
    A["User: reorderStep(planId=X, stepId=C, newOrder=1)"] --> B["Plan loaded from DB"]
    B --> C{"Preconditions<br/>newOrder ∈ [1, count]<br/>step C exists?"}
    C -- No --> ERR["Throw DomainException"]
    C -- Yes --> D["_steps.Remove(C)"]
    D --> E["_steps.Insert(0, C)"]
    E --> F["Resequence(): assign 1..N<br/>C.Order=1, A.Order=2, B.Order=3"]
    F --> G["EF change tracker: 3 modified Steps"]
    G --> H["SaveChangesAsync → 3x UPDATE"]
    H --> I["Publish StepReorderedIntegrationEvent"]
    I --> J["ITopicEventSender → topic<br/>StepReordered:{planId}"]
    J --> K["All WebSocket subscribers notified"]
```
### 3.4 EF Core Materialization with Value Converters

```mermaid
flowchart LR
    subgraph DB["SQLite Row"]
        DB1["Id = 'guid-string'<br/>Name = 'Sprint 42'<br/>CreatedAt = '2026-...'"]
    end

    subgraph CONV["Value Converters"]
        C1["Guid ↔ string"]
        C2["PlanName ↔ string"]
        C3["DateTimeOffset ↔ string (ISO 8601)"]
        C4["StepName ↔ string"]
        C5["EstimatedTime ↔ int"]
    end

    subgraph DOM["Domain Object"]
        D1["Plan<br/>Id = Guid<br/>Name = PlanName { Value = 'Sprint 42' }<br/>CreatedAt = DateTimeOffset"]
        D2["Step<br/>EstimatedTime = EstimatedTime {<br/>TotalMinutes = 90,<br/>Display = '1h 30m' }"]
    end

    DB1 <--> C1
    DB1 <--> C2
    DB1 <--> C3
    D2 <--> C5

    DB1 --> CONV
    CONV --> DOM
```
### 3.5 Error Mapping Flow

```mermaid
flowchart TD
    A["Domain layer throws<br/>DomainException('abc invalid...')"]
    A --> B["Bubbles through<br/>Application handler → MediatR pipeline"]
    B --> C["HotChocolate catches<br/>creates IError:<br/>Message='Unexpected Execution Error'<br/>Exception=DomainException<br/>Path=['addStep']"]
    C --> D["DomainExceptionErrorFilter.OnError(error)"]
    D --> E{"Walk exception chain<br/>find DomainException?"}
    E -- No --> F["Return original error"]
    E -- Yes --> G["Build new error:<br/>Message=domain.Message<br/>Code=Classify(message)<br/>Path, Location preserved"]
    G --> H["Final GraphQL response:<br/>errors[0].message = 'abc invalid...'<br/>errors[0].extensions.code = 'VALIDATION_ERROR'"]
```
### 3.6 Test Pyramid

```mermaid
graph TB
    subgraph TIP["Test Pyramid"]
        A["🔺 IntegrationTests: 14<br/>WebApplicationFactory<Program><br/>Full HTTP → GraphQL → DB<br/>Error mapping via response"]
        B["▶ ApplicationTests: 20<br/>Mocked IPlanRepository,<br/>IEventPublisher, IClock<br/>Pipeline behavior tests"]
        C["◀ DomainTests: 92<br/>Pure, no I/O<br/>Value objects + aggregate behavior"]
    end

    A --- B
    B --- C
```
---

## 4. Data Model

### 4.1 Entity-Relationship Diagram

```mermaid
erDiagram
    PLANS ||--o{ STEPS : "has"
    PLANS {
        TEXT Id PK
        TEXT Name "NOT NULL"
        TEXT CreatedAt "NOT NULL"
    }
    STEPS {
        TEXT Id PK
        TEXT PlanId FK "ON DELETE CASCADE"
        TEXT Name "NOT NULL"
        INTEGER Order "NOT NULL"
        INTEGER EstimatedMinutes "NOT NULL"
    }
```
**Indexes:**
- `IX_Plans_Name` on `Plans(Name)`
- `IX_Steps_PlanId` on `Steps(PlanId)`
- `IX_Steps_PlanId_Order` on `Steps(PlanId, Order)`

### 4.2 Value Object → Column Mapping

| Value Object    | Domain Representation      | DB Column Type   | Converter                          |
|-----------------|---------------------------|------------------|------------------------------------|
| `PlanName`      | `string Value` (trimmed)   | `TEXT NOT NULL`  | `PlanNameValueConverter`           |
| `StepName`      | `string Value` (trimmed)   | `TEXT NOT NULL`  | `StepNameValueConverter`           |
| `EstimatedTime` | `int TotalMinutes` (1–479) | `INTEGER`        | `EstimatedTimeValueConverter`      |
| `Guid` (Id)     | `Guid`                    | `TEXT`           | EF Core built-in                   |
| `DateTimeOffset`| `DateTimeOffset`          | `TEXT`           | EF Core built-in (ISO 8601)        |

### 4.3 Invariants Enforced by Domain

```mermaid
graph LR
    subgraph DOM["Domain Layer"]
        V1["PlanName.Create<br/>length 3-100, trimmed"]
        V2["StepName.Create<br/>length 3-100, trimmed"]
        V3["EstimatedTime.Parse<br/>strict grammar"]
        V4["EstimatedTime.FromMinutes<br/>0 < min < 480"]
        A1["Plan.Resequence<br/>contiguous positive integers"]
        A2["Plan.ReorderStep precondition<br/>newOrder ∈ [1, count]"]
        A3["Plan.FindStepOrThrow<br/>step belongs to plan"]
    end

    subgraph DB["DB"]
        D1["Unique index on (PlanId, Order) was REMOVED<br/>(circular dependency on multi-step reorder)<br/>Domain Resequence() guarantees uniqueness"]
    end

    DOM -.->|"compensates for"| DB
```
| Invariant                          | Enforced By                            |
|------------------------------------|----------------------------------------|
| Plan name length 3-100 (trimmed)   | `PlanName.Create(value)` factory       |
| Step name length 3-100 (trimmed)   | `StepName.Create(value)` factory       |
| EstimatedTime parses strict grammar| `EstimatedTime.Parse(input)`           |
| EstimatedTime ∈ (0, 480) minutes   | `EstimatedTime.FromMinutes(int)`       |
| Plan steps have contiguous Orders   | `Plan.Resequence()` after any mutation |
| Step names are non-null/empty      | `StepName.Create` + FluentValidation   |
| Steps belong to a plan             | `Plan.FindStepOrThrow(stepId)`          |
| Reorder range ∈ [1, count]         | `Plan.ReorderStep` precondition check   |

---

## 5. Layer-by-Layer Reference

### 5.1 Domain Layer (`PlanManagementSystem.Domain`)

**Purpose:** Pure business model. No framework dependencies.

#### Common primitives (`Common/`)
- `ValueObject.cs` — base class with structural equality (`Equals`, `GetHashCode`, `==`, `!=`)
- `Entity<TId>.cs` — base entity with Id-based equality
- `AggregateRoot<TId>.cs` — marker for aggregate roots (extends `Entity<TId>`)
- `DomainException.cs` — domain rule violation
- `Guard.cs` — argument validation helpers (e.g., `Guard.AgainstNullOrWhiteSpace`)

#### Abstractions (`Abstractions/`)
- `IClock.cs` — abstracts time so domain logic can be deterministic in tests

#### Plans (`Plans/`)
- `PlanName.cs` — VO with `Create(string)` factory, length 3-100
- `StepName.cs` — VO with `Create(string)` factory, length 3-100
- `EstimatedTime.cs` — VO with `Parse(string)` and `FromMinutes(int)`, strict grammar
- `Step.cs` — entity with private constructor + `Step.Create(name, et)` factory, `internal` mutation methods (only callable from aggregate)
- `Plan.cs` — aggregate root, controls `Step` lifecycle through public methods

### 5.2 Application Layer (`PlanManagementSystem.Application`)

**Purpose:** Use cases (commands/queries), orchestration, validation, DTOs, ports.

#### Abstractions
- `IApplicationDbContext` — exposes `IPlanRepository` and `SaveChangesAsync`
- `IPlanRepository` — `GetByIdAsync`, `GetAllAsync`, `ExistsByNameAsync`, `Add`
- `IEventPublisher` — `PublishAsync(IIntegrationEvent)`
- `IIntegrationEvent` — marker with `EventId`, `OccurredAt`

#### DTOs
- `PlanDto(Id, Name, CreatedAt, Steps[])` — read model
- `StepDto(Id, Name, Order, TotalMinutes, Display)` — read model

#### Commands (write intent)
- `CreatePlanCommand(Name)` → `PlanDto`
- `AddStepCommand(PlanId, Name, EstimatedTime)` → `AddStepResult(Plan, Step)`
- `ReorderStepCommand(PlanId, StepId, NewOrder)` → `PlanDto`
- `UpdateStepEstimatedTimeCommand(PlanId, StepId, EstimatedTime)` → `UpdateStepEstimatedTimeResult(Plan, Step)`
- `RemoveStepCommand(PlanId, StepId)` → `RemoveStepResult(Plan, RemovedStepId)`
- `RenamePlanCommand(PlanId, Name)` → `PlanDto`

#### Queries (read intent)
- `GetPlanByIdQuery(PlanId)` → `PlanDto?`
- `GetPlansQuery()` → `IReadOnlyList<PlanDto>`

#### Validators (FluentValidation)
- `CreatePlanCommandValidator` — name not null/empty
- `AddStepCommandValidator` — planId, name, estTime not null/empty
- `ReorderStepCommandValidator` — all not empty, newOrder > 0
- `UpdateStepEstimatedTimeCommandValidator` — all not null/empty

#### Pipeline Behaviors (MediatR)
- `LoggingBehavior<TRequest, TResponse>` — logs start/end with elapsed ms
- `ValidationBehavior<TRequest, TResponse>` — runs FluentValidation, throws `ValidationException`

#### Integration Events
- `PlanCreatedIntegrationEvent(Plan)`
- `StepAddedIntegrationEvent(PlanId, Step)`
- `StepReorderedIntegrationEvent(Plan)`
- `StepEstimatedTimeUpdatedIntegrationEvent(PlanId, Step)`
- `StepRemovedIntegrationEvent(PlanId, RemovedStepId, Plan)`

#### DI
- `DependencyInjection.AddApplication(IServiceCollection)` registers MediatR with behaviors and all validators

### 5.3 Infrastructure Layer (`PlanManagementSystem.Infrastructure`)

**Purpose:** EF Core, SQLite, repository, system clock, migrations.

#### Persistence
- `AppDbContext` — DbContext + `IApplicationDbContext` + `IPlanRepository` (single instance per scope)
- `AppDbContextDesignTimeFactory` — for `dotnet ef` CLI

#### Configurations
- `PlanConfiguration` — table mapping, value converter for `PlanName`, backing-field access on `Steps` navigation, cascade delete
- `StepConfiguration` — table mapping, value converters, indexes `IX_Steps_PlanId` and `IX_Steps_PlanId_Order`

#### Value Converters
- `PlanNameValueConverter` — `PlanName ↔ string`
- `StepNameValueConverter` — `StepName ↔ string`
- `EstimatedTimeValueConverter` — `EstimatedTime ↔ int` (TotalMinutes)

#### Services
- `SystemClock` — implements `IClock`, returns `DateTimeOffset.UtcNow`

#### Migrations
- `Migrations/InitialCreate` — creates `Plans` and `Steps` tables, all indexes, FK cascade

#### DI
- `DependencyInjection.AddInfrastructure(connectionString)` registers `AppDbContext`, ports, `IClock`, health checks

### 5.4 Presentation.GraphQL Layer

**Purpose:** GraphQL schema, resolvers, types, subscriptions, error mapping.

#### Resolvers
- `Query` — `GetPlans`, `GetPlanById`
- `Mutation` — `CreatePlan`, `AddStep`, `ReorderStep`, `UpdateStepEstimatedTime`, `RemoveStep`
- `Subscription` — `OnPlanCreated`, `OnStepAdded`, `OnStepReordered`, `OnStepEstimatedTimeUpdated`, `OnStepRemoved`

#### Schema types
- `PlanView`, `StepView`, `EstimatedTimeView` — GraphQL object types
- Input types: `CreatePlanInput`, `AddStepInput`, `ReorderStepInput`, `UpdateStepEstimatedTimeInput`, `RemoveStepInput`
- Mutation payloads: `CreatePlanPayload`, `AddStepPayload`, `ReorderStepPayload`, `UpdateStepEstimatedTimePayload`, `RemoveStepPayload`
- Event payloads: `StepAddedEvent`, `StepReorderedEvent`, `StepEstimatedTimeUpdatedEvent`, `StepRemovedEvent`

#### Services
- `HotChocolateTopicEventPublisher` — implements `IEventPublisher`, switches on event type and calls `ITopicEventSender.SendAsync(topic, payload)`
- `DomainExceptionErrorFilter` — maps domain exceptions to GraphQL error `code` extensions

#### DI
- `DependencyInjection.AddPresentation(IServiceCollection)` configures `AddGraphQLServer()` with all types, `AddInMemorySubscriptions()`, `AddErrorFilter<DomainExceptionErrorFilter>()`

### 5.5 API Layer (`PlanManagementSystem.Api`)

**Purpose:** Composition root.

- `Program.cs` — wires Application + Infrastructure + Presentation DI, applies migrations, maps endpoints
- `appsettings.json` — `ConnectionStrings:DefaultConnection`, `Database:ApplyMigrationsOnStartup`, logging
- `appsettings.Development.json` — elevated logging
- `Properties/launchSettings.json` — `http://localhost:5000` in Development

---

## 6. Request Lifecycle Examples

### 6.1 POST /graphql (HTTP mutation addStep)

```mermaid
sequenceDiagram
    participant Client
    participant Kestrel
    participant HC as HotChocolate
    participant Resolver as Mutation.AddStep
    participant MediatR
    participant Handler
    participant DB as SQLite
    participant Publisher as HotChocolateTopicEventPublisher
    participant Subs as WebSocket Subs

    Client->>Kestrel: POST /graphql {mutation}
    Kestrel->>HC: CORS, WebSockets middleware
    HC->>HC: Parse & validate schema
    HC->>Resolver: Resolve AddStep field
    Resolver->>MediatR: Send(AddStepCommand)
    MediatR->>MediatR: LoggingBehavior, ValidationBehavior
    MediatR->>Handler: Invoke
    Handler->>DB: Plans.GetByIdAsync(planId)
    DB-->>Handler: Plan + Steps
    Handler->>Handler: StepName.Create(name)
    Handler->>Handler: EstimatedTime.Parse("1h 30m")
    Handler->>Handler: plan.AddStep(name, et)
    Handler->>DB: SaveChangesAsync → INSERT Steps
    Handler->>Publisher: PublishAsync(StepAddedIntegrationEvent)
    Publisher->>Subs: SendAsync "StepAdded:{planId}"
    Handler-->>MediatR: AddStepResult
    MediatR-->>Resolver: AddStepResult
    Resolver->>HC: Map to AddStepPayload
    HC-->>Client: JSON response
```
### 6.2 GET /health

```mermaid
sequenceDiagram
    participant Client
    participant HC as HealthCheck Middleware
    participant EF as EF Core Health Check
    participant DB as SQLite

    Client->>HC: GET /health
    HC->>EF: AddDbContextCheck<AppDbContext>
    EF->>DB: SELECT 1
    DB-->>EF: ok
    EF-->>HC: Healthy
    HC-->>Client: 200 OK "Healthy"
```
### 6.3 WebSocket subscription to stepAdded

```mermaid
sequenceDiagram
    participant Client
    participant Server as HotChocolate
    participant Sub as Subscription.OnStepAdded
    participant Receiver as ITopicEventReceiver
    participant Sender as ITopicEventSender
    participant Mut as AddStepCommandHandler

    Client->>Server: WS upgrade /graphql<br/>graphql-transport-ws
    Server-->>Client: 101 Switching Protocols
    Client->>Server: connection_init
    Server-->>Client: connection_ack
    Client->>Server: subscribe (id=1, query stepAdded)
    Server->>Sub: Resolve OnStepAdded
    Sub->>Receiver: SubscribeAsync("StepAdded:{planId}")
    Receiver-->>Sub: ISourceStream
    Note over Sub,Mut: --- later ---
    Mut->>Sender: SendAsync("StepAdded:{planId}", payload)
    Sender-->>Server: Notify stream
    Server->>Client: next (id=1, payload.data)
    Client->>Server: complete (id=1)
    Server->>Sub: stream.Dispose()
```
---

## 7. Cross-Cutting Concerns

### 7.1 Logging
```mermaid
graph LR
    A["Request arrives"] --> B["LoggingBehavior:<br/>Log 'Handling X'"]
    B --> C["ValidationBehavior"]
    C --> D["Handler executes"]
    D --> E{"Success?"}
    E -- Yes --> F["Log 'Handled X in Yms' (Info)"]
    E -- No --> G["Log 'Error handling X' (Error)"]
```
- `LoggingBehavior` emits `Information` for start/end and `Error` for failures with elapsed milliseconds
- EF Core logs at `Warning` (production) / `Information` (development)
- ASP.NET Core logs at `Warning` (production) / `Information` (development)

### 7.2 Validation
```mermaid
graph LR
    A["Request input"] --> B["FluentValidation<br/>(not null, not empty)"]
    B --> C["Domain factory<br/>(semantic rules)"]
    C --> D{"Valid?"}
    D -- No --> E["DomainException → GraphQL<br/>VALIDATION_ERROR"]
    D -- Yes --> F["Handler proceeds"]
```
- Two-stage: FluentValidation for shape (not null, not empty), domain factory for semantics (length range, grammar, value range)
- Domain validation always wins — even if a malicious caller bypasses validators, the domain rejects invalid data

### 7.3 Error Handling
- Domain exceptions thrown anywhere are translated to GraphQL errors with explicit `code`
- Code classification:
  - `NOT_FOUND` — exception message contains "not found"
  - `CONFLICT` — message contains "out of range", "duplicate", or "conflict"
  - `VALIDATION_ERROR` — everything else

### 7.4 Transactions
- EF Core `SaveChangesAsync` wraps all changes in a transaction (SQLite default)
- Each handler does a single SaveChanges per request → atomic
- Cross-aggregate transactions would need explicit `BeginTransaction` (currently not used)

### 7.5 Concurrency
- Per-scope, per-aggregate serialization: only one DbContext loads/modifies a given Plan at a time
- SQLite file-level locking serializes across processes
- No optimistic concurrency token configured — relies on aggregate invariants

### 7.6 Health
- `/health` endpoint via `app.MapHealthChecks(...)`
- Checks DB connectivity via `AddDbContextCheck<AppDbContext>(...)`

---

## 8. Deployment & Operations

### 8.1 Build & Run

```powershell
# Restore + build (warnings-as-errors enforced)
dotnet build

# Run all tests (3 projects, 126 tests total)
dotnet test

# Run the API
dotnet run --project src/PlanManagementSystem.Api
# Listens on http://localhost:5000
# /graphql, /graphql?sdl (Banana Cake Pop), /health
```

### 8.2 Configuration

`appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=plans.db"
  },
  "Database": {
    "ApplyMigrationsOnStartup": true
  },
  "Logging": { ... },
  "AllowedHosts": "*"
}
```

Override via environment variables:
```
ConnectionStrings__DefaultConnection=Data Source=/var/data/plans.db
Database__ApplyMigrationsOnStartup=false
ASPNETCORE_ENVIRONMENT=Production
```

### 8.3 Migration Management

```powershell
# Add a new migration (after changing domain/infrastructure)
dotnet ef migrations add <Name> `
  --project src/PlanManagementSystem.Infrastructure `
  --startup-project src/PlanManagementSystem.Infrastructure `
  --output-dir Persistence/Migrations

# Apply migrations explicitly
dotnet ef database update `
  --project src/PlanManagementSystem.Infrastructure `
  --startup-project src/PlanManagementSystem.Api

# Remove last migration
dotnet ef migrations remove --project src/PlanManagementSystem.Infrastructure
```

### 8.4 Deployment Options

**Option A — Direct publish:**
```powershell
dotnet publish src/PlanManagementSystem.Api -c Release -o ./publish
# Deploy ./publish to host (systemd, Windows Service, etc.)
```

**Option B — Container:**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/PlanManagementSystem.Api -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PlanManagementSystem.Api.dll"]
```

### 8.5 Known Operational Gaps

| Gap                                   | Workaround                                              |
|---------------------------------------|---------------------------------------------------------|
| Subscriptions single-process only     | Swap `AddInMemorySubscriptions()` for Redis provider    |
| No auth                               | Add `Microsoft.AspNetCore.Authentication.JwtBearer`     |
| Wide-open CORS                        | Restrict origins in production                          |
| No rate limiting                      | Add `Microsoft.AspNetCore.RateLimiting`                 |
| SQLite file-level lock                | Migrate to PostgreSQL for higher concurrency            |
| No pagination on `plans` query        | Add cursor-based pagination                             |

---

## 9. Testing Strategy

### 9.1 Test Counts

```mermaid
pie title Test Distribution (126 total)
    "DomainTests" : 92
    "ApplicationTests" : 20
    "IntegrationTests" : 14
```
| Project                                | Tests | Framework                          |
|----------------------------------------|-------|------------------------------------|
| PlanManagementSystem.Domain.Tests      | 92    | xUnit + FluentAssertions + NSubstitute |
| PlanManagementSystem.Application.Tests | 20    | xUnit + FluentAssertions + NSubstitute |
| PlanManagementSystem.IntegrationTests  | 14    | xUnit + FluentAssertions + WebApplicationFactory |
| **Total**                              | **126**|                                    |

### 9.2 Domain Tests (92)

```mermaid
graph LR
    A["PlanNameTests<br/>8 tests"]
    B["StepNameTests<br/>5 tests"]
    C["EstimatedTimeTests<br/>4 tests"]
    D["PlanAggregateTests<br/>12 tests"]
    E["+ 63 parameterized cases"]
    A --- B
    B --- C
    C --- D
    D --- E
```
- **`PlanNameTests`** — valid creation, null/empty/short/long rejection, equality, ToString
- **`StepNameTests`** — valid creation, null/empty/short/long rejection, equality
- **`EstimatedTimeTests`** — valid parse, invalid parse, FromMinutes range, Display formatting, equality
- **`PlanAggregateTests`** — Create, AddStep, RemoveStep (resequencing), ReorderStep, RenameStep, UpdateStepEstimatedTime, edge cases (unknown id, empty plan, invalid order)

### 9.3 Application Tests (20)

- **`CreatePlanCommandHandlerTests`** (3) — happy path, event publication, invalid input
- **`AddStepCommandHandlerTests`** (4) — append, event publication, missing plan, invalid estimate
- **`ReorderStepCommandHandlerTests`** (2) — resequence, missing plan
- **`PipelineBehaviorTests`** (5) — ValidationBehavior (with/without validators, valid/invalid), LoggingBehavior (success/error)
- **`MutationRollbackTests`** (2) — failed validation doesn't persist, failed handler doesn't publish
- Plus more

### 9.4 Integration Tests (14)

- **`SqliteMappingTests`** (5) — Plan/Step round-trip, cascading delete, reordering persistence
- **`GraphQLIntegrationTests`** (9) — End-to-end via `WebApplicationFactory<Program>`: createPlan, addStep, reorderStep, updateStepEstimatedTime, removeStep, error mapping (VALIDATION_ERROR, NOT_FOUND), health check

### 9.5 Running Tests

```powershell
# All
dotnet test

# One project
dotnet test tests/PlanManagementSystem.Domain.Tests

# Filter by name
dotnet test --filter "FullyQualifiedName~EstimatedTime"

# With coverage (requires coverlet)
dotnet test --collect:"XPlat Code Coverage"
```

---

## 10. Glossary

| Term                 | Definition                                                                 |
|----------------------|----------------------------------------------------------------------------|
| **Aggregate Root**   | The entry point entity of an aggregate; the only object with a global id reachable from outside |
| **Value Object**     | Immutable object defined by its attributes, not its identity               |
| **CQRS**             | Command Query Responsibility Segregation — separating read and write intent |
| **MediatR**          | In-process messaging library; decouples request senders from handlers      |
| **Pipeline Behavior**| MediatR cross-cutting concern middleware (logging, validation, etc.)       |
| **Repository**       | Abstraction over a data store; domain-friendly queries only                |
| **Unit of Work**     | Tracks changes to entities and commits them atomically (EF Core's DbContext)|
| **Pub/Sub**          | Publishers emit events; subscribers receive them without knowing each other |
| **Topic**            | Named channel in a pub/sub system (e.g., `StepAdded:{planId}`)            |
| **Value Converter** | EF Core mechanism for mapping between domain types and DB column types    |
| **Backing Field**    | A private field that EF Core maps directly when no public setter exists    |
| **Optimistic Concurrency** | Detecting concurrent writes via a version token rather than locking |
| **Error Filter**     | HotChocolate middleware that transforms errors before they're sent to clients |
| **In-memory Topic**  | HotChocolate pub/sub backend for single-process deployments              |
| **graphql-transport-ws** | WebSocket subprotocol standardized for GraphQL subscriptions           |
| **Banana Cake Pop**  | HotChocolate's built-in GraphQL IDE                                       |

---

*Last updated: 2026-07-06*