import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// Assets are built into wwwroot/build and served by ASP.NET Core under /build/.
// During development the pages load them from the Vite dev server instead.
export default defineConfig(({ command }) => ({
  base: command === 'build' ? '/build/' : '/',
  plugins: [vue()],
  build: {
    manifest: true,
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    rollupOptions: { input: 'src/main.ts' },
  },
  server: {
    port: 5173,
    strictPort: true,
    origin: 'http://localhost:5173',
    cors: true,
    watch: { ignored: ['**/bin/**', '**/obj/**', '**/wwwroot/**'] },
  },
}))
