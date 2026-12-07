# PlatformWellSync

Console app (.NET 10, EF Core Code First, SQL Server LocalDB) that logs in to the
AEM Enersol test API, fetches platform and well data, and upserts it into a local database.

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## Run
1. `cd PlatformWellSync`
2. `dotnet ef database update`
3. `dotnet run`            (GetPlatformWellActual)
   `dotnet run -- dummy`   (GetPlatformWellDummy)

## Database
Connection string is set in `AppDbContext.cs`: server `(localdb)\MSSQLLocalDB`, database `PlatformWellDb`.

## How it works
- Logs in and uses the bearer token to call the API.
- Upserts Platforms and Wells by `Id`: insert if new, update if it exists.
- Tolerant JSON parsing: missing keys keep the existing database value,
  unknown keys (e.g. `lastUpdate`) are ignored, records without an `id` are skipped.

## How I tested
- Ran twice: first run inserts, second run updates only (no duplicates).
- Ran against Dummy: no crash, existing dates were not overwritten with NULL.

## Part 2: SQL Query
Query that returns the last updated well for each platform: [`SQL/LastUpdatedWellPerPlatform.sql`](SQL/LastUpdatedWellPerPlatform.sql)
![SQL result](docs/sql-result.png)
