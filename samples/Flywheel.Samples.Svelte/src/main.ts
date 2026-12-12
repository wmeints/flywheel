import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte'
import './app.css'

const pages = import.meta.glob<ResolvedComponent>('./Pages/**/*.svelte', { eager: true })

// No setup callback: Inertia hydrates the server rendered page (or mounts it when SSR is off), and the
// @inertiajs/vite plugin turns this file into the server-side renderer as well.
createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.svelte`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
})
