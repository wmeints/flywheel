# Props reference

All prop helpers are static methods on `Flywheel.Inertia` and return an `InertiaProp`. `InertiaProp` is an
immutable record with fluent modifiers, so helpers compose: `Inertia.Defer(load).Merge()`.

| Helper | Initial visit | Partial reload | Client side |
|---|---|---|---|
| plain value | sent | sent only if requested (`only`) or not excluded (`except`) | `props.x` |
| `Inertia.Optional(resolver)` | **not** sent, resolver not called | sent only when requested by name | `router.reload({ only: ['x'] })` |
| `Inertia.Always(value)` | sent | **always** sent, even when not requested | `props.x` |
| `Inertia.Defer(resolver, group = "default")` | **not** sent; listed in `deferredProps` | client fetches it right after render; same group = one request | `<Deferred data="x" fallback={…}>` |
| `Inertia.Merge(value)` | sent | client **appends** to its current value | infinite lists / "load more" |
| `Inertia.DeepMerge(value)` | sent | client merges recursively | nested objects |

Modifiers on any `InertiaProp`:

- `.Merge()` – append (arrays) on the client
- `.Prepend()` – prepend instead of append
- `.DeepMerge()` – recursive merge
- `.MatchOn("id")` – merge items by key instead of blindly appending (avoids duplicates)

Resolver overloads for `Optional` and `Defer`: `Func<T>`, `Func<Task<T>>` and
`Func<CancellationToken, Task<T>>` (receives `HttpContext.RequestAborted`). Use the lazy forms for
anything expensive: they only run when the prop is actually sent. A plain value is always computed, even if
the partial reload drops it, so wrap expensive plain values in a lambda via `Optional` or `Defer`.

Partial reload rules (`X-Inertia-Partial-Data` / `-Except`) only apply when the reload targets the *same*
component; otherwise the full prop set is rendered. The client can reset merged props with
`router.reload({ reset: ['users'] })`.

## Examples

### "Load more" pagination

```csharp
app.MapGet("/posts", (int? page, PostStore posts) =>
{
    var current = page ?? 1;
    return Inertia.Render("Posts/Index", new
    {
        Posts = Inertia.Merge(posts.Page(current)).MatchOn("id"),
        NextPage = posts.HasPage(current + 1) ? current + 1 : (int?)null,
    });
});
```

```tsx
router.reload({ data: { page: nextPage }, only: ['posts', 'nextPage'] })
```

### Deferred props

```csharp
Inertia.Render("Dashboard", new
{
    User = user,
    Stats = Inertia.Defer(ct => stats.LoadAsync(ct)),
    Revenue = Inertia.Defer(ct => reports.RevenueAsync(ct), "reports"),
    Churn = Inertia.Defer(ct => reports.ChurnAsync(ct), "reports"),
});
```

```tsx
import { Deferred } from '@inertiajs/react'

<Deferred data="stats" fallback={<Spinner />}>
  <Stats />
</Deferred>
```

## Errors and flash on the client

- Validation errors: `props.errors` (and `form.errors` with `useForm`). Error bags are supported: when
  the client sends `errorBag: 'createUser'`, errors arrive as `props.errors.createUser`.
- Flash data: `page.flash` (top level of the page object, not in props), e.g.
  `usePage().flash?.success`.
