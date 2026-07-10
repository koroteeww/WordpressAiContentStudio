# Project Rules

This is an ASP.NET Core MVC app for Wordpress 7 integration to write posts and create pages.

The project must be implemented as small, testable web UI slices.

No placeholders are allowed in completed tasks.

Use:
- ASP.NET Core MVC
- Razor views
- EF Core with Npgsql (PostgreSQL)
- entities/DbContext/migrations 
- services registered with DI
- controllers for web-triggered actions
- Newtonsoft.Json lib.

Do not use:
- standalone `.cs` scripts run outside the MVC app
- fake data as final implementation
- giant startup seed in `Program.cs`
- one huge task that writes everything
- unbounded loops calling external APIs
- hardcoded secrets or connection strings
- SQLite (this project uses PostgreSQL only)


Definition of done (applies to every slice):
- `dotnet build` passes
- modified files contain no TODO/placeholder/NotImplementedException/mock/stub/dummy/fake markers
- the user can run the MVC app and click/test the implemented feature
- results are saved to the database and to disk where required
- failures are recorded as failed jobs, not swallowed silently
