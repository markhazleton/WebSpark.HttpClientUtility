# Release 3.0.0 — 2026-12-02

- **Window**: `v2.5.1` → `c3c8a94` (41 commits; merged PRs #27, #28, #29)
- **Bump**: MAJOR (breaking pipeline and cache API changes, recorded in `CompatibilitySuppressions.xml`)
- **Packages**: WebSpark.HttpClientUtility, WebSpark.HttpClientUtility.Crawler (published by the tag
  workflow). WebSpark.HttpClientUtility.Testing is versioned 3.0.0 but is not packed by the publish
  workflow; publishing it is a separate change.
- **Package validation baseline**: 2.5.1 (last published)

## Gates

| Gate | Result |
|---|---|
| Release build (warnings as errors) | 0 warnings, 0 errors |
| Tests | main 289 / 289 / 294 (net8.0 / net9.0 / net10.0); crawler 43 × 3 |
| Pack + package validation (base, Crawler, Testing) | pass |
| Knowledge build (`--check`) and integrity | pass, 0 findings |
| Site audit (2026-12-02, full scope) | no KNOW1–KNOW6 findings |
| Docs site build | pass |

## Archived

Journal: `archive-manifest-3.0.0.json` in this folder (25 files, sha256-validated).

- Completed specs: 001-static-docs-site, 002-clean-compiler-warnings,
  003-work-apply-make-bold-branding, 005-work-modernize-for-net10
- Completed quickfix: 004-fix-crawler-di-decorator-chain
- Work products: audit reports 2026-11-30, 2026-12-01, 2026-12-02; pr-review/pr-21.md
- AI session notes: copilot/session-2026-12-02 (owner decision; `copilot/` given an
  `archive-on-release` lifecycle in `.knowledge/taxonomy-registry.json`)

## Left in place (owner decision)

- `.devspark.work/branding/` — local-only brand assets (excluded from Git)
- `.devspark.work/governance/` — empty

## Open items carried forward (from the 2026-12-02 audit)

- Demo target framework vs. "latest stable .NET" (.NET 11 is released)
- Constitution PATCH: remove the completed Principle VII transition clause and Polly/Memory Cache wording
- `terser` advisory in the demo's npm build; OpenTelemetry 1.21.0
