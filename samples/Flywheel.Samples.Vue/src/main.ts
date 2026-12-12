import { createInertiaApp } from '@inertiajs/vue3'
import type { DefineComponent } from 'vue'
import './app.css'

const pages = import.meta.glob<DefineComponent>('./Pages/**/*.vue', { eager: true })

// No setup callback: Inertia hydrates the server rendered page (or renders it when SSR is off), and the
// @inertiajs/vite plugin turns this file into the server-side renderer as well.
createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.vue`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
})
