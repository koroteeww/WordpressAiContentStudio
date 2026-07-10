# WP AI Content Studio

A local ASP.NET Core 8 MVC tool for generating WordPress posts and pages with
the OpenAI API, using manually-attached context files (md/pdf/docx), pushed to
WordPress as drafts via the REST API.

## How this repo is organized

```
WpAiContentStudio/
  README.md                 <- you are here
  .roorules                 <- Roo Code project instructions (auto-loaded)
  docs/
    00-tech-spec.md          <- full architecture & data model reference
    01-slice-1-sites-crud.md
    02-slice-2-context-library.md
    03-slice-3-generate-posts.md
    04-slice-4-push-to-wordpress.md
    05-slice-5-generate-pages.md
    06-slice-6-history.md
    07-slice-7-batch-optional.md
  src/
    WpAiContentStudio/       <- empty skeleton folders matching the spec.
                                 No .cs files yet — Roo Code creates these
                                 slice by slice.
```

## How to use this with VS Code + Roo Code

1. Open this folder (`WpAiContentStudio/`) in VS Code with the Roo Code
   extension installed.
2. Give Roo Code `docs/00-tech-spec.md` as context first (or just open it —
   Roo Code reads open/attached files). This is the full architecture; it
   won't change slice to slice.
3. Work through `docs/01-...md` to `docs/07-...md` **in order, one at a
   time**. Each file is a complete, self-contained task brief for a single
   slice — feed it to Roo Code as the task description.
4. After each slice: build, run, verify the "Definition of Done" checklist
   at the bottom of that slice's doc, then move to the next file. Don't
   let Roo Code jump ahead to a later slice's functionality early — the
   `.roorules` file below reinforces this, but it's worth checking yourself
   too, especially in the middle slices.
5. `src/WpAiContentStudio/` already has the target folder structure (empty,
   with `.gitkeep` placeholders) so Roo Code creates files in the right
   place instead of inventing its own layout.

## Prerequisites before Slice 1

- .NET 8 SDK installed
- PostgreSQL running locally (native install or Docker)
- An OpenAI API key
- A WordPress Application Password generated on your target site
  (WP Admin → Users → Profile → Application Passwords)

## Not included in this repo

- Actual `.cs` files / implementation — that's what Roo Code will generate
  slice by slice, guided by the docs.
- `.csproj` / solution files — created in Slice 1 as the first step.
