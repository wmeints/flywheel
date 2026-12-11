import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte'
import { mount } from 'svelte'
import './app.css'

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
