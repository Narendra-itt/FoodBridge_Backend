# FoodBridge — Food Rescue & Donation Management Platform

Phase 1 Backend Foundation built with **ASP.NET Core Web API (.NET 10)**, **Entity Framework Core**, and **SQL Server** using **Clean Architecture**.

## Solution Structure

```text
FoodBridge/
├── src/
│   ├── FoodBridge.Domain/          # Entities and enums (no external dependencies)
│   ├── FoodBridge.Application/     # Interfaces, DTOs, Exceptions, Common, Validators
│   ├── FoodBridge.Infrastructure/  # ApplicationDbContext, EF Core configs, Migrations
│   └── FoodBridge.API/             # Composition root, middleware, Swagger, configuration
├── tests/
│   ├── FoodBridge.UnitTests/       # Unit tests (Domain & Application)
│   └── FoodBridge.IntegrationTests/# Integration tests (API & Infrastructure)
├── FoodBridge.slnx
├── AGENT.md
├── .gitignore
└── README.md
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- SQL Server / SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- EF Core CLI (`dotnet-ef`)

## Local Configuration & Secrets

`appsettings.json` contains only placeholder structure and **must not** contain real credentials or database connection strings.

Create `src/FoodBridge.API/appsettings.Local.json` (ignored by Git via `.gitignore`) with your local SQL Server connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=foodbridge_db;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

## Database Migrations

1. **Create a migration:**

```powershell
dotnet ef migrations add InitialCreate --project src/FoodBridge.Infrastructure --startup-project src/FoodBridge.API --output-dir Persistence/Migrations
```

2. **Generate the SQL migration script:**

```powershell
dotnet ef migrations script --project src/FoodBridge.Infrastructure --startup-project src/FoodBridge.API --output src/FoodBridge.Infrastructure/Persistence/Migrations/InitialCreate.sql
```

3. **Apply the migration to LocalDB (`foodbridge_db`):**

```powershell
dotnet ef database update --project src/FoodBridge.Infrastructure --startup-project src/FoodBridge.API
```

4. **Verify the database schema:**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d foodbridge_db -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;"
```

## Build & Run

```powershell
dotnet restore FoodBridge.slnx
dotnet build FoodBridge.slnx
dotnet test FoodBridge.slnx
dotnet run --project src/FoodBridge.API
```

In Development, Swagger UI is available at `https://localhost:<port>/swagger` and the health endpoint is at `/health`.
