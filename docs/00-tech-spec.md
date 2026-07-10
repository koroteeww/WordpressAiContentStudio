# WP AI Content Studio — Technical Specification

## 1. Purpose

A locally-run ASP.NET Core MVC application that lets you generate WordPress **posts and pages** using the OpenAI API, with manual control over which of your own context files (`.md`, `.pdf`, `.docx`) get pasted into the prompt, and pushes the result to one or more WordPress sites as **drafts** via the REST API for review before publishing.

Design priority: **minimum cost**. No paid hosting, no vector DB, no RAG pipeline — runs on your machine, only ongoing cost is OpenAI token usage.

## 2. Goals / Non-Goals

**Goals**
- Generate WordPress pages as valid Gutenberg block markup (styled, theme-aware)
- Generate WordPress posts as clean block markup (simpler structure, no design system needed)
- Let you manually select which context files to attach per generation (no auto-retrieval)
- Support multiple WordPress sites (you already run at least two: KorIno Legacy Recover, and eventually the FIFA project)
- Keep a history of generations so you can re-run, tweak, or diff against a previous version
- Push to WordPress as `draft` — never auto-publish

**Non-Goals (v1)**
- No RAG / embeddings / vector search (explicitly rejected — manual attach only)
- No image generation or automated media upload (separate future slice)
- No multi-user auth — this is a single-operator local tool
- No scheduling/cron automation in v1 (candidate for a later slice)

## 3. Tech Stack

| Layer | Choice | Why |
|---|---|---|
| Framework | ASP.NET Core 8 MVC | Your stack, Razor views, no SPA build step |
| Database | PostgreSQL + EF Core (Npgsql provider) | Your choice; free, runs locally via Docker or native install |
| AI client | `OpenAI` (official NuGet package, currently 2.x, targets .NET Standard 2.0 so works fine on .NET 8) | Official, maintained by OpenAI/Microsoft, avoids community-library churn |
| PDF parsing | `PdfPig` (MIT license) | Free, pure .NET, good text extraction |
| DOCX parsing | `DocumentFormat.OpenXml` (Microsoft, MIT) | Free, official, no Office install needed |
| Markdown | Read as raw text (no rendering needed — it goes straight into the prompt) | Simplest option; skip Markdig unless you later want a live preview |
| WP communication | Plain `HttpClient` against the WP REST API | No need for a wrapper library; the API surface you need (posts, pages, global-styles) is small |
| Secrets at rest | ASP.NET Core Data Protection API to encrypt stored API keys / WP app passwords in Postgres | Free, built into the framework, no external vault needed |

## 4. High-Level Architecture

```
┌─────────────────────────────────────────────────────────┐
│                  ASP.NET Core MVC App                    │
│                                                           │
│  ┌───────────┐   ┌────────────┐   ┌──────────────────┐   │
│  │  Sites     │   │  Context   │   │   Generate        │   │
│  │  Controller│   │  Library   │   │   Controller      │   │
│  │(WP configs)│   │ Controller │   │ (brief + attach + │   │
│  │            │   │(file mgmt) │   │  preview + push)  │   │
│  └─────┬──────┘   └─────┬──────┘   └────────┬──────────┘   │
│        │                │                    │             │
│  ┌─────▼────────────────▼────────────────────▼──────────┐  │
│  │              Application / Domain Services            │  │
│  │  - PromptBuilderService (brief + context -> messages) │  │
│  │  - OpenAiGenerationService (calls OpenAI, gets blocks) │  │
│  │  - ThemePaletteService (fetch WP theme.json colors)    │  │
│  │  - WordPressPublishService (POST /wp/v2/posts|pages)   │  │
│  │  - FileExtractionService (pdf/docx/md -> plain text)   │  │
│  └─────────────────────────┬──────────────────────────────┘  │
│                             │                                 │
│  ┌──────────────────────────▼─────────────────────────────┐  │
│  │            EF Core DbContext -> PostgreSQL              │  │
│  └──────────────────────────────────────────────────────────┘ │
└───────────────────────────┬───────────────────────────────────┘
                            │
              ┌─────────────┼──────────────┐
              ▼             ▼              ▼
      OpenAI API      WordPress Site A   WordPress Site B
      (Chat Completions)   REST API         REST API
```

## 5. Data Model (PostgreSQL)

```
sites
  id              uuid pk
  name            text            -- "KorIno Legacy Recover"
  base_url        text            -- https://korinolegacyrecover.com
  wp_username     text
  wp_app_password bytea           -- encrypted via Data Protection
  theme_slug      text            -- "twentytwentyfive"
  created_at      timestamptz

context_files
  id              uuid pk
  original_name   text
  file_type       text            -- md | pdf | docx
  extracted_text  text            -- plain text cached after parsing
  size_bytes      int
  uploaded_at     timestamptz

generation_requests
  id                uuid pk
  site_id           uuid fk -> sites
  content_type      text          -- "post" | "page"
  title_hint        text
  brief             text          -- your freeform instructions
  model             text          -- e.g. "gpt-4o-mini"
  status            text          -- draft_generated | pushed | failed
  wp_post_id        int null      -- populated after push
  generated_markup  text          -- raw Gutenberg block markup
  created_at        timestamptz

generation_request_context_files  -- many-to-many join
  generation_request_id  uuid fk
  context_file_id        uuid fk
```

This is intentionally denormalized/simple — a single operator, single-machine tool doesn't need more.

## 6. Core Workflows

### 6.1 Add a WordPress site
- Form: name, base URL, WP username, Application Password (generated in **Users → Profile → Application Passwords** on the WP side)
- On save: call `GET /wp-json/wp/v2/global-styles/themes/{theme_slug}` to confirm connectivity and cache the theme's color palette (slug + hex) for later use in page generation

### 6.2 Manage context library
- Upload `.md`, `.pdf`, `.docx` files
- On upload: extract plain text immediately (PdfPig / OpenXml / raw read) and store it — so generation requests don't re-parse every time
- Simple list view with file name, type, size, upload date, and a delete action

### 6.3 Create a generation request
1. Pick a site
2. Pick content type: **Post** or **Page**
3. Write a brief (freeform: what the content should say/do)
4. Manually check which context files to attach (multi-select list from the library)
5. Pick a model (default `gpt-4o-mini` for cost; `gpt-4o` selectable for higher-quality design work)
6. Submit → `PromptBuilderService` assembles:
   - System prompt (content-type-specific — see §7.2)
   - User message = brief + concatenated text of selected context files, each clearly delimited (e.g. `--- FILE: probate-glossary.md ---`)
7. `OpenAiGenerationService` calls the Chat Completions API, returns raw block markup
8. Result shown in a **preview screen** — raw markup in a read-only textbox, plus a rendered approximation if you want one later (out of scope v1)
9. Two actions: **Regenerate** (tweak brief, re-run) or **Push to WordPress** (creates draft via REST API, status updates to `pushed`, stores returned WP post ID + edit link)

### 6.4 History
- List of past `generation_requests` per site, filterable by status/content type, with a "view markup" and "re-push" action

## 7. WordPress Integration Details

### 7.1 Auth
- WordPress Application Passwords (`Basic` auth header: `base64(username:app_password)`)
- Stored encrypted in Postgres, decrypted only in-memory when making a request

### 7.2 Content generation rules (the actual fix for "looks awful")
Two separate system prompts, since posts and pages have different needs:

**Pages** — must look like the theme, since these are your designed landing pages:
- Only core blocks: `group`, `heading`, `paragraph`, `image`, `buttons`, `columns`, `spacer`, `separator`, `cover`, `media-text`
- Colors restricted to the site's real palette slugs (pulled live from `global-styles/themes/{slug}` — never invented)
- Font sizes restricted to theme presets (`small`/`medium`/`large`/`x-large`)
- `wp:group` with `constrained` layout for sections, `flex` for row layouts

**Posts** — simpler, content-first, no design system needed:
- `heading`, `paragraph`, `list`, `quote`, `image` blocks only
- No color/background overrides — inherit theme defaults, since blog posts shouldn't need custom per-post styling
- Still valid Gutenberg comment syntax, not raw HTML

### 7.3 Endpoints used
- `GET /wp-json/wp/v2/global-styles/themes/{slug}` — palette (pages only)
- `POST /wp-json/wp/v2/pages` — create page (`status: draft`)
- `POST /wp-json/wp/v2/posts` — create post (`status: draft`)
- `POST /wp-json/wp/v2/pages/{id}` / `posts/{id}` — update on regenerate-and-repush

## 8. Cost Controls

- Default model `gpt-4o-mini`; `gpt-4o` opt-in per request for cases needing better design reasoning (page layouts)
- Show an estimated token count (rough word-count heuristic) before submitting, so you see cost impact of attaching a large PDF before you hit generate
- Cache extracted text from context files (§6.2) so re-runs don't reprocess documents

## 9. Project Structure

```
WpAiContentStudio/
  Controllers/
    SitesController.cs
    ContextLibraryController.cs
    GenerateController.cs
    HistoryController.cs
  Services/
    PromptBuilderService.cs
    OpenAiGenerationService.cs
    ThemePaletteService.cs
    WordPressPublishService.cs
    FileExtractionService.cs
  Data/
    AppDbContext.cs
    Entities/ (Site, ContextFile, GenerationRequest)
    Migrations/
  Views/
    Sites/, ContextLibrary/, Generate/, History/
  Program.cs
```

## 10. Build Order (slices, for Roo Code)

1. **Slice 1** — EF Core + Postgres schema, Sites CRUD (add/edit/test-connection to a WP site)
2. **Slice 2** — Context library: upload + text extraction (md/pdf/docx) + list/delete
3. **Slice 3** — Generate flow for **posts only**: brief + context attach + OpenAI call + preview
4. **Slice 4** — Push-to-WordPress for posts (draft creation, status tracking)
5. **Slice 5** — Extend generate flow to **pages**: theme palette fetch + page-specific system prompt
6. **Slice 6** — History view + regenerate/re-push
7. **Slice 7 (optional/later)** — batch mode (loop over a list of briefs), media upload, scheduling

Each slice is a working, testable increment — matches how you've been developing the FIFA project.

## 11. Explicitly Deferred (raise later if needed)
- RAG/embeddings for large context libraries — you've ruled this out for now, manual attach is enough at your current file volume
- Multi-user/auth — not needed for a single-operator local tool
- Automated image generation/sourcing
- Scheduling / cron-based publishing
