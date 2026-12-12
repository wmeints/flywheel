import { defineConfig } from 'vite'
import { svelte } from '@sveltejs/vite-plugin-svelte'
import inertia from '@inertiajs/vite'

// Assets are built into wwwroot/build and served by ASP.NET Core under /build/.
// During development the pages load them from the Vite dev server instead.
//
// Server-side rendering: the @inertiajs/vite plugin renders pages in the dev server (at /__inertia_ssr), and
// `vite build --ssr` builds ssr/ssr.mjs, a self-contained Node.js server that Flywheel starts with the app.
// Its port and host must match SsrOptions.Url (http://127.0.0.1:13714 by default).
export default defineConfig(({ command, isSsrBuild }) => ({
  base: command === 'build' ? '/build/' : '/',
  plugins: [svelte(), inertia({ ssr: { entry: 'src/main.ts', port: 13714, host: '127.0.0.1' } })],
  build: isSsrBuild
    ? {
        outDir: 'ssr',
        emptyOutDir: true,
        rollupOptions: { input: 'src/main.ts', output: { entryFileNames: 'ssr.mjs' } },
      }
    : {
        manifest: true,
        outDir: 'wwwroot/build',
        emptyOutDir: true,
        rollupOptions: { input: 'src/main.ts' },
      },
  // Bundle the dependencies into the SSR build, so it runs without node_modules after dotnet publish.
  ssr: command === 'build' ? { noExternal: true } : undefined,
  server: {
    port: 5173,
    strictPort: true,
    origin: 'http://localhost:5173',
    cors: true,
    watch: { ignored: ['**/bin/**', '**/obj/**', '**/wwwroot/**', '**/ssr/**'] },
  },
}))
