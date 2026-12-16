# AGENT.md — FoodBridge Engineering & Clean Code Guidelines

This repository follows **Clean Architecture**, **SOLID** principles, and the practices from Robert C. Martin's *Clean Code*. Every contributor and AI coding agent must adhere to these rules.

## 1. Architecture & Dependency Rules

- **Domain (`FoodBridge.Domain`)**: Enterprise business entities, value invariants, and domain enums. Must have **zero** dependencies on other projects, Entity Framework Core, or infrastructure concerns.
- **Application (`FoodBridge.Application`)**: Use-case abstractions (`Interfaces/`), DTOs (`DTOs/`), validation (`Validators/`), common types (`Common/`), and domain/application exceptions (`Exceptions/`). Depends **only** on `FoodBridge.Domain`. Must not reference EF Core or SQL Server.
- **Infrastructure (`FoodBridge.Infrastructure`)**: Persistence (`ApplicationDbContext`, `IEntityTypeConfiguration<T>`), migrations, and external service implementations. Depends on `FoodBridge.Application` and `FoodBridge.Domain`.
- **API (`FoodBridge.API`)**: Composition root, HTTP endpoints, middleware, configuration loading, and OpenAPI/Swagger. Never expose Domain entities directly from API endpoints; map to DTOs.

## 2. Clean Code Standards (Robert C. Martin)

1. **Meaningful Names**: Use intention-revealing, pronounceable, searchable names for classes, methods, variables, and properties. Avoid abbreviations or generic names (`Manager`, `Helper`, `Data`) unless standard.
2. **Small Functions**: Each function should do one thing, do it well, and stay small with a single level of abstraction.
3. **Single Responsibility Principle (SRP)**: Every class and module should have one reason to change. Keep EF Core entity configurations in dedicated `IEntityTypeConfiguration<T>` classes rather than inside `ApplicationDbContext`.
4. **Avoid Duplication (DRY)**: Extract shared logic into cohesive helpers rather than duplicating blocks, without introducing speculative abstractions.
5. **Minimal Method Arguments**: Prefer 0–2 arguments; group related parameters into cohesive records/DTOs when 3+ are needed.
6. **Shallow Nesting & Early Returns**: Use guard clauses at the top of methods and constructors to fail fast and avoid deeply nested `if/else` blocks.
7. **No Magic Numbers or Strings**: Use enums, named constants, or policy/configuration entities (`FoodSafetyPolicy`) rather than hard-coded literals.
8. **Immutability & Encapsulation**: Protect entity invariants using `private set`, read-only collection views (`IReadOnlyCollection<T>`), and explicit state-transition methods.
9. **Meaningful Exceptions**: Throw specific, descriptive exceptions (`DomainException`, `NotFoundException`, `ArgumentException`) rather than returning null or silent error codes.
10. **Comments Explain *Why*, Not *What***: Write self-documenting code; use concise XML docstrings for public contracts and comments only for non-obvious invariants or constraints.
11. **Dependency Injection**: Depend on abstractions (`IDateTimeProvider`, `INotificationService`) rather than concrete implementations.
12. **No Over-Engineering**: Implement only what is required for the current phase; avoid premature optimization or speculative patterns.

## 3. Data & Security Rules

- Store timestamps in UTC using `DateTimeOffset`.
- Use optimistic concurrency (`RowVersion`) on `Donation` for atomic quantity allocation.
- Keep `AuditLogs` append-only (`ApplicationDbContext` blocks updates and deletes).
- Never commit connection strings, API keys, JWT secrets, or `appsettings.Local.json` to source control. Keep only placeholder templates in `appsettings.json`.
