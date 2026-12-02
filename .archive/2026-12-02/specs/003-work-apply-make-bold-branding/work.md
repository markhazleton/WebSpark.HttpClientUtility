# Apply Make Bold branding to the Web demo site

**Status**: Complete

## Intended outcome

`WebSpark.HttpClientUtility.Web` (httpclientdecorator.makeboldspark.com) fully adopts the Make Bold
design system (`.devspark.work/branding/Make Bold Solutions Design System-handoff.zip`) for UI and
content tone: rust/ember/ink/cream tokens mapped onto Bootstrap 5.3, Be Vietnam Pro + Inter Tight
self-hosted, peak-mark logo/favicon, branded layout, all 18 views re-voiced, emoji removed, outline
icons, stale version badge and copyright fixed.

## Acceptance evidence

- `dotnet build` (TreatWarningsAsErrors) and `npm run build` (lint) pass; `dotnet test` passes
- App runs; every page shows the brand, contains no emoji, and has no broken demo behavior
- End-to-end: published output includes the fonts and logo assets, and the pages load them

## Material exclusions

Library packages, Lucide icon swap, demo behavior changes, and committing the generated `/docs`
output (the publish-docs workflow rebuilds it from `/src` on main).

## Material decisions

- **Present as Make Bold Spark**, the firm's technical arm, not as the CFO firm. Apply the brand
  voice style (we to you, sentence case, short declarative sentences, no emoji, no hype) without
  finance/CFO vocabulary. Basis: developer decision in chat, 2026-11-30.
- Keep Bootstrap; theme it through tokens. Keep Bootstrap Icons, using outline variants.
- Commit only the derived web assets (fonts, logo SVG). Leave the source zip, PDF and `.ai` files
  in `.devspark.work/branding/` uncommitted.

- **Docs site added to scope** (developer request, 2026-12-01): `/src` gets the same tokens, self-hosted
  fonts, peak-mark logo, header/footer and voice pass (no emoji, sentence case). Plain CSS, no
  framework. Verified with `npm run build` and `npm run validate` in `/src`.

## Invariants

- Every demo route, form field name and SignalR hub keeps working as before.
- The Vite manifest path and `NpmBuild` `BeforeTargets="Build;BeforePublish"` stay unchanged
  (constitution: Frontend Build Tooling).

- Bootstrap "info" maps to ember rather than the design system's blue, because the brand says to
  avoid cool corporate blue. Basis: brand readme section 4.
- Deleted `Views/Shared/_Layout.cshtml.css` (leftover template styles that forced blue links and
  buttons) and its `<link>`. No scoped CSS remains.

## Next useful action

Commit and run `/devspark-create-pr`.
