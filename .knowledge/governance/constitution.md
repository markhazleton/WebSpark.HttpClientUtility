<!--
Sync Impact Report:
Version: 1.2.0 → 2.0.0 (MAJOR: Principle VII's mandated decorator chain is redefined)
Applied Amendments:
  - CAP-2026-001 → Principle VII "Decorator Pattern Architecture" renamed and redefined as
    "Pipeline Composition Architecture" (transport concerns as IHttpClientBuilder handlers,
    result-level concerns around IHttpRequestResultService, Microsoft.Extensions.Http.Resilience,
    additive registration, real-pipeline tests, transition clause for the 2.x line);
    Principle I "Decorator-composable" → "Pipeline-composable"; Principle IV adds "Open pipeline";
    Principle V adds "Host-owned telemetry configuration"; Compliance Review item replaced
Modified Principles:
  - I. Library-First Design: decorator bullet → pipeline-composable bullet
  - IV. One-Line Developer Experience: added "Open pipeline" (IHttpClientBuilder access)
  - V. Observability and Diagnostics: added "Host-owned telemetry configuration"
  - VII. Decorator Pattern Architecture → VII. Pipeline Composition Architecture
Added Sections:
  - VIII. Genuine Fixes (Intent over Metrics) — developer-accepted suggested principle
Modified Sections:
  - Pull Request Requirements / Constitution Check: decorator → pipeline composition
  - Complexity Justification: example updated to pipeline composition
  - Compliance Review: pipeline item replaces decorator item; genuine-fix item added
  - Runtime Development Guidance: copilot-instructions described as pipeline specifics
Removed Sections: None
Templates Status:
  ✅ .devspark/templates/plan-template.md - no decorator/principle-VII references; aligned
  ✅ .devspark/templates/spec-template.md - no decorator/principle-VII references; aligned
  ✅ .devspark/templates/tasks-template.md - no decorator/principle-VII references; aligned
  ✅ .github/copilot-instructions.md - constitutional-requirement wording updated to 2.0.0 with the
     transition clause; its description of the current 2.x decorator code stays until the v3 change
  ⚠ README.md, /src docs site, demo Resilience page - describe the shipped 2.x behavior; update in
     the v3 change that implements Principle VII
  ✅ .knowledge/governance/decisions/ - does not exist; nothing to correct
Follow-up TODOs:
  - Decide the release that drops net8.0 (requires a MAJOR version, e.g. 3.0.0)
-->


# WebSpark.HttpClientUtility Constitution

## Core Principles

### I. Library-First Design

WebSpark.HttpClientUtility is a production-ready NuGet library. Every feature MUST be:

- **Self-contained**: Independently testable and deployable
- **Interface-based**: All services implement interfaces for testability and extensibility
- **Pipeline-composable**: Cross-cutting HTTP behavior composes as handlers on the HttpClient pipeline; result-level features compose around the result service (see Principle VII)
- **Opt-in by default**: Core functionality included; optional features enabled via configuration

**Rationale**: Library consumers need minimal setup overhead while maintaining flexibility. Composing through the HttpClient pipeline lets features combine cleanly, with each other and with the consumer's own handlers.

### II. Test Coverage and Quality (NON-NEGOTIABLE)

Testing is mandatory before any code ships:

- **Framework**: MSTest (`[TestClass]`, `[TestMethod]`, `[TestInitialize]`)
- **Mocking**: Moq library with `MockBehavior.Loose` preferred for maintainability
- **Pattern**: Arrange-Act-Assert with clear sections
- **Naming**: `MethodName_Scenario_ExpectedBehavior`
- **Coverage Target**: The passing test count MUST NOT decrease (except when tests are removed alongside the code they cover); new features and bug fixes require corresponding test coverage
- **Red-Green-Refactor**: Tests written → Tests fail → Implement → Tests pass

**Rationale**: As a published library with 300+ tests and production users, regression prevention and quality assurance are non-negotiable. Consistent patterns ensure maintainability.

### III. Multi-Targeting and Compatibility

Code MUST compile and run on ALL target frameworks:

- **Library Targets**: `net8.0`, `net9.0`, and `net10.0` (.NET 10 is LTS, supported until Nov 2028)
- **.NET 8 End of Support**: Microsoft support for .NET 8 ended on 2026-11-10. `net8.0` remains a library target because removing a target framework is a breaking change for consumers; it MUST NOT be removed in a MINOR or PATCH release and will be dropped only in the next MAJOR release, announced in `CHANGELOG.md`
- **Demo App Targeting**: `WebSpark.HttpClientUtility.Web` MUST target only the **latest stable .NET version** (currently `net10.0`). It is a demo app, not a NuGet package, and MUST NOT multi-target. Clear `<TargetFrameworks>` from `Directory.Build.props` by setting `<TargetFrameworks></TargetFrameworks>` alongside the explicit `<TargetFramework>net10.0</TargetFramework>`.
- **Test Project Conditioning**: When a test project references a web/demo project that doesn't multi-target, the `<ProjectReference>` and web-dependent test files MUST be conditioned with `Condition="'$(TargetFramework)' == 'net10.0'"` to avoid `NU1201` errors on older TFMs.
- **Breaking Changes**: Follow semantic versioning strictly (MAJOR.MINOR.PATCH)
- **Nullable Reference Types**: Enabled globally (`<Nullable>enable</Nullable>`)
- **API Stability**: Backward compatibility is critical; breaking changes require MAJOR version bump

**Rationale**: Enterprise consumers upgrade runtimes on their own schedule, so the library keeps existing targets until a MAJOR release even after Microsoft support ends; .NET 10 is the current LTS. Multi-targeting the library ensures broad adoption. The demo app pins to latest to showcase current capabilities without the overhead of maintaining older TFMs for a non-packaged project.

### IV. One-Line Developer Experience

Service registration MUST be achievable in a single, intuitive line:

- **Primary API**: `services.AddHttpClientUtility(options => {...})`
- **Quick Presets**: `AddHttpClientUtilityWithCaching()`, `AddHttpClientUtilityWithAllFeatures()`
- **Configuration Model**: Fluent options pattern with sensible defaults
- **No Boilerplate**: Library handles HttpClient factory, correlation IDs, structured logging automatically
- **Open pipeline**: Registration MUST give consumers access to the underlying `IHttpClientBuilder` so they can add handlers, configure the primary handler, or tune resilience without re-registering the library; one-line registration with presets remains the primary API

**Rationale**: Developers should spend time building features, not configuring infrastructure. Complexity is hidden behind simple APIs while advanced users can customize via options.

### V. Observability and Diagnostics

Every HTTP operation MUST be observable and traceable:

- **Correlation IDs**: Auto-generated for all requests, propagated through distributed calls
- **Structured Logging**: Rich context in all log messages (request/response details, timing, errors)
- **Telemetry**: Request duration tracking with OpenTelemetry integration support
- **Error Context**: Exceptions include request details for debugging production issues
- **Host-owned telemetry configuration**: The library publishes its `ActivitySource` and `Meter` names and builds on the built-in `System.Net.Http` activities and metrics. It MUST NOT set the host application's OpenTelemetry resource attributes (for example `service.name`). `ActivitySource` and `Meter` instances MUST be static

**Rationale**: Production debugging requires visibility. Correlation IDs enable tracing requests across services; structured logging makes log aggregation effective; telemetry enables performance monitoring.

### VI. Versioning and Release Discipline

Version management follows strict processes:

- **Semantic Versioning**: MAJOR.MINOR.PATCH with clear breaking change communication
- **Version Bump Separation**: Version increments are separate commits from feature work
- **Changelog Discipline**: Every release documented in `CHANGELOG.md` following Keep a Changelog format
- **Git Tagging**: Tags trigger automated NuGet publishing via GitHub Actions
- **Package Validation**: Baseline validation enabled to detect breaking changes
- **CI/CD Enforcement**: **ALL NuGet package publications MUST go through GitHub Actions CI/CD pipeline. Manual publishing is strictly prohibited.**

**Rationale**: As a published NuGet package, version chaos breaks consumer builds. Automated publishing reduces human error; changelog provides upgrade guidance. The GitHub Actions workflow is the single source of truth for all NuGet package releases, ensuring consistent builds, proper testing, symbol packages, and audit trails.

### VII. Pipeline Composition Architecture

Feature composition MUST follow two layers:

1. **Transport layer** (the HttpClient handler pipeline, registered on `IHttpClientBuilder`): authentication, correlation ID, request capture (curl), and resilience. Each is a `DelegatingHandler` or a resilience handler.
2. **Result layer** (around `IHttpRequestResultService`): request building, response deserialization into `HttpRequestResult<T>`, and caching of results. Result-level features MAY be decorators around `IHttpRequestResultService`.

**MUST**:

- Resilience MUST use `Microsoft.Extensions.Http.Resilience`, with at most one resilience handler per client. It MUST act on transient HTTP status codes as well as exceptions, and its state (for example the circuit breaker) MUST be shared per client name, not per DI scope
- A handler that must run once per logical request (for example correlation ID) goes outside the resilience handler; a handler that must run on every attempt (for example authentication and request capture) goes inside it
- Registration MUST be additive: no registration may remove or replace handlers, or the result service chain, that another registration added
- Caching MUST NOT hand the same mutable result instance to more than one caller
- Handler and resilience behavior MUST be tested through a real `HttpClient` with a stub primary handler, not only through mocks of the inner service

**SHOULD**:

- Result caching SHOULD use `HybridCache` (stampede protection, optional distributed tier)
- Response handling SHOULD use `HttpCompletionOption.ResponseHeadersRead` when streaming large payloads

**Transition**: This principle applies to the 3.0 line. Until the change that implements it merges, the existing 2.x decorator chain (base → cache → Polly → telemetry) is acceptable as-is, but it MUST NOT be extended with new decorators for transport concerns.

**Rationale**: The handler pipeline is where retries see real responses and where behavior composes additively; the 2.x position of the resilience decorator, outside a service that converts every failure into a result, meant it could never retry. Result-level concerns such as caching deserialized results still belong around the result service. Order still matters for correctness; it is expressed as the inside/outside-resilience placement rule.

### VIII. Genuine Fixes (Intent over Metrics)

Fixes MUST resolve the behavioral intent a check is a proxy for, not merely satisfy the metric:

- A failing test, analyzer warning, audit finding or review comment is fixed by correcting the behavior it detects, not by weakening the check, suppressing it, or reshaping code only to make it pass
- A test MUST exercise the behavior it claims to verify; a passing test that substitutes the behavior under test with a mock does not count as evidence for that behavior
- When the intended behavior cannot be met in the current change, record the gap explicitly instead of masking it

**Rationale**: Checks are proxies. In 2.x the resilience tests passed against a mocked inner service while retries never fired in production; satisfying the metric hid the defect.

## Technical Standards

### Code Analysis and Warnings

All code MUST meet high-quality standards:

- **Warning Level**: 5 (highest sensitivity)
- **Analyzers**: `EnableNETAnalyzers=true`, `AnalysisLevel=latest`
- **Warning Policy**: `TreatWarningsAsErrors=true` (set in `Directory.Build.props`); this includes NuGet audit warnings such as NU1902, so a newly published advisory against any dependency fails restore until the dependency is updated. Do not suppress audit warnings to unblock a build
- **Code Style**: `EnforceCodeStyleInBuild=true`
- **Test Exception**: CA2007 (ConfigureAwait) suppressed in test projects only

**Process**: After writing new code, run `dotnet build`; it fails on any warning. Warnings indicate real issues or non-idiomatic patterns.

### Frontend Build Tooling

The demo web app uses Vite for front-end asset compilation. The following rules apply:

- **Manifest Path**: The Vite manifest MUST NOT be written to a hidden directory (any directory starting with `.`). Use `manifest: 'vite-manifest.json'` in `vite.config.js` to output to `wwwroot/dist/vite-manifest.json`.
- **Reason**: ASP.NET Core's static web assets pipeline excludes directories starting with `.` from publish output. Using `manifest: true` (default) outputs to `.vite/manifest.json` which is silently excluded, causing runtime failures.
- **Publish Targets**: The `NpmBuild` MSBuild target MUST declare `BeforeTargets="Build;BeforePublish"` so that Vite assets are compiled in both standard build and `--no-build` publish scenarios.
- **ViteAssetTagHelper**: Must read from `Path.Combine(env.WebRootPath, "dist", "vite-manifest.json")`.

### XML Documentation

All public APIs MUST have XML documentation:

```csharp
/// <summary>
/// Brief description of what the method does.
/// </summary>
/// <param name="request">Description of parameter.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>Description of return value.</returns>
/// <exception cref="ArgumentNullException">When thrown.</exception>
```

**Rationale**: Generates IntelliSense documentation in consuming projects. Required for professional library experience.

### Async/Await Discipline

Asynchronous code MUST follow best practices:

- **Never block**: No `.Result`, `.Wait()`, or `Task.Run()` to wrap sync code
- **ConfigureAwait(false)**: Use in library code (not required in tests)
- **CancellationToken**: Accept `CancellationToken ct = default` on all async methods
- **Async all the way**: Public async methods call async dependencies

**Rationale**: Blocking async code causes deadlocks. Libraries should not capture SynchronizationContext unnecessarily.

### Dependency Management

Dependencies MUST be carefully managed:

- **Minimize Dependencies**: Evaluate necessity before adding new packages
- **Version Pinning**: Use specific versions, not ranges (avoid unexpected breaks)
- **Strong Naming**: Assembly signed with `HttpClientUtility.snk` for GAC compatibility
- **Framework References**: Use `Microsoft.AspNetCore.App` for SignalR/ObjectPool without explicit versions

**Rationale**: Each dependency increases supply chain risk and package size. Strong naming enables enterprise scenarios.

## Development Workflow

### Feature Implementation Process

1. **Specification**: Create the feature spec with `/devspark-specify` (written under the ephemeral `.devspark.work/specs/` planning root)
2. **Planning**: Generate the implementation plan with `/devspark-plan`, then tasks with `/devspark-tasks`
3. **Design**: Document data models, contracts, and architecture; durable knowledge belongs in `.knowledge/`, and source, tests, and `.knowledge/` MUST NOT reference planning artifacts (spec IDs, task IDs, or `.devspark.work/` / `.archive/` paths)
4. **Test Creation**: Write failing tests first (Red)
5. **Implementation**: Implement feature (Green)
6. **Refactoring**: Improve code quality (Refactor)
7. **Documentation**: Update README.md, XML docs, and examples
8. **Review**: All tests pass, warnings addressed, documentation complete

### Pull Request Requirements

Every PR MUST include:

- **Tests**: Corresponding test coverage for new functionality
- **Documentation**: XML docs for public APIs, README updates if user-facing
- **Changelog**: Entry in CHANGELOG.md if releasing
- **Constitution Check**: Verify pipeline composition maintained (Principle VII), no breaking changes in MINOR/PATCH
- **Build Validation**: `dotnet build` and `dotnet test` both succeed on ALL target frameworks
- **Warning Cleanup**: No new warnings introduced

### Release Process

Version bumps follow this workflow:

1. **Decide Version**: MAJOR (breaking), MINOR (feature), or PATCH (bugfix)
2. **Update Version**: Modify `<Version>`, `<FileVersion>`, and `<AssemblyVersion>` in `Directory.Build.props` (lockstep for all packages); update `PackageValidationBaselineVersion` to the last published version
3. **Update Changelog**: Add release section to `CHANGELOG.md` with date and changes
4. **Commit**: `git commit -m "chore: bump version to X.Y.Z"`
5. **Tag**: `git tag vX.Y.Z && git push origin vX.Y.Z`
6. **Automation**: GitHub Actions builds, tests, packs, publishes to NuGet.org

**NEVER**:

- ❌ Manually upload packages to NuGet.org
- ❌ Use `dotnet nuget push` locally
- ❌ Bypass the CI/CD pipeline
- ❌ Combine version bumps with feature work

**Never combine version bumps with feature work** - separate concerns for clean history. The GitHub Actions workflow is the ONLY way to publish NuGet packages.

### AI Agent Output Organization

AI-generated documentation MUST follow these rules:

- **Session Folders**: Save all AI-generated `.md` files to `/.devspark.work/copilot/session-{YYYY-MM-DD}/`
- **No Root Clutter**: Never create `.md` files in repository root (except updating existing files)
- **Date Format**: Use ISO format `YYYY-MM-DD` for session folders (e.g., `/.devspark.work/copilot/session-2025-11-02/`)
- **Exceptions**: Only update existing root-level docs (`README.md`, `CHANGELOG.md`) when explicitly requested
- **Public Static Site Boundary (MANDATORY)**: `/src` is the docs website source and `/docs` is its generated, published output; neither is archival documentation. `/src` and `/docs` MUST NOT be targeted by harvest/archive/memory cleanup workflows.
- **Archive Exclusion Rule (MANDATORY)**: Any automation that archives documentation MUST explicitly exclude `/src/**` and `/docs/**` unless a direct docs-site archival/migration is explicitly requested by a human.

**Rationale**: Keeps AI-generated documentation organized and separate from official project documentation. Prevents repository clutter.

## Repository Outputs

This repository produces three primary, independently maintained deliverables. Each has distinct audiences, hosting, and update cadence.

### Output 1 — NuGet Packages (Library)

| Package | NuGet URL |
|---------|-----------|
| `WebSpark.HttpClientUtility` | <https://www.nuget.org/packages/WebSpark.HttpClientUtility> |
| `WebSpark.HttpClientUtility.Crawler` | <https://www.nuget.org/packages/WebSpark.HttpClientUtility.Crawler> |
| `WebSpark.HttpClientUtility.Testing` | <https://www.nuget.org/packages/WebSpark.HttpClientUtility.Testing> |

- Published via GitHub Actions CI/CD on `v*.*.*` tag push. Manual publishing is **strictly prohibited**.
- Multi-targets: `net8.0;net9.0;net10.0` (all three packages). Lockstep versioning across all packages, set in `Directory.Build.props`.
- Source: `WebSpark.HttpClientUtility/`, `WebSpark.HttpClientUtility.Crawler/`, `WebSpark.HttpClientUtility.Testing/`

### Output 2 — Static GitHub Pages Info Site

- **URL**: <https://httpclientutility.makeboldspark.com/>
- **Source**: `/src/` (Eleventy templates, pages, and data); generated output in `/docs/`, served by GitHub Pages from the `main` branch
- **Purpose**: NuGet package documentation — getting started, API reference, features, examples
- **Technology**: Eleventy static site generator. The `publish-docs.yml` workflow runs `npm ci` and `npm run build` in `src/` on every push to `main` that touches `src/**`, then commits the regenerated `docs/`
- **Editing Rule**: Change the site in `/src/`, never by hand-editing `/docs/`; hand edits are overwritten by the next build
- **Governance**: `/src/**` and `/docs/**` MUST NOT be targeted by any archive/harvest/cleanup automation
- **Cross-link**: MUST include a visible link to the HttpClientDecorator demo site

### Output 3 — HttpClientDecorator Demo Site

- **URL**: <https://httpclientdecorator.makeboldspark.com/>
- **Source**: `WebSpark.HttpClientUtility.Web/` (ASP.NET Core MVC)
- **Purpose**: Live interactive demonstration of the decorator pattern, caching, resilience, crawling, batch execution
- **Technology**: ASP.NET Core MVC + Vite (front-end assets)
- **Target Framework**: `net10.0` only (single TFM — not multi-targeted; always the latest stable .NET)
- **Cross-link**: MUST include a visible link to the GitHub Pages info site
- **Publish**: Folder publish to hosting provider. Run `dotnet publish` (without `--no-build` to ensure Vite runs)

### Cross-Site Linking Rule

Both sites MUST maintain mutual navigation links so users can easily move between:

- Package documentation ↔ Live demo
- Both sites ↔ GitHub repository and NuGet package page

## Governance

### Constitution Authority

This constitution supersedes all other development practices and guidelines. When conflicts arise between this document and other documentation, this constitution takes precedence.

### Amendment Process

Constitution amendments require:

1. **Proposal**: Document proposed changes with rationale
2. **Impact Analysis**: Identify affected templates, code patterns, and workflows
3. **Version Bump**: Increment constitution version per semantic versioning
4. **Sync Propagation**: Update dependent templates (plan-template.md, spec-template.md, tasks-template.md)
5. **Commit**: Record changes in Sync Impact Report (HTML comment at top of file)

### Complexity Justification

Any violation of constitutional principles (e.g., breaking pipeline composition, adding unjustified dependencies) MUST be explicitly justified in the implementation plan with:

- **Why Needed**: Specific technical requirement
- **Alternatives Rejected**: Simpler options considered and why they're insufficient
- **Mitigation**: How to minimize impact and maintain architectural integrity

### Compliance Review

All implementations MUST verify:

- [ ] Multi-targeting: Library compiles on .NET 8, .NET 9, AND .NET 10
- [ ] Target removal: No target framework dropped outside a MAJOR release
- [ ] Demo app: Targets only `net10.0` (single TFM, not multi-targeted)
- [ ] Testing: MSTest tests included and passing; new features require corresponding test coverage
- [ ] Pipeline: transport concerns are handlers on `IHttpClientBuilder`; result-level concerns wrap `IHttpRequestResultService`; registration is additive; resilience is tested through a real `HttpClient` pipeline
- [ ] Genuine fixes: each fix corrects the behavior its check detects; no check weakened or suppressed to pass
- [ ] One-Line DI: Registration remains simple for consumers
- [ ] Documentation: XML docs on public APIs, README updated if user-facing
- [ ] Versioning: Breaking changes trigger MAJOR version, features trigger MINOR
- [ ] Warnings: Build succeeds with `TreatWarningsAsErrors=true` (no suppressions added to bypass)
- [ ] Frontend: Vite manifest at `wwwroot/dist/vite-manifest.json` (not hidden directory)

### Runtime Development Guidance

For detailed development guidance during implementation, refer to `.github/copilot-instructions.md`, which provides:

- Architecture patterns (pipeline composition specifics)
- Common pitfalls to avoid
- Integration point details (Polly, SignalR, OpenTelemetry, Memory Cache)
- File structure and key files for changes
- Testing patterns and standards
- Questions to ask before implementing

**Version**: 2.0.0 | **Ratified**: 2025-11-02 | **Last Amended**: 2026-12-02
