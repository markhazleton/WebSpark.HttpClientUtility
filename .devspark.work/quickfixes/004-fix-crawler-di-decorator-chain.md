---
classification: one-off-fix
risk_level: MEDIUM
target_workflow: quickfix
required_artifacts: quickfix-record
recommended_next_step: implement
required_gates: checklist
devspark_version: "9.7.0"
---

# Quickfix Record: 004-fix-crawler-di-decorator-chain

## Metadata

- **ID**: 004-fix-crawler-di-decorator-chain
- **Created**: 2026-12-02T04:28:28Z
- **Author**: Mark Hazleton
- **Branch**: main (developer chose to stay on the current branch)
- **Classification**: bug-fix
- **Risk Level**: MEDIUM
- **Max Effort**: 4 hours
- **Source**: site audit 2026-12-01, findings ARCH1, OBS1, SEC1

## TLDR (Product Owner)

- **WHAT (the problem)**: When an app adds the Crawler package with `AddHttpClientCrawler()`, it silently loses the caching, retry and telemetry it set up with `AddHttpClientUtility()`. This affects every HTTP call in the app, not just crawling. The crawler setup also prints banners to the console on every request, and it contains unused code that would turn off HTTPS certificate checks.
- **WHY (the root cause)**: `AddHttpClientCrawler()` removes every `IHttpRequestResultService` registration and replaces it with a bare service, so that the crawler gets a client that follows redirects and keeps cookies. The crawler's private need is met by overriding a service the whole app shares. The console output is debugging code left in the registration (one line runs inside the per-scope factory), and the certificate-bypass handler is a leftover local lambda that nothing calls.
- **HOW (the fix)**: Give the crawler its own pipeline without touching the shared one. Register a keyed `IHttpRequestResultService` (key `"SiteCrawler"`) built on the `SiteCrawler` named client, and construct `SiteCrawler` from it through a factory registration. Register the shared `IHttpRequestResultService` only with `TryAdd`, so an app that calls only `AddHttpClientCrawler()` still resolves one and an app that already configured one keeps it. Delete the `Console.WriteLine` calls and the unused certificate-bypass lambda, and fix the stale comment.

## Affected Components

- `WebSpark.HttpClientUtility.Crawler/ServiceCollectionExtensions.cs`: registration changes for all three findings
- `WebSpark.HttpClientUtility.Crawler.Test/CrawlerServiceCollectionExtensionsTests.cs`: invert `AddHttpClientCrawler_RemovesExistingIHttpRequestResultServiceRegistration` (it asserts the defect) and add tests for the decorator chain surviving in both call orders and for the crawler resolving the keyed pipeline
- `README.md` (crawler setup sections around lines 279 and 476): describe the registration accurately
- `CHANGELOG.md`: add an `## [Unreleased]` entry (behavior change, MINOR)

## Context Resolution

None. No existing knowledge is touched: `.knowledge/` contains only the constitution, and this fix does not change any constitutional rule. (A crawler-registration knowledge node is tracked separately as audit finding KNOW6.)

## Constitution Compliance

| Principle | Status | Notes |
| --------- | ------ | ----- |
| II. Test Coverage and Quality | CONDITIONAL | One existing test asserts the defective behavior and must be inverted, not deleted. New DI tests must fail against the current code first (red), and the passing count must not drop |
| VII. Decorator Pattern Architecture | PASS | The fix restores the rule: the app's chain is never replaced; the crawler gets a separate keyed pipeline |
| I. Library-First / IV. One-Line DI | PASS | `AddHttpClientCrawler()` stays a single call with the same signatures |
| V. Observability | PASS | Console output removed; no new logging needed |
| Security | PASS | Removes the unused `DangerousAcceptAnyServerCertificateValidator` lambda; no TLS behavior changes at runtime |
| III. Multi-Targeting | CONDITIONAL | Keyed DI services require Microsoft.Extensions.DependencyInjection 8.0+, which every target (`net8.0`/`net9.0`/`net10.0`) provides through `Microsoft.AspNetCore.App`. Verify the build and tests on all three TFMs |
| VI. Versioning | CONDITIONAL | This changes what `AddHttpClientCrawler()` registers, so it is a MINOR-release behavior change. Record it under `[Unreleased]` in `CHANGELOG.md`; the version bump stays a separate commit |
| Async/Await, Code Analysis | PASS | Build must stay clean with `TreatWarningsAsErrors=true` |

## Validation Checklist

- [ ] Change addresses stated problem (decorator chain survives `AddHttpClientCrawler()` in both call orders)
- [ ] Crawler still uses the redirect/cookie-configured `SiteCrawler` client
- [ ] App that calls only `AddHttpClientCrawler()` still resolves `IHttpRequestResultService`
- [ ] No unintended side effects identified (Web demo crawler still works)
- [ ] Relevant tests updated/added, red against the old code, green on net8.0/net9.0/net10.0
- [ ] README crawler sections and CHANGELOG `[Unreleased]` updated

## Gate Acknowledgements

- **Route escalation (public behavior change)**: on 2026-12-02 the developer chose to continue ARCH1, OBS1 and SEC1 as one quickfix rather than split ARCH1 into `/devspark-specify`.
- **Branch**: the developer chose to stay on `main` instead of creating `004-fix-crawler-di-decorator-chain`.

## Implementation Notes

- Correction to the 2026-12-01 audit: it said no test covered `AddHttpClientCrawler` registration. `CrawlerServiceCollectionExtensionsTests.cs` exists and includes a test that deliberately asserts the override. So the override was intentional (to give the crawler a redirect/cookie client), and the fix keeps that intent while scoping it to the crawler.
- `SimpleSiteCrawler` uses `IHttpClientFactory` directly and is unaffected. Only `SiteCrawler` consumes `IHttpRequestResultService`.
- The keyed service is created by the DI container, so the container disposes it at scope end (keeps the `CurlCommandSaver` flush fix from `9bb3de9`).

## Completion

- **Completed**:
- **Commit**:
- **PR**:

---

Generated by /devspark-quickfix v1.0.
