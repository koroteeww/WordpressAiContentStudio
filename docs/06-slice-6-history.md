# Slice 6 — History

Reference: `docs/00-tech-spec.md` section 6.4.

## Goal
A simple browsing view over past `generation_requests`, so Ivan can find,
re-view, or re-push something generated earlier without hunting through
WordPress drafts.

## What to build

1. **`Controllers/HistoryController.cs`**
   - `Index`: list of all `GenerationRequest` rows, newest first, with
     filters for site, content type, and status
   - `Details(id)`: reuse (or link to) the Slice 3 `Preview` view to show
     brief, attached files, and markup for a past request

2. **`Views/History/Index.cshtml`**
   - Table: created date, site name, content type, status, title hint,
     link to WP edit screen if `WpPostId` is set, link to details/re-push

3. Reuse existing `Regenerate` / `Push` actions from
   `GenerateController` — History just needs to link into them, not
   duplicate logic.

## Definition of Done
- [ ] Can see all past generations across all sites in one list
- [ ] Can filter by site, content type, status
- [ ] Can open a past generation's full detail (brief, files, markup)
- [ ] Can re-push or regenerate from the history view without re-entering
      the brief from scratch
