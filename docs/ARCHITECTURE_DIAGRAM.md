# Architecture Diagrams

---

## 1. Layer Dependencies

Shows which layers know about which other layers (inward dependency rule).

```mermaid
graph LR
    Api["Store003Api.Api\n─────────────\nControllers\nMiddleware\nSettings\nProgram.cs"]
    Infra["Store003Api.Infrastructure\n─────────────\nEF Core / PostgreSQL\nRepositories\nServices\nAuditInterceptor"]
    App["Store003Api.Application\n─────────────\nMediator\nBehaviors\nHandlers\nAbstractions\nValidators"]
    Domain["Store003Api.Domain\n─────────────\nEntities\nPrimitives\nRepository Interfaces\nDomain Events"]

    Api -->|depends on| Infra
    Api -->|depends on| App
    Infra -->|depends on| App
    Infra -->|depends on| Domain
    App -->|depends on| Domain

    style Domain fill:#2d6a4f,color:#fff,stroke:#1b4332
    style App    fill:#1d3557,color:#fff,stroke:#0d1b2a
    style Infra  fill:#457b9d,color:#fff,stroke:#1d3557
    style Api    fill:#e63946,color:#fff,stroke:#9d0208
```

---

## 2. Request Flow — Command (Write Operation)

Full flow of an HTTP request that mutates state, from the controller down to the database.

```mermaid
sequenceDiagram
    participant Client
    participant Controller
    participant Mediator
    participant LoggingBehavior
    participant ValidationBehavior
    participant Validator
    participant Handler
    participant Repository
    participant UnitOfWork
    participant AuditInterceptor
    participant DomainEventDispatcher
    participant EventHandler
    participant PostgreSQL

    Client->>Controller: POST /api/v1/products
    Controller->>Mediator: Send(CreateProductCommand)

    rect rgb(30, 50, 80)
        Note over Mediator,Handler: Pipeline
        Mediator->>LoggingBehavior: Handle(request, next)
        Note over LoggingBehavior: Log request + user + start timer

        LoggingBehavior->>ValidationBehavior: next()
        ValidationBehavior->>Validator: ValidateAsync(request)

        alt Validation fails
            Validator-->>ValidationBehavior: failures
            ValidationBehavior-->>Controller: throw ValidationException
            Controller-->>Client: 400 ValidationProblemDetails
        else Validation passes
            Validator-->>ValidationBehavior: valid
            ValidationBehavior->>Handler: next()
        end
    end

    rect rgb(20, 60, 40)
        Note over Handler,PostgreSQL: Business Logic + Persistence
        Handler->>Repository: AddAsync(product)
        Handler->>UnitOfWork: SaveChangesAsync()

        UnitOfWork->>AuditInterceptor: SavingChangesAsync()
        Note over AuditInterceptor: Set CreatedAt via IDateTimeProvider\nSet ChangedBy via ICurrentUserService\nCapture audit trail
        AuditInterceptor-->>UnitOfWork: OK

        UnitOfWork->>PostgreSQL: INSERT products + audit_entries
        PostgreSQL-->>UnitOfWork: OK

        UnitOfWork->>DomainEventDispatcher: DispatchAsync(ProductCreatedEvent)
        DomainEventDispatcher->>EventHandler: Handle(event)
        EventHandler-->>DomainEventDispatcher: OK
        DomainEventDispatcher-->>UnitOfWork: OK
    end

    UnitOfWork-->>Handler: rows affected
    Handler-->>LoggingBehavior: Result.Success(productId)
    Note over LoggingBehavior: Log elapsed ms
    LoggingBehavior-->>Controller: Result.Success(productId)

    Controller->>Controller: result.Match(onSuccess, HandleFailure)
    Controller-->>Client: 201 Created { id }
```

---

## 3. Request Flow — Query (Read Operation)

Flow of a paginated read request.

```mermaid
sequenceDiagram
    participant Client
    participant Controller
    participant Mediator
    participant LoggingBehavior
    participant ValidationBehavior
    participant Validator
    participant Handler
    participant Repository
    participant PostgreSQL

    Client->>Controller: GET /api/v1/products?page=1&pageSize=10&search=x&sortField=price&sortOrder=asc&status=Active&categoryId=...&minPrice=10&maxPrice=50
    Controller->>Mediator: Send(GetProductsQuery)

    Mediator->>LoggingBehavior: Handle(request, next)
    LoggingBehavior->>ValidationBehavior: next()

    ValidationBehavior->>Validator: ValidateAsync(query)
    Note over Validator: page ≥ 1\n1 ≤ pageSize ≤ 100
    Validator-->>ValidationBehavior: valid
    ValidationBehavior->>Handler: next()

    Handler->>Repository: GetPagedAsync(page, pageSize, predicate, orderBy)
    Repository->>PostgreSQL: SELECT ... WHERE status != 3\nAND filters (search, status, categoryId, price range)\nORDER BY field\nLIMIT pageSize OFFSET (page-1)*pageSize
    Note over PostgreSQL: HasQueryFilter excludes\nsoft-deleted records
    PostgreSQL-->>Repository: (items, totalCount)
    Repository-->>Handler: (items, totalCount)

    Handler->>Handler: items.Select(p => p.ToDto())
    Handler-->>LoggingBehavior: Result.Success(PagedResponse<ProductDto>)
    LoggingBehavior-->>Controller: Result.Success(PagedResponse<ProductDto>)

    Controller->>Controller: result.Match(Ok, HandleFailure)
    Controller-->>Client: 200 OK { items, page, totalCount, ... }
```

---

## 4. Audit Trail Flow

Detail of how `AuditInterceptor` automatically captures every entity change.

```mermaid
flowchart TD
    Save["UnitOfWork.SaveChangesAsync()"]
    Collect["Collect domain events\nfrom tracked entities"]
    Clear["Clear events from entities"]
    EF["EF Core SaveChangesAsync()"]
    Intercept["AuditInterceptor.SavingChangesAsync()"]
    DateTime["IDateTimeProvider.Now\n(America/Phoenix, UTC-7)"]
    UserSvc["ICurrentUserService.UserName"]

    subgraph PerEntity["For each changed entity"]
        State{Entity State?}
        Added["Set CreatedAt = now"]
        Modified["Set UpdatedAt = now"]
        BuildAudit["Build AuditEntry\n• EntityName\n• Action\n• Timestamp\n• ChangedBy\n• OldValues (JSON)\n• NewValues (JSON)\n• AffectedColumns (JSON)\n• PrimaryKey"]
    end

    InsertAudit["INSERT audit_entries"]
    InsertEntity["INSERT / UPDATE entities"]
    Dispatch["DomainEventDispatcher\n.DispatchAsync(events)"]

    Save --> Collect --> Clear --> EF
    EF --> Intercept
    Intercept --> DateTime
    Intercept --> UserSvc
    Intercept --> State
    State -->|Added| Added --> BuildAudit
    State -->|Modified| Modified --> BuildAudit
    State -->|Deleted| BuildAudit
    BuildAudit --> InsertAudit
    InsertAudit --> InsertEntity
    InsertEntity --> Dispatch

    style InsertAudit fill:#457b9d,color:#fff
    style InsertEntity fill:#2d6a4f,color:#fff
    style Dispatch fill:#e63946,color:#fff
```

---

## 5. Domain Events Flow

How entities raise events and how they are dispatched after a successful save.

```mermaid
flowchart LR
    subgraph Domain
        Entity["Entity\n(e.g. Product)"]
        Event["IDomainEvent\n(e.g. ProductCreatedDomainEvent)"]
        Entity -->|RaiseDomainEvent| Event
    end

    subgraph Infrastructure
        UoW["UnitOfWork\nSaveChangesAsync()"]
        Dispatcher["DomainEventDispatcher"]
        UoW -->|"1. collect events\n2. clear from entity\n3. SaveChanges\n4. dispatch"| Dispatcher
    end

    subgraph Application
        Handler1["IDomainEventHandler\n&lt;ProductCreatedDomainEvent&gt;"]
        Handler2["IDomainEventHandler\n&lt;ProductCreatedDomainEvent&gt;\n(another handler)"]
    end

    Event -->|collected by| UoW
    Dispatcher -->|resolves via DI\n& invokes| Handler1
    Dispatcher -->|resolves via DI\n& invokes| Handler2

    style Domain fill:#2d6a4f,color:#fff,stroke:#1b4332
    style Infrastructure fill:#457b9d,color:#fff,stroke:#1d3557
    style Application fill:#1d3557,color:#fff,stroke:#0d1b2a
```

---

## 6. CQRS Mediator Pipeline

Internal structure of the Mediator and how it chains behaviors.

```mermaid
flowchart TD
    Send["IMediator.Send(request)"]
    Cache["ConcurrentDictionary cache\nRequestHandlerWrapperImpl&lt;TRequest, TResponse&gt;"]
    Resolve["Resolve from DI:\n① IRequestHandler&lt;TRequest, TResponse&gt;\n② IPipelineBehavior&lt;TRequest, TResponse&gt;[ ]"]

    subgraph Pipeline["Pipeline (execution order)"]
        LB["LoggingBehavior\n(outermost)"]
        VB["ValidationBehavior"]
        H["IRequestHandler\n(innermost)"]
        LB -->|"calls next()"| VB
        VB -->|"calls next()"| H
    end

    Result["Result&lt;TResponse&gt;"]

    Send --> Cache --> Resolve --> LB
    H --> Result
    Result -->|bubbles up| VB
    Result -->|bubbles up| LB
    LB --> Result

    style LB fill:#e63946,color:#fff
    style VB fill:#457b9d,color:#fff
    style H  fill:#2d6a4f,color:#fff
```
