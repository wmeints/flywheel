---
name: flywheel
description: Build Inertia.js v3 apps on ASP.NET Core with the Flywheel NuGet package (React, Vue or Svelte + Vite, server-side routing, no API layer). Use when a project references Flywheel, or when the user wants to add Inertia to an ASP.NET Core app, render Inertia pages from minimal API endpoints or MVC controllers, or work with shared props, deferred/optional/merge props, validation errors, flash messages, Inertia redirects, the Razor or HTML root view, the Vite integration, server-side rendering (SSR) with Node.js, or publishing/deploying the app with its client assets.
---

# Flywheel: Inertia.js v3 for ASP.NET Core

Flywheel is the server half of the [Inertia.js](https://inertiajs.com) v3 protocol for ASP.NET Core
(`net11.0`). Endpoints return a **page component name plus props** instead of JSON or HTML; the
Inertia client (`@inertiajs/react`, `@inertiajs/vue3` or `@inertiajs/svelte`) renders the page.
There is no separate API layer: routing, auth, validation and data access stay on the server.

- NuGet package: `Flywheel` (`dotnet add package Flywheel`)
- Namespace for endpoint code: `using Flywheel;`
- DI extensions (`AddInertia`, `UseInertia`) live in the ASP.NET namespaces, so no extra `using`.
- One result type, `InertiaResult`, implements both `IResult` (minimal APIs) and `IActionResult` (MVC).

## Before you change anything

1. Find the `Program.cs` and check which **root view** the app uses: `.AddRazorRootView()` or
   `.AddHtmlRootTemplate("app.html")`. Keep using that one.
2. Find the client entry (`src/main.ts(x)`) and the pages folder (usually `src/Pages/**`). The string
   passed to `Inertia.Render("Users/Index", …)` must match a file `src/Pages/Users/Index.{tsx,vue,svelte}`
   as resolved there.
3. Props are serialized with `JsonSerializerDefaults.Web`: C# `PascalCase` becomes `camelCase` on the client.

## Setup (new project)

```csharp
var builder = WebApplication.CreateBuilder(args);

// Session is required for flash data and validation errors to survive a redirect.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

builder.Services.AddInertia(options => { /* optional: options.Share("appName", "Acme") */ })
    .AddRazorRootView()                       // or .AddHtmlRootTemplate("app.html") for no MVC at all
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .AddSharedProps<AppSharedProps>();        // optional, see "Shared props"

var app = builder.Build();

app.UseStaticFiles();
app.UseSession();   // before UseInertia
app.UseInertia();   // before the endpoints that render Inertia pages
// app.MapControllers(); and/or app.MapGet(...)
app.Run();
```

Add `builder.Services.AddControllersWithViews()` only when the app uses MVC controllers.
Root view and Vite configuration details: [references/root-view-and-vite.md](references/root-view-and-vite.md).
Client entry files for React, Vue and Svelte: [references/client.md](references/client.md).
Server-side rendering with Node.js: [references/ssr.md](references/ssr.md).

**Always make the app publishable as part of setup:** add the MSBuild targets from
[references/deployment.md](references/deployment.md) to the web project's `.csproj`, so
`dotnet publish` runs `npm ci` + `vite build` and includes `wwwroot/build` in the output. Do this
for every new Flywheel app, and when an existing one lacks it. Verify with a `dotnet publish` that
`wwwroot/build/.vite/manifest.json` ends up in the publish folder.

**Use one package manager for development and deployment.** If the app calls `.WithPnpm()` (or has a
`pnpm-lock.yaml`), pnpm must be used everywhere: use the pnpm variant of the publish targets
([references/deployment.md](references/deployment.md#pnpm)), `pnpm` in Dockerfiles and CI, and commit
`pnpm-lock.yaml`, not `package-lock.json`. Never mix in `npm ci`/`npm install`: it ignores the pnpm
lockfile and installs different versions than development. The reverse also holds: if the project
uses pnpm for deployment, add `.WithPnpm()` so `dotnet run` uses it too.

## Rendering pages

```csharp
// Minimal API
app.MapGet("/users", (UserStore users) =>
    Inertia.Render("Users/Index", new { Users = users.All() })
        .WithViewData("title", "Users"));          // view data goes to the root view, not to props

// MVC
public class UsersController(UserStore users) : Controller
{
    [HttpGet("/users")]
    public IActionResult Index() => Inertia.Render("Users/Index", new { Users = users.All() });
}
```

Props may be an anonymous object, a POCO or a `Dictionary<string, object?>` (dictionary keys are sent
as-is, object property names get the camelCase policy). Other fluent methods on `InertiaResult`:
`WithStatusCode(int)`, `WithEncryptHistory(bool = true)`, `WithClearHistory()`.

## Forms: validation, flash and redirects

The Inertia pattern is **POST → validate → redirect**. Never return a page with errors from a POST.

```csharp
// Minimal API (no ModelState): validate with DataAnnotations
app.MapPost("/users", (CreateUser input, UserStore users, HttpContext context) =>
{
    if (!InertiaValidator.TryValidate(input, out var errors))
        return Inertia.Back().WithErrors(errors);              // → props.errors / form.errors

    users.Add(input);
    context.Inertia().Flash("success", "User created.");       // → page.flash.success
    return Results.Redirect("/users");
});

// MVC
[HttpPost("/users")]
public IActionResult Create([FromBody] CreateUser input)
{
    if (!ModelState.IsValid)
        return Inertia.Back().WithErrors(ModelState.ToInertiaErrors());

    users.Add(input);
    HttpContext.Inertia().Flash("success", "User created.");
    return RedirectToAction(nameof(Index));
}
```

- MVC actions receiving Inertia form posts need `[FromBody]`: the client sends JSON.
- Error keys are camelCased (`Title` → `title`) to match client form fields.
- `Inertia.Back(fallbackUrl = "/")` redirects to the `Referer`. It also takes `.WithError(field, msg)`
  and `.WithFlash(key, value)`.
- A plain `Results.Redirect` / `RedirectToAction` is fine; `UseInertia` turns `302` into `303` after
  `PUT`/`PATCH`/`DELETE` automatically.
- `Inertia.Location(url)` forces a full page visit (external sites, non-Inertia pages, file downloads).
  Use it instead of `Redirect` whenever the target is not an Inertia page.
- Flash and errors need `AddSession()` + `UseSession()` before `UseInertia()`; without a session they
  are silently lost across the redirect.

## Props with special loading behaviour

```csharp
Inertia.Render("Users/Index", new
{
    Users  = Inertia.Merge(users.Page(page)).MatchOn("id"), // append to the list the client has (infinite lists)
    Stats  = Inertia.Defer(users.StatsAsync),               // fetched by the client after the first render
    Chart  = Inertia.Defer(users.ChartAsync, "charts"),     // deferred props in one group load together
    Filter = Inertia.Optional(() => users.Filters()),       // only when a partial reload asks for it
    Auth   = Inertia.Always(currentUser),                   // even on partial reloads that did not ask for it
});
```

Resolvers can be `Func<T>`, `Func<Task<T>>` or `Func<CancellationToken, Task<T>>`. Details, the merge
variants and the matching client code: [references/props.md](references/props.md).

## Shared props

Data every page needs (current user, app name, permissions) goes in shared props, in this order of
precedence (later wins): `options.Share(key, value)` → `ISharedPropsProvider`s →
`HttpContext.Inertia().Share(key, value)` (per request, e.g. from middleware or a filter) → page props.

```csharp
public sealed class AppSharedProps : ISharedPropsProvider
{
    public ValueTask<object?> GetSharedPropsAsync(HttpContext context) =>
        ValueTask.FromResult<object?>(new
        {
            Auth = new { User = context.User.Identity?.Name },
        });
}
// builder.Services.AddInertia().AddSharedProps<AppSharedProps>();  (registered as scoped)
```

## History encryption

`AddInertia(o => o.EncryptHistory = true)` for all pages, `.WithEncryptHistory()` per result or
`HttpContext.Inertia().EncryptHistory()` per request. Call `.WithClearHistory()` /
`HttpContext.Inertia().ClearHistory()` on logout.

## Server-side rendering

`.WithSsr()` (after `.AddVite(...)`) renders first visits with Node.js. It needs the `@inertiajs/vite`
plugin, an SSR build (`vite build --ssr` → `ssr/ssr.mjs`), a client entry **without** a `setup`
callback, and `<inertia-head />` / `{{ inertia-head }}` in the root view's `<head>`. Rendering falls
back to the client on any failure. Opt out with `.WithoutSsr()` on a result,
`HttpContext.Inertia().WithoutSsr()`, or `SsrOptions.ExcludePaths(...)`. Full setup, options and
troubleshooting: [references/ssr.md](references/ssr.md).

## Not supported (do not try to use)

Once props, infinite scroll props, live props, and dot-notation partial
reloads of nested props. Suggest an alternative (for example `Merge` + `Optional` for infinite
scrolling) instead of inventing an API.

## Common mistakes

| Symptom | Cause / fix |
|---|---|
| Errors or flash never show up | Missing `AddSession()`/`UseSession()`, or `UseSession()` comes after `UseInertia()`. |
| `Unknown page: X` in the browser | Component name in `Inertia.Render` does not match the file path under `src/Pages/`. |
| Endless full page reloads | Asset version mismatch loop; the `X-Inertia-Version` differs every request. Check `InertiaOptions.Version` or the Vite manifest. |
| Blank page in production | Client assets not published (add the targets from [references/deployment.md](references/deployment.md)), or `ViteOptions.BuildDirectory` does not match `build.outDir`/`base` in `vite.config`. |
| Redirect to an external URL shows in a modal / fails | Use `Inertia.Location(url)`, not `Redirect`. |
| MVC form post binds `null` | Add `[FromBody]`; Inertia posts JSON. |
| `The placeholder '{{ vite }}' needs Vite` | Call `.AddVite()` on the builder returned by `AddInertia()`. |
