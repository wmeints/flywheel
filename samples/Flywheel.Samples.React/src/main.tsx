import { createInertiaApp } from '@inertiajs/react'
import type { ComponentType } from 'react'
import './app.css'

const pages = import.meta.glob<{ default: ComponentType }>('./Pages/**/*.tsx', { eager: true })

// No setup callback: Inertia hydrates the server rendered page (or renders it when SSR is off), and the
// @inertiajs/vite plugin turns this file into the server-side renderer as well.
createInertiaApp({
  resolve: (name) => {
    const page = pages[`./Pages/${name}.tsx`]
    if (!page) throw new Error(`Unknown page: ${name}`)
    return page
  },
})
