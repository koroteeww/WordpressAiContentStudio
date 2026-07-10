# WPAiContentStudio — WordPress AI Content Studio

WPAiContentStudio is an SEO-focused ASP.NET Core 8 MVC application that turns curated context files into WordPress drafts via OpenAI-generated content and the WordPress REST API. Built for agencies and content teams, it combines PostgreSQL persistence, Npgsql-backed EF Core models, and WordPressPCL for authenticated publishing so you can generate, preview, encrypt, and push site-specific posts and pages without leaving your local development machine.

## SEO-friendly overview
- **AI-driven WordPress publishing:** Generate post and page drafts with OpenAI prompts enriched by uploaded `.md`, `.pdf`, and `.docx` context files tied to each client site.
- **Secure WordPress site management:** Store site credentials encrypted, validate connections through WordPress global styles, and keep generated drafts isolated inside your own infrastructure.
- **Traceable history and context library:** Track every generation request, preview before publish, and reference fully indexed context documents for consistent voice across sites.
- **PostgreSQL + EF Core foundation:** Persist sites, context files, and generation jobs in PostgreSQL using Npgsql, ensuring readiness for scaling across multiple WordPress tenants.

## Architecture and stack
- **ASP.NET Core MVC 8** with Razor views drives the UI and controller actions.
- **Services registered via DI** handle OpenAI calls, WordPress PCL operations, file extraction, and encryption.
- **EF Core with AppDbContext** manages `Site`, `ContextFile`, `GenerationRequest`, and related entities plus migrations in [docs/00-tech-spec.md](docs/00-tech-spec.md:1).
- **Configurations** pull `OpenAi:ApiKey`, `ConnectionStrings:Default`, and WordPress options from secrets/user configuration; no secrets are ever committed.

## Getting started
1. Restore NuGet packages and apply migrations (`dotnet ef database update`).
2. Configure your PostgreSQL connection string and OpenAI API key via [`dotnet user-secrets`](https://learn.microsoft.com/dotnet/core/extensions/configuration) or environment variables.
3. Run the MVC app, add your WordPress site, upload context files, and start generating drafts from the Generate UI slice.


## Security reminders
- Never check API keys or connection strings into version control.
- Store WordPress passwords and application password credentials securely via ASP.NET data protection services already configured in `Program.cs`.

## Documentation and next slices
- Reference the per-slice docs (e.g., [`docs/01-slice-1-sites-crud.md`](docs/01-slice-1-sites-crud.md:1)) for guided work on each vertical slice.
- Use `dotnet build` as the source of truth before claiming a slice is complete.
