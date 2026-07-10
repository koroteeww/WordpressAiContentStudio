# Slice 1 — Project Setup + Sites CRUD

Reference: `docs/00-tech-spec.md` sections 3, 5, 9.

## Goal
Stand up the ASP.NET Core 8 MVC project with PostgreSQL/EF Core, and build
the first working feature: add/edit/list/test-connection for WordPress
sites. Nothing about AI or content generation yet — this slice is purely
"can we store and validate a WordPress site connection."

## What to build

1. **Project scaffolding**
   - New ASP.NET Core 8 MVC project at `src/WpAiContentStudio/`
   - Add NuGet packages: `Npgsql.EntityFrameworkCore.PostgreSQL`,
     `Microsoft.AspNetCore.DataProtection`
   - `Program.cs`: register `AppDbContext` with Postgres connection string
     (from `appsettings.json` / user secrets — do not hardcode), register
     Data Protection

2. **Data layer** (`Data/`)
   - `Entities/Site.cs` per the schema in tech spec §5 (`sites` table):
     `Id`, `Name`, `BaseUrl`, `WpUsername`, `WpAppPasswordEncrypted`,
     `ThemeSlug`, `CreatedAt`
   - `AppDbContext.cs` with a `DbSet<Site>`
   - Initial EF Core migration, `Data/Migrations/`

3. **Sites feature**
   - `Controllers/SitesController.cs`: `Index` (list), `Create` (GET/POST),
     `Edit` (GET/POST), a `TestConnection` action
   - `Views/Sites/Index.cshtml`, `Create.cshtml`, `Edit.cshtml` — plain
     Razor forms, no styling polish needed yet (functional first)
   - When saving a site: encrypt the WP Application Password using
     `IDataProtector` before storing; decrypt only when needed for an API
     call
   - `TestConnection`: call `GET {base_url}/wp-json/wp/v2/global-styles/themes/{theme_slug}`
     using Basic Auth (`username:app_password` base64-encoded) and show
     success/failure + the fetched theme name in the UI

## Notes
- Application Passwords are created in WordPress under
  **Users → Profile → Application Passwords** — this is a manual step you
  (Ivan) do per site, not something the app automates.
- Don't build the color-palette caching yet (that's Slice 5, pages) — for
  Slice 1, `TestConnection` just needs to prove the credentials work and
  the theme endpoint responds.

## Definition of Done
- [ ] Project builds and runs (`dotnet run`), connects to local Postgres
- [ ] Can add a new site with name, URL, WP username, app password, theme slug
- [ ] App password is stored encrypted, not in plaintext, in the `sites` table
- [ ] Can edit an existing site
- [ ] Can list all sites
- [ ] "Test Connection" button correctly reports success against a real
      WordPress site and failure against bad credentials
