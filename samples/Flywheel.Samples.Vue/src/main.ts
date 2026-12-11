import { createInertiaApp } from '@inertiajs/vue3'
import { createApp, h, type DefineComponent } from 'vue'
import './app.css'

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
