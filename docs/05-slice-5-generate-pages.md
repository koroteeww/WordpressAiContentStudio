# Slice 5 — Generate Flow (Pages, Theme-Aware Design)

Reference: `docs/00-tech-spec.md` sections 6.1, 7.2 ("Pages"), 7.3.

## Goal
This is the slice that actually solves the original "looks awful on Twenty
Twenty-Five" problem. Extend the generation flow to support **pages**,
which must use the site's real theme color palette and richer block
layouts, unlike posts.

## What to build

1. **`Services/ThemePaletteService.cs`**
   - `GetPaletteAsync(Site site)`: calls
     `GET {base_url}/wp-json/wp/v2/global-styles/themes/{theme_slug}`,
     parses `settings.color.palette.theme` into a list of
     `{ Slug, Name, Color }`
   - Cache the result on the `Site` entity or in-memory per request — no
     need for a separate table, this rarely changes

2. **Extend `PromptBuilderService`**
   - When `ContentType == "page"`, build the system prompt per tech spec
     §7.2 "Pages":
     - Only `group`, `heading`, `paragraph`, `image`, `buttons`, `columns`,
       `spacer`, `separator`, `cover`, `media-text` blocks
     - Inject the real palette slugs/names/hex fetched from
       `ThemePaletteService` into the prompt so colors reference actual
       theme slugs, never invented ones
     - Font sizes restricted to `small`/`medium`/`large`/`x-large`
     - `wp:group` with `constrained` layout for sections, `flex` for rows

3. **Extend `GenerateController`**
   - Unlock the "Page" option in the content-type selector (previously
     hidden/disabled in Slice 3)
   - When "Page" is selected, call `ThemePaletteService` before building
     the prompt

4. **Extend `WordPressPublishService`**
   - Add create/update methods for `/wp-json/wp/v2/pages` (mirrors the
     posts methods from Slice 4, different endpoint)

## Notes
- If `global-styles/themes/{slug}` returns no palette (some themes/setups
  won't have one), fall back to the theme's default slugs (`base`,
  `contrast`) rather than failing the whole generation.
- This slice is where quality matters most — worth manually reviewing a
  couple of generated pages against the live Twenty Twenty-Five theme
  before considering it done.

## Definition of Done
- [ ] Selecting "Page" fetches and uses the real theme palette
- [ ] Generated page markup only references color slugs that actually
      exist in the theme (verify by cross-checking against the palette
      response)
- [ ] A generated page pushed to WordPress renders using the theme's
      actual colors/typography, not defaults or invented values
- [ ] Posts flow (Slices 3-4) still works unchanged
