# Root view and Vite

The root view renders the HTML document of the **first** visit. Later navigations are JSON only.
Pick exactly one renderer on the builder returned by `AddInertia()`.

## Option A: Razor root view (`.AddRazorRootView()`)

Works for MVC apps and minimal API apps (it registers the Razor view engine itself). The view is
`Views/Shared/App.cshtml` by default (`InertiaOptions.RootView = "App"`).

`Views/_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Flywheel
```

`Views/Shared/App.cshtml`:

```cshtml
@model Flywheel.PageObject
<!DOCTYPE html>
<html>
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>@ViewData["title"]</title>
    <vite-react-refresh />   @* React only; renders nothing in production *@
    <vite />                 @* tags for ViteOptions.Entries; or <vite entry="src/main.tsx" /> *@
</head>
<body>
    <inertia />              @* page object script + <div id="app"> *@
</body>
</html>
```

## Option B: HTML template (`.AddHtmlRootTemplate("app.html")`)

No MVC needed. The path is relative to the content root. The template is not published by default:
add `<ItemGroup><None Update="app.html" CopyToPublishDirectory="PreserveNewest" /></ItemGroup>` to
the `.csproj`. Placeholders:

| Placeholder | Output |
|---|---|
| `{{ inertia }}` | page object script + mount element |
| `{{ vite }}` | tags for the configured entries |
| `{{ vite:src/a.ts,src/b.css }}` | tags for specific entries |
| `{{ vite-react-refresh }}` | React refresh preamble (development only) |
| `{{ viewData.title }}` | HTML-encoded value from `.WithViewData("title", …)` |

Unknown placeholders throw at render time.

```html
<!DOCTYPE html>
<html>
<head>
    <meta charset="utf-8" />
    <title>{{ viewData.title }}</title>
    {{ vite }}
</head>
<body>
    {{ inertia }}
</body>
</html>
```

## Vite (`.AddVite(...)`)

`ViteOptions`:

| Option | Default | Notes |
|---|---|---|
| `Entries` | `[]` | e.g. `["src/main.tsx"]` |
| `DevServerUrl` | `http://localhost:5173` | must match `server.port`/`origin` in `vite.config` |
| `UseDevServer` | `true` in Development | set explicitly to override |
| `BuildDirectory` | `build` | folder under `wwwroot`; must match `build.outDir` and `base` |

In production, assets come from `wwwroot/<BuildDirectory>/.vite/manifest.json` and the Inertia asset
version is a hash of that manifest, so clients reload automatically after a deploy. Without `AddVite`,
set `InertiaOptions.Version` yourself.

`vite.config.ts` that matches the defaults (swap the plugin for `@vitejs/plugin-vue` or
`@sveltejs/vite-plugin-svelte`):

```ts
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig(({ command }) => ({
  base: command === 'build' ? '/build/' : '/',
  plugins: [react()],
  build: {
    manifest: true,
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    rollupOptions: { input: 'src/main.tsx' },
  },
  server: {
    port: 5173,
    strictPort: true,
    origin: 'http://localhost:5173',
    cors: true,
    watch: { ignored: ['**/bin/**', '**/obj/**', '**/wwwroot/**'] },
  },
}))
```

Add `<DefaultItemExcludes>$(DefaultItemExcludes);node_modules/**</DefaultItemExcludes>` to the web
project's `.csproj` so MSBuild ignores `node_modules`.

Development: run `npm run dev` (Vite) and `dotnet run` side by side. Production: `dotnet publish` runs the
Vite build when the project has the targets from [deployment.md](deployment.md); run the output with
`ASPNETCORE_ENVIRONMENT=Production`. `app.UseStaticFiles()` must be in the pipeline.
