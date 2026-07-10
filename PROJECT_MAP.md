# Project Map

## Purpose
Local ASP.NET Core 8 MVC application that generates WordPress
posts/pages using selected context documents and pushes drafts through
the WordPress REST API.

## Current state
Completed slices: 6
Current slice: Slice 6 — History
Build status: passing
Last verified command: dotnet build

## Solution structure
- src/WpAiContentStudio/WpAiContentStudio.csproj
- Controllers/ — MVC request handling
- Data/ — EF Core context and entities
- Services/ — integrations and application services
- Views/ — Razor MVC views
- docs/ — architecture and slice specifications

## Important files

### Startup
- Program.cs
  - Registers AppDbContext
  - Registers IDataProtection
  - Registers application services
  - Configures MVC routes

### Data
- Data/AppDbContext.cs
  - DbSet<Site>
  - DbSet<ContextFile>

- Data/Entities/Site.cs
  - WordPress site configuration
  - Password stored encrypted

- Data/Entities/ContextFile.cs
  - Extracted text from md/pdf/docx

### Sites
- Controllers/SitesController.cs
- Views/Sites/Index.cshtml
- Views/Sites/Create.cshtml
- Views/Sites/Edit.cshtml

### Context library
- Controllers/ContextLibraryController.cs
- Services/FileExtractionService.cs
- Views/ContextLibrary/Index.cshtml

## Runtime flows

### Upload context file
ContextLibraryController
→ FileExtractionService
→ ContextFile
→ AppDbContext

### Test WordPress connection
SitesController
→ decrypt application password
→ WordPress global styles endpoint

## External integrations
- PostgreSQL through EF Core/Npgsql
- WordPress REST API through WordPressPCL lib
- OpenAI package: not implemented yet

## Architectural constraints
- ASP.NET Core 8 MVC
- PostgreSQL, not SQLite
- Razor, no SPA framework
- WordPress content is always created as draft
- No RAG or vector database
- Secrets must not be committed

## Next slice
Will be defined later.