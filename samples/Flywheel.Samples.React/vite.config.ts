import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Assets are built into wwwroot/build and served by ASP.NET Core under /build/.
// During development the pages load them from the Vite dev server instead.
export default defineConfig(({ command }) => ({
  base: command === 'build' ? '/build/' : '/',
  plugins: [react()],
  build: {
    manifest: true,
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    rollupOptions: { input: 'src/main.tsx' },
  },
  server: {
    port: 5173,
    strictPort: true,
    origin: 'http://localhost:5173',
    cors: true,
    watch: { ignored: ['**/bin/**', '**/obj/**', '**/wwwroot/**'] },
  },
}))
