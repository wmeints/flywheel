# Server-side rendering (SSR)

With `.WithSsr()`, the first visit to a page is rendered to HTML by Node.js, as in Inertia's
[Laravel SSR](https://laravel.com/inertia/docs/server-side-rendering). The browser shows content
before the JavaScript loads, and the client then hydrates it. Inertia visits after the first one are
plain JSON, as before. If rendering fails for any reason, the page is rendered on the client.

| Where | Who renders | What Flywheel calls |
|---|---|---|
| Development (Vite dev server) | the `@inertiajs/vite` plugin inside the dev server, with hot reload | `POST {ViteOptions.DevServerUrl}/__inertia_ssr` |
| Production | `node ssr/ssr.mjs`, started by Flywheel with the app (like `php artisan inertia:start-ssr`) | `POST {SsrOptions.Url}/render` (default `http://127.0.0.1:13714`) |

Both endpoints take the page object as JSON and answer `{ "head": [...], "body": "..." }`.

## 1. Server

```csharp
builder.Services.AddInertia()
    .AddRazorRootView()                       // or .AddHtmlRootTemplate("app.html")
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .WithSsr();                                // after AddVite
```

The root view's `<head>` gets the server-rendered head elements (`<Head>` title, meta tags, and the
dev server's CSS links):

```cshtml
    <vite />
    <inertia-head />          @* HTML template: {{ inertia-head }} *@
</head>
<body>
    <inertia />               @* now holds the server-rendered page when SSR succeeds *@
```

`SsrOptions`:

| Option | Default | Notes |
|---|---|---|
| `Enabled` | `true` | turn off from config/tests without removing `WithSsr()` |
| `Url` | `http://127.0.0.1:13714` | must match `ssr.port`/`ssr.host` of the `@inertiajs/vite` plugin |
| `BundlePath` | `ssr/ssr.mjs` | relative to the content root; output of `vite build --ssr` |
| `EnsureBundleExists` | `true` | skip SSR when the bundle is missing; set `false` when the SSR server runs elsewhere |
| `StartServer` | `true` | run `node {BundlePath}` with the app; set `false` for a sidecar/separate process |
| `NodeCommand` | `node` | e.g. `bun` |
| `StartTimeout` | 30 s | how long startup waits for the SSR server |
| `Timeout` | 5 s | per render; then falls back to client rendering |
| `ThrowOnError` | `false` | throw instead of falling back; for tests only |
| `ExcludePaths("admin/*", "dashboard")` | none | render these paths on the client only (`*` matches anything) |

Per response: `Inertia.Render(...).WithoutSsr()`. Per request (middleware, filters):
`HttpContext.Inertia().WithoutSsr()`.

## 2. Client

Install the plugin: `npm install -D @inertiajs/vite`.

`src/main.ts(x)` must **not** pass a `setup` callback. Without one, `createInertiaApp` hydrates the
server-rendered HTML (`data-server-rendered`) or renders from scratch when SSR was skipped. The
plugin also turns this same file into the server renderer, so no separate `ssr.tsx` is needed. See
[client.md](client.md).

`vite.config.ts` (swap the framework plugin and the entry for Vue/Svelte):

```ts
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import inertia from '@inertiajs/vite'

export default defineConfig(({ command, isSsrBuild }) => ({
  base: command === 'build' ? '/build/' : '/',
  plugins: [react(), inertia({ ssr: { entry: 'src/main.tsx', port: 13714, host: '127.0.0.1' } })],
  build: isSsrBuild
    ? { outDir: 'ssr', emptyOutDir: true, rollupOptions: { input: 'src/main.tsx', output: { entryFileNames: 'ssr.mjs' } } }
    : { manifest: true, outDir: 'wwwroot/build', emptyOutDir: true, rollupOptions: { input: 'src/main.tsx' } },
  // Self-contained bundle: runs without node_modules after dotnet publish.
  ssr: command === 'build' ? { noExternal: true } : undefined,
  server: {
    port: 5173, strictPort: true, origin: 'http://localhost:5173', cors: true,
    watch: { ignored: ['**/bin/**', '**/obj/**', '**/wwwroot/**', '**/ssr/**'] },
  },
}))
```

`package.json`: `"build": "vite build && vite build --ssr"`. Add `ssr/` to `.gitignore`.

## 3. Publish

Add the `ViteSsrDir` lines from [deployment.md](deployment.md) so `ssr/` ships with the app. The
production host (or container image) needs **Node.js** at run time. Without it, `SsrServer` logs an
error and pages are rendered on the client.

## Writing SSR-safe components

Code runs in Node.js during the first render: no `window`, `document` or `localStorage` at module
level or during render. Move it into `useEffect` / `onMounted` / `onMount`, or guard it with
`typeof window !== 'undefined'`. Render the same markup on the server and the client (no `Date.now()`
or random values in the output), otherwise hydration warns about mismatches.

## Troubleshooting

| Symptom | Cause / fix |
|---|---|
| Page source has an empty `<div id="app">` | SSR fell back. Check the log for "Rendering 'X' on the client: …" (bundle missing, server not reachable, render error with a hint). |
| "the SSR bundle … does not exist" | `npm run build` did not run `vite build --ssr`, or `BundlePath` does not match the SSR `outDir`/`entryFileNames`. |
| "did not listen at … within" | `SsrOptions.Url` differs from the plugin's `ssr.port`/`ssr.host`. |
| Dev: first request after start is not server rendered | Expected: the dev server answers `null` while it loads the SSR modules. |
| `Cannot find module 'react'` when running the bundle | Missing `ssr.noExternal: true` for builds; the bundle expects `node_modules`. |
| Hydration mismatch warnings | Non-deterministic render output, or a `setup` callback still calling `createRoot`/`createApp`/`mount`. |
