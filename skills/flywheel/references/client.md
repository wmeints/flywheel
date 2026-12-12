# Client entry points

Install the Inertia v3 client for the framework plus Vite and its plugin, for example
`npm install @inertiajs/react react react-dom` and `npm install -D vite @vitejs/plugin-react`.

Pages live in `src/Pages/`; `Inertia.Render("Todos/Index", …)` resolves to `src/Pages/Todos/Index.*`.

With server-side rendering (`.WithSsr()`, see [ssr.md](ssr.md)), leave out the `setup` callback in the
entries below. Without it, `createInertiaApp` hydrates the server-rendered page, or renders it when
SSR was skipped, and the `@inertiajs/vite` plugin can use the same file as the server renderer:

```tsx
createInertiaApp({
  resolve: (name) => { /* as below */ },
})
```

## React (`src/main.tsx`)

```tsx
import { createInertiaApp } from '@inertiajs/react'
import { createRoot } from 'react-dom/client'
import type { ComponentType } from 'react'

const pages = import.meta.glob<{ default: ComponentType }>('./Pages/**/*.tsx', { eager: true })

createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.tsx`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
  setup({ el, App, props }) {
    createRoot(el).render(<App {...props} />)
  },
})
```

With a Razor root view, also add `<vite-react-refresh />` (or `{{ vite-react-refresh }}` in an HTML
template) before `<vite />` so hot reload works.

## Vue (`src/main.ts`)

```ts
import { createApp, h, type DefineComponent } from 'vue'
import { createInertiaApp } from '@inertiajs/vue3'

const pages = import.meta.glob<DefineComponent>('./Pages/**/*.vue', { eager: true })

createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.vue`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
  setup({ el, App, props, plugin }) {
    createApp({ render: () => h(App, props) }).use(plugin).mount(el)
  },
})
```

## Svelte (`src/main.ts`)

```ts
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte'
import { mount } from 'svelte'

const pages = import.meta.glob<ResolvedComponent>('./Pages/**/*.svelte', { eager: true })

createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.svelte`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
  setup({ el, App, props }) {
    mount(App, { target: el!, props })
  },
})
```

## A form page (React)

```tsx
import { router, useForm, usePage } from '@inertiajs/react'

export default function Index({ todos }: { todos: Todo[] }) {
  const form = useForm({ title: '' })
  const flash = usePage().flash as { success?: string } | undefined

  return (
    <form onSubmit={(e) => { e.preventDefault(); form.post('/todos', { onSuccess: () => form.reset() }) }}>
      {flash?.success && <p role="status">{flash.success}</p>}
      <input value={form.data.title} onChange={(e) => form.setData('title', e.target.value)} />
      {form.errors.title && <p>{form.errors.title}</p>}
      <button disabled={form.processing}>Add</button>
    </form>
  )
}
```

Use `router.put/patch/delete(url)` for other verbs and `<Link href="…">` for navigation. Use plain `<a>`
(or `Inertia.Location` on the server) for links to non-Inertia pages.
