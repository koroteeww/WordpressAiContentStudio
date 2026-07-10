# Slice 4 — Push to WordPress (Posts)

Reference: `docs/00-tech-spec.md` sections 6.3 (step 9), 7.1, 7.3, 9.

## Goal
Take a previewed, generated post (from Slice 3) and actually create it in
WordPress as a **draft**, via the REST API. Track the resulting WP post ID
so it can be re-pushed (updated) later.

## What to build

1. **`Services/WordPressPublishService.cs`**
   - Method to create a draft post: `POST {base_url}/wp-json/wp/v2/posts`
     with `{ title, content: <block markup>, status: "draft" }`, using
     Basic Auth with the site's decrypted username/app password
   - Method to update an existing post: `POST {base_url}/wp-json/wp/v2/posts/{id}`
     with the same payload shape
   - Handle and surface non-2xx responses clearly (don't swallow WP API
     errors — show the response body, it usually explains what's wrong)

2. **Wire into `GenerateController`**
   - On the `Preview` view, add a "Push to WordPress" button
   - New action `Push(id)`:
     - If `GenerationRequest.WpPostId` is null → create, store the
       returned WP post ID, set `Status = "pushed"`
     - If `WpPostId` already set (e.g. after a regenerate) → update
       instead of creating a duplicate
   - After push, show a link to the WP post's edit screen
     (`{base_url}/wp-admin/post.php?post={id}&action=edit`) so Ivan can
     review/publish manually

## Notes
- Never set `status: "publish"` from this app — draft only, per tech spec
  §2 Goals and §10 explicitly. Publishing is a manual WP-side action.
- If the WordPress API rejects the block markup as malformed, that's
  expected occasionally — the error message from WP should be shown to
  the user rather than caught-and-hidden, so they can see what happened
  and regenerate.

## Definition of Done
- [ ] "Push to WordPress" creates a real draft post visible in WP admin
- [ ] The draft's content renders as proper Gutenberg blocks in the block
      editor (not raw/malformed HTML) for a normal generation
- [ ] Re-pushing after a regenerate updates the same post rather than
      creating a duplicate
- [ ] API errors from WordPress are shown to the user, not swallowed
- [ ] `GenerationRequest.Status` and `WpPostId` update correctly
