# Slice 7 — Batch Mode (Optional, Later)

Reference: `docs/00-tech-spec.md` section 10, item 7; section 11 (Deferred).

## Goal
Only start this slice once Slices 1-6 are working and in real use. Batch
mode lets Ivan queue multiple generation briefs (e.g. a list of pages for a
new site section) and process them in one run instead of one at a time
through the UI.

## Do not start this slice if:
- Slices 1-6 aren't fully working yet
- You haven't actually used the single-generation flow enough to know
  what repetitive pattern batch mode should optimize for

## Possible shape (to be refined when actually started)
- A way to submit multiple briefs at once (e.g. one per line, or a small
  JSON/CSV list of `{ titleHint, brief, contentType, contextFileNames[] }`)
- Reuses `PromptBuilderService` / `OpenAiGenerationService` /
  `WordPressPublishService` exactly as built in earlier slices — batch
  mode is a loop over the existing single-item pipeline, not a new
  pipeline
- Consider a simple delay/rate-limit between OpenAI calls to avoid
  hitting rate limits when queuing many at once

## Explicitly still out of scope here
- Scheduling/cron (publishing on a timer) — a separate future slice if
  ever needed
- Automated media/image generation or upload — separate future slice
- RAG/embeddings — still not needed; batch mode is still manual
  context-file attachment, just applied per item in the batch

## Definition of Done (once actually scoped and started)
- [ ] Can submit N briefs in one form/file and have each processed through
      the existing single-item generate → preview → push pipeline
- [ ] Failures in one item don't stop the rest of the batch
- [ ] Clear summary at the end: which succeeded, which failed and why
