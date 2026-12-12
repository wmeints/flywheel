# Flywheel – Inertia.js adapter for ASP.NET Core 11

Flywheel is a server-side adapter for [Inertia.js](https://inertiajs.com) **v3** on
ASP.NET Core 11 (`net11.0`). It lets you build single-page apps with React, Vue or
Svelte while keeping routing, controllers and data access on the server. One result
type works for both **minimal API endpoints** and **MVC controllers**.

## 1. The protocol in one page

The adapter implements the server half of the Inertia v3 protocol:

| Situation | Request | Response |
|---|---|---|
| First visit | normal `GET` | Full HTML document with `<script data-page="app" type="application/json">{page}</script><div id="app"></div>` |
| Inertia visit | `X-Inertia: true`, `X-Inertia-Version` | `200` JSON page object, headers `X-Inertia: true`, `Vary: X-Inertia` |
| Asset version mismatch | `GET` with stale `X-Inertia-Version` | `409` + `X-Inertia-Location: <current url>` (client does a full reload) |
| Partial reload | `X-Inertia-Partial-Component`, `X-Inertia-Partial-Data` / `-Except` | JSON with only the requested props (+ `always` props) |
| Redirect after `PUT`/`PATCH`/`DELETE` | Inertia request | `302` is rewritten to `303` so the browser follows with `GET` |
| External redirect | Inertia request | `409` + `X-Inertia-Location: <url>` |
| Validation errors | form post | redirect back; errors are flashed and exposed as `props.errors` (scoped with `X-Inertia-Error-Bag`) |

Page object (`camelCase` JSON):

```json
{
  "component": "Users/Index",
  "props": { "errors": {}, "users": [] },
  "url": "/users?page=2",
  "version": "6f1c…",
  "encryptHistory": false,
  "clearHistory": false,
  "deferredProps": { "default": ["stats"] },
  "mergeProps": ["users"], "prependProps": [], "deepMergeProps": [], "matchPropsOn": [],
  "flash": { "message": "Saved" }
}
```

## 2. Solution layout

```
flywheel/
├── Flywheel.slnx
├── Directory.Build.props              shared: net11.0, nullable, warnings-as-errors
├── docs/architecture.md               this document
├── src/Flywheel/                      the adapter (class library, FrameworkReference Microsoft.AspNetCore.App)
├── tests/Flywheel.Tests/              unit tests – one component at a time, no server
├── tests/Flywheel.IntegrationTests/   TestServer: minimal API + MVC hosts built in-test
├── tests/Flywheel.Samples.Tests/      WebApplicationFactory smoke tests over all three samples
└── samples/
    ├── Flywheel.Samples.Shared/       in-memory todo store, input model, shared props
    ├── Flywheel.Samples.React/        MVC controllers  + Razor root view   + React 19
    ├── Flywheel.Samples.Vue/          minimal APIs     + Razor root view   + Vue 3
    └── Flywheel.Samples.Svelte/       minimal APIs     + HTML template root (no MVC at all) + Svelte 5
```

All three samples use Vite 8 as the bundler. The samples are deliberately spread over
the integration styles so that every adapter path is exercised by a real app.

## 3. Component architecture

```
                         ┌───────────────────────────── request pipeline ─────────────────────────────┐
  HTTP ──► InertiaMiddleware ──► endpoint (minimal API lambda | MVC action) ──► InertiaResult.Execute
           │ • version check → 409              │                                     │
           │ • 302→303 for PUT/PATCH/DELETE      │ Inertia.Render("Users/Index", props) │
           │ • creates InertiaContext            ▼                                     ▼
           │                               InertiaContext (per request)        IPageFactory
           │                               share / flash / errors / history     │ shared props (options, providers, context)
           │                                                                    │ IFlashStore (errors + flash)
           │                                                                    │ PropsResolver (partial / optional / deferred / merge)
           │                                                                    │ IVersionProvider
           │                                                                    ▼
           │                                                               PageObject
           │                                         ┌──────────────────────────┴──────────────────────┐
           │                                X-Inertia: JSON (PageSerializer)               first visit: IRootViewRenderer
           │                                                                     ┌───────────────┴───────────────┐
           │                                                             RazorRootViewRenderer        HtmlTemplateRootViewRenderer
           │                                                             (<inertia />, <vite />       ({{ inertia }}, {{ vite }}
           │                                                              tag helpers)                  placeholders)
           │                                                                     └──────── ViteAssets (dev server | manifest) ─┘
```

### 3.1 Public surface

| Type | Purpose |
|---|---|
| `Inertia` (static) | Entry point used by endpoints and controllers: `Render`, `Location`, `Back`, and prop factories `Optional`, `Always`, `Defer`, `Merge`, `DeepMerge`. |
| `InertiaResult` | Implements **both** `IResult` (minimal APIs) and `IActionResult` (MVC). Fluent: `WithViewData`, `WithEncryptHistory`, `WithClearHistory`. |
| `LocationResult`, `BackResult` | External redirect (`409`/`302`) and redirect-to-referrer (with `WithErrors`/`WithFlash`). Also dual `IResult`/`IActionResult`. |
| `InertiaProp` | Wraps a value or resolver with behaviour flags: optional, always, deferred (+group), merge strategy (append / prepend / deep) and `matchOn`. Fluent, so `Inertia.Defer(...).Merge()` composes. |
| `InertiaContext` | Per-request state reached through `HttpContext.Inertia()`: `Share`, `Flash`, `WithErrors`, `EncryptHistory`, `ClearHistory`. |
| `ISharedPropsProvider` | DI hook for app-wide shared data (current user, app name …) – the equivalent of Laravel's `HandleInertiaRequests::share`. |
| `InertiaOptions` | Root view name, root element id, version, history encryption, JSON options, global shared props. |
| `ViteOptions` | Dev-server URL, build directory, manifest path, React refresh, entry points. |
| `services.AddInertia(...)` | Returns an `InertiaBuilder` with `.AddRazorRootView()`, `.AddHtmlRootTemplate(path)`, `.AddVite(...)`, `.WithSsr(...)`. |
| `SsrOptions`, `ISsrGateway`, `SsrResponse` | Server-side rendering: Node SSR server URL and bundle, timeout, excluded paths; the gateway seam; the rendered `head`/`body`. |
| `app.UseInertia()` | Adds `InertiaMiddleware`. |
| `ModelState.ToInertiaErrors()` | MVC validation → Inertia errors dictionary. `InertiaValidator.TryValidate` does the same for minimal APIs via DataAnnotations. |

### 3.2 Internal components (each unit-tested in isolation)

| Component | Responsibility |
|---|---|
| `InertiaRequest` | Parses the `X-Inertia-*` headers from an `HttpRequest` into an immutable record (pure function). |
| `PropsDictionary` | Turns an anonymous object / dictionary / POCO into an ordered `Dictionary<string, object?>`, applying the JSON naming policy to top-level keys. |
| `PropsResolver` | Applies the Inertia prop rules: drop optional/deferred on full loads, honour `only`/`except` on partial reloads for the *same* component, always include `always` props, evaluate sync/async resolvers, and collect `deferredProps`/`mergeProps`/… metadata (respecting `X-Inertia-Reset`). |
| `PageFactory` | Merges global shared props → `ISharedPropsProvider`s → per-request shares → page props, adds `errors` (error-bag aware) and `flash`, resolves version and history flags, produces a `PageObject`. |
| `PageSerializer` | `PageObject` → JSON, and HTML-safe JSON for the `<script>` element (`<` and `/` escaped). |
| `IVersionProvider` | `StaticVersionProvider` (from options) and `ViteManifestVersionProvider` (hash of `manifest.json`). |
| `IFlashStore` | Survives one redirect. `SessionFlashStore` when session is enabled, `NullFlashStore` otherwise. |
| `InertiaMiddleware` | Version mismatch → `409`; registers an `OnStarting` callback that converts `302`→`303`; reflashes data when forcing a reload. |
| `IRootViewRenderer` | `RazorRootViewRenderer` executes the Razor root view (works from minimal APIs too, via a synthetic `ActionContext`); `HtmlTemplateRootViewRenderer` fills placeholders in a static HTML file – no MVC required. |
| `ViteAssets` | Emits `<script>`/`<link>` tags: dev server (`@vite/client`, optional React refresh preamble) or production manifest (entry JS, CSS of entry and its imports, `modulepreload`s). |
| `HttpSsrGateway` | Added by `WithSsr`. Skips SSR when it is disabled, the path is excluded or the bundle is missing; otherwise posts the page JSON to `/__inertia_ssr` (Vite dev server) or `{Url}/render` (SSR server) with a timeout, and returns `{ head, body }` or `null`. |
| `SsrServer` | Hosted service added by `WithSsr`. Outside the Vite dev server, starts `node ssr/ssr.mjs` (shutting down a stale server on the port first), waits until it listens, and kills it when the app stops. |
| `ViteDevServer` | Hosted service added by `AddVite`. In development, when nothing listens at `DevServerUrl`, runs `npm install` (if `node_modules` is missing) and `npm run dev`, waits until the port accepts connections, and kills the process tree when the app stops. |
| Tag helpers | `<inertia />` (page script + root div) and `<vite entry="…" />` / `<vite-react-refresh />` for Razor root views. |

### 3.3 Key design decisions

1. **One result type for minimal APIs and MVC.** `InertiaResult : IResult, IActionResult` – the
   controller path delegates to the minimal-API path, so there is exactly one implementation.
2. **Rendering the root view is pluggable.** Razor is the natural fit for MVC apps, but a minimal-API
   app should not need MVC. The HTML template renderer covers that case; both share `ViteAssets`.
3. **Props are plain data plus an opt-in wrapper.** Anonymous objects work as-is; `InertiaProp` is only
   needed for lazy/deferred/merge behaviour. Resolvers may be sync or async and receive the request's
   `CancellationToken`.
4. **Everything per-request lives in `InertiaContext`** (an `HttpContext` feature), so middleware,
   filters, endpoints and controllers can all contribute shared data or flash without static state.
5. **Flash and errors survive one redirect through an abstraction** (`IFlashStore`); the session
   implementation is the default when `AddSession()` is configured.
6. **SSR is an HTTP call to Node.js, with client rendering as the fallback.** For first visits
   `InertiaResult` asks an `ISsrGateway` to render the page before the root view runs, and stores the
   result in `InertiaContext.SsrResponse`. The root renderers (`<inertia />`, `<inertia-head />`,
   `{{ inertia }}`, `{{ inertia-head }}`) then output the server-rendered body and head instead of the
   empty mount element. `HttpSsrGateway` posts the page object to the Vite dev server's
   `/__inertia_ssr` endpoint (from `@inertiajs/vite`) in development, and to the Inertia SSR server's
   `/render` in production. `SsrServer` (a hosted service) runs that server, `node ssr/ssr.mjs`, with
   the app. A missing bundle, an unreachable server, a timeout or a render error is logged, and
   `null` is returned, so the page is rendered on the client.

### 3.4 Out of scope for v1 (seams are in place)

Once props, infinite-scroll props, live props (`liveProps`), and dot-notation
partial reloads of nested props.

## 4. Testing strategy (red → green → refactor)

Each component is built test-first: write a failing test in `Flywheel.Tests` (red), add the minimum
code to make it pass (green), then clean up with the suite green (refactor). Components are added in
dependency order: `InertiaRequest` → `PropsDictionary` → `InertiaProp`/`PropsResolver` → `PageSerializer`
→ version providers → flash store → `PageFactory` → `InertiaResult`/`LocationResult`/`BackResult` →
`InertiaMiddleware` → root renderers → `ViteAssets` → tag helpers → DI registration.

* **Unit tests** (`Flywheel.Tests`) – `DefaultHttpContext` + a small `ServiceCollection`; no server.
* **Integration tests** (`Flywheel.IntegrationTests`) – in-memory `TestServer` hosts with minimal API
  endpoints *and* MVC controllers, driven through `HttpClient` exactly as the Inertia client would.
* **Sample smoke tests** (`Flywheel.Samples.Tests`) – `WebApplicationFactory<Program>` against each sample
  to prove the full stack (Razor/HTML root view, Vite tags, partial reloads, form round-trip).
