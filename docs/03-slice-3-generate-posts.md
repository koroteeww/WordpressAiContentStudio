# Slice 3 — Generate Flow (Posts Only)

Reference: `docs/00-tech-spec.md` sections 5, 6.3, 7.2 ("Posts"), 8, 9.

## Goal
The first end-to-end AI generation: pick a site, write a brief, manually
attach context files, call OpenAI, and preview the resulting Gutenberg block
markup for a **blog post** (not a page — pages are Slice 5, they need the
theme-palette work which isn't built yet). Nothing pushes to WordPress yet;
that's Slice 4.

## What to build

1. **NuGet package**: official `OpenAI` package (`dotnet add package OpenAI`)

2. **Data layer**
   - `Entities/GenerationRequest.cs` per tech spec §5 (`generation_requests`
     table): `Id`, `SiteId`, `ContentType` (start with just `"post"` for
     this slice), `TitleHint`, `Brief`, `Model`, `Status`, `WpPostId`
     (nullable), `GeneratedMarkup`, `CreatedAt`
   - Join entity for `generation_request_context_files` (many-to-many with
     `ContextFile`)
   - Migration

3. **`Services/PromptBuilderService.cs`**
   - Input: brief, list of selected `ContextFile` extracted texts, content
     type
   - Output: a system message + user message pair
   - For posts, system prompt per tech spec §7.2 "Posts": only
     `heading`/`paragraph`/`list`/`quote`/`image` blocks, valid Gutenberg
     comment syntax, no color/style overrides, inherit theme defaults
   - Concatenate each attached file's text into the user message with a
     clear delimiter, e.g. `--- FILE: {original_name} ---` before each
     file's content

4. **`Services/OpenAiGenerationService.cs`**
   - Wraps the `OpenAI` client's chat completions call
   - Takes the assembled messages + model name, returns the raw text
     response
   - Strip accidental markdown code fences if the model wraps output in
     them (defensive, shouldn't rely on it)

5. **Generate feature**
   - `Controllers/GenerateController.cs`:
     - `Create` (GET): form with site dropdown, content type (locked to
       "post" for now — the page option can be visibly disabled/hidden
       until Slice 5, don't build it yet), title hint, brief textarea,
       context file multi-select checklist (from `ContextFile` list),
       model dropdown (default `gpt-4o-mini`)
     - `Create` (POST): builds prompt, calls OpenAI, saves a
       `GenerationRequest` row with status `draft_generated`, redirects to
       a preview page
     - `Preview` (GET by id): shows the brief, attached files, and the raw
       generated markup in a read-only textarea; a "Regenerate" button
       (re-runs with a possibly-edited brief) — no "Push to WordPress"
       button yet, that's Slice 4

## Notes
- Show a rough token/cost estimate before submitting (simple word-count
  heuristic per tech spec §8) — doesn't need to be precise, just useful.
- Keep the UI functional, not polished — this is an internal tool.

## Definition of Done
- [ ] Can create a generation request: pick site, write brief, attach 0+
      context files, pick model
- [ ] OpenAI call succeeds and returns Gutenberg block markup (verify by
      eye that it's block-comment syntax, not raw HTML)
- [ ] Generated markup + metadata is saved to `generation_requests`
- [ ] Preview page shows the brief, attached file names, and raw markup
- [ ] Regenerate re-runs the call and updates the stored markup
