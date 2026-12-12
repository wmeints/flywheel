# Flywheel

An [Inertia.js](https://inertiajs.com) v3 server-side adapter for ASP.NET 
Core 11. Build React, Vue or Svelte single-page apps with server-side routing 
and controllers — no API layer needed. One result type serves both
**minimal API endpoints** and **MVC controllers**.

See [docs/architecture.md](https://github.com/wmeints/flywheel/blob/main/docs/architecture.md) for the design.

## Quick start

Pick the approach that fits your app. All three share the same `Inertia` result 
type, props helpers and middleware; they differ in how endpoints are declared 
and how the root HTML document is rendered.

### MVC controllers with a Razor root view

The first approach is via MVC. You can configure the MVC controllers with views
as normal, and then configure the inertia adapter with [Vite](https://vite.dev/).

Start with configuring MVC in the application entrypoint, and then setup session 
support for keeping track of the [flash data](https://laravel.com/inertia/docs/flash-data)
and [validation](https://laravel.com/inertia/docs/validation) messages.

```csharp
builder.Services.AddControllersWithViews();

// Add this for flash data and validation message support.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();    

// This is the core of the inertia support.
builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.tsx"]);

var app = builder.Build();

app.UseStaticFiles();
app.UseSession();
app.UseInertia();
app.MapControllers();
```

After configuring the application middleware, you can use inertia from your
controllers with logic similar to this:

```csharp
public class UsersController(UserStore users) : Controller
{
    [HttpGet("/users")]
    public IActionResult Index() => Inertia.Render("Users/Index", new { Users = users.All() });

    [HttpPost("/users")]
    public IActionResult Create([FromBody] CreateUser input)
    {
        if (!ModelState.IsValid)
            return Inertia.Back().WithErrors(ModelState.ToInertiaErrors()); // shows up as props.errors / form.errors

        users.Add(input);
        HttpContext.Inertia().Flash("success", "User created."); // shows up as page.flash
        return RedirectToAction(nameof(Index));
    }
}
```

Make sure to create the root razor view to host the client-side code.
The following sample code show the structure of the Razor root view 
(`Views/Shared/App.cshtml`, with `@addTagHelper *, Flywheel` in 
`_ViewImports.cshtml`):

```cshtml
@model Flywheel.PageObject
<!DOCTYPE html>
<html>
<head>
    <title>@ViewData["title"]</title>
    <vite-react-refresh />   @* React only, renders nothing in production *@
    <vite />
</head>
<body><inertia /></body>
</html>
```

For the full example, take a look at 
[/samples/Flywheel.Samples.React](./samples/Flywheel.Samples.React/)

### Minimal APIs with a Razor root view

Many people will use minimal APIs in their application. You can integrate the 
inertia in these applications with the following code: 

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.ts"]);

var app = builder.Build();

app.UseStaticFiles();
app.UseSession();
app.UseInertia();

app.MapGet("/users", (UserStore users) => Inertia.Render("Users/Index", new
{
    Users = users.All(),
    Stats = Inertia.Defer(users.StatsAsync),          // fetched by the client after the first render
    Filters = Inertia.Optional(() => users.Filters()), // only on partial reloads that ask for it
}));

app.MapPost("/users", (CreateUser input, UserStore users, HttpContext context) =>
{
    if (!InertiaValidator.TryValidate(input, out var errors))
        return Inertia.Back().WithErrors(errors);    // shows up as props.errors / form.errors

    users.Add(input);
    context.Inertia().Flash("success", "User created."); // shows up as page.flash
    return Results.Redirect("/users");
});
```

The root view is the same `Views/Shared/App.cshtml` as in the MVC approach. Make
sure to check out [samples/Flywheel.Samples.Vue](samples/Flywheel.Samples.Vue/)
for the full code.

### Minimal APIs with an HTML template root (no MVC)

In this approach we don't use any razor pages. Endpoints are mapped exactly 
as in the previous approach; only the root document registration changes:

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddInertia()
    .AddHtmlRootTemplate("app.html")
    .AddVite(vite => vite.Entries = ["src/main.ts"]);
```

Root template (`app.html`), using `{{ inertia }}`, `{{ vite }}`, `{{ vite-react-refresh }}`, `{{ inertia-head }}` (for
[server-side rendering](#server-side-rendering)) and `{{ viewData.title }}`:

```html
<!DOCTYPE html>
<html>
<head>
    <title>{{ viewData.title }}</title>
    {{ vite }}
</head>
<body>
    {{ inertia }}
</body>
</html>
```

Look at [samples/Flywheel.Samples.Svelte](samples/Flywheel.Samples.Svelte/) for
the full explanation of this method.

### Features

| Inertia feature                                                                            | API                                                                                         |
| ------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------- |
| [Pages, shared data](https://laravel.com/inertia/docs/shared-data)                         | `Inertia.Render`, `ISharedPropsProvider`, `options.Share`, `HttpContext.Inertia().Share`    |
| [Partial reloads, optional/always props](https://laravel.com/inertia/docs/partial-reloads) | `Inertia.Optional`, `Inertia.Always`                                                        |
| [Deferred props (with groups)](https://laravel.com/inertia/docs/deferred-props)            | `Inertia.Defer(resolver, group)`                                                            |
| [Merging props](https://laravel.com/inertia/docs/merging-props)                            | `Inertia.Merge`, `Inertia.DeepMerge`, `.Prepend()`, `.MatchOn("id")`                        |
| [Validation errors, error bags](https://laravel.com/inertia/docs/validation)               | `Inertia.Back().WithErrors`, `ModelState.ToInertiaErrors()`, `InertiaValidator.TryValidate` |
| [Flash data](https://laravel.com/inertia/docs/flash-data)                                  | `HttpContext.Inertia().Flash`, `Inertia.Back().WithFlash`                                   |
| [Asset versioning](https://laravel.com/inertia/docs/redirects#external-redirects)          | `InertiaOptions.Version`, or the Vite manifest hash with `AddVite`                          |
| [External redirects](https://laravel.com/inertia/docs/redirects#external-redirects)        | `Inertia.Location(url)`                                                                     |
| [303 after PUT/PATCH/DELETE](https://laravel.com/inertia/docs/redirects#303-response-code) | automatic (`UseInertia`)                                                                    |
| [History encryption](https://laravel.com/inertia/docs/history-encryption)                  | `InertiaOptions.EncryptHistory`, `.WithEncryptHistory()`, `.WithClearHistory()`             |
| [Server-side rendering](https://laravel.com/inertia/docs/server-side-rendering)            | `.WithSsr()`, `<inertia-head />`, `.WithoutSsr()`, `SsrOptions.ExcludePaths`                 |

Not yet supported: once props, infinite scroll props, live props.

### Server-side rendering

Flywheel renders the first visit to a page with Node.js, the same way Inertia does
[in Laravel](https://laravel.com/inertia/docs/server-side-rendering). The browser gets the page's
HTML at once, and the client hydrates it.

```csharp
builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .WithSsr();
```

```cshtml
<head>
    ...
    <vite />
    <inertia-head />   @* {{ inertia-head }} in an HTML template *@
</head>
```

On the client, install the `@inertiajs/vite` plugin (`npm install -D @inertiajs/vite`), add it with an
SSR build, and remove the `setup` callback from `createInertiaApp`, so it hydrates server-rendered pages.
The plugin turns the same entry file into the server renderer, so no separate `ssr.tsx` is needed:

```ts
// vite.config.ts
plugins: [react(), inertia({ ssr: { entry: 'src/main.tsx', port: 13714, host: '127.0.0.1' } })],
build: isSsrBuild
  ? { outDir: 'ssr', rollupOptions: { input: 'src/main.tsx', output: { entryFileNames: 'ssr.mjs' } } }
  : { /* client build as before */ },
ssr: command === 'build' ? { noExternal: true } : undefined,
```

```json
"build": "vite build && vite build --ssr"
```

- **Development:** the Vite dev server renders pages at `/__inertia_ssr`, with hot reloading. There is
  no separate process.
- **Production:** Flywheel starts `node ssr/ssr.mjs` with the app (Laravel's `inertia:start-ssr`)
  and posts each first visit to `http://127.0.0.1:13714/render`. Set `StartServer = false` and `Url`
  to use an SSR server that runs elsewhere.
- **Failures** (missing bundle, server down, timeout, render error) fall back to client side
  rendering and are logged. `ThrowOnError = true` makes them throw instead, which is useful in tests.

Configure SSR with `SsrOptions`, and turn it off for some pages:

```csharp
builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .WithSsr(ssr =>
    {
        ssr.Timeout = TimeSpan.FromSeconds(2);   // per render, then client side rendering
        ssr.ExcludePaths("admin/*", "dashboard"); // always render these on the client
    });

app.MapGet("/editor", () => Inertia.Render("Editor").WithoutSsr()); // one response
// HttpContext.Inertia().WithoutSsr() does the same for the current request, from middleware or filters.
```

**Deploying:** production hosts need Node.js at run time to run `ssr/ssr.mjs`. The bundle is
self-contained (no `node_modules` needed), but it must be published with the app: see the `ViteSsrDir`
lines in the samples' `.csproj` files and
[skills/flywheel/references/deployment.md](skills/flywheel/references/deployment.md).

All three samples use SSR. See [skills/flywheel/references/ssr.md](skills/flywheel/references/ssr.md)
for every option, publishing and troubleshooting.

## Agent skill

This repository ships an [agent skill](skills/flywheel/SKILL.md) that teaches
Claude Code (and other coding agents) how to use Flywheel: setup, rendering pages,
forms and validation, the prop helpers, the root view and Vite. Add it to your
project with the [`skills`](https://github.com/vercel-labs/skills) CLI:

```sh
npx skills add wmeints/flywheel --skill flywheel -a claude-code
```

Leave out `-a claude-code` to choose your agents interactively, or add `-g` to
install it for your user instead of the project. Pin a release with
`wmeints/flywheel@<tag>`.

## Samples

| Sample                            | Server style    | Root view     | Frontend | URL                   |
| --------------------------------- | --------------- | ------------- | -------- | --------------------- |
| `samples/Flywheel.Samples.React`  | MVC controllers | Razor         | React 19 | http://localhost:5100 |
| `samples/Flywheel.Samples.Vue`    | minimal APIs    | Razor         | Vue 3    | http://localhost:5200 |
| `samples/Flywheel.Samples.Svelte` | minimal APIs    | HTML template | Svelte 5 | http://localhost:5300 |

All use Vite 8. Run one in development:

```sh
cd samples/Flywheel.Samples.React
dotnet run           # runs npm install if needed and starts the Vite dev server on :5173
```

In development `AddVite()` starts the Vite dev server (`npm run dev`) with the app and stops it when the
app stops. If something already listens on `ViteOptions.DevServerUrl` (for example `npm run dev` in another
terminal) that server is used instead. Turn it off with `vite.StartDevServer = false`.

To use pnpm instead of npm (`pnpm install` and `pnpm run dev`), add `.WithPnpm()`:

```csharp
builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .WithPnpm();
```

For production assets run `npm run build` (outputs to `wwwroot/build`, and the SSR bundle to `ssr/ssr.mjs`) and start with `ASPNETCORE_ENVIRONMENT=Production`.

## Tests

```sh
dotnet test --solution Flywheel.slnx
```

* `tests/Flywheel.Tests` – unit tests per component (168)
* `tests/Flywheel.IntegrationTests` – the protocol end to end against an in-memory minimal API host and MVC host (20)
* `tests/Flywheel.Samples.Tests` – smoke tests against the three samples (9)
