import { fileURLToPath, URL } from 'node:url'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

export default defineConfig({
  devtools: {
    apply: 'serve',
  },
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    port: 5173,
    proxy: {
      '/api/auth': {
        target: 'http://localhost:5065',
        changeOrigin: true,
      },
      '/api/drivers': {
        target: 'http://localhost:5097',
        changeOrigin: true,
      },
      '/api/teams': {
        target: 'http://localhost:5097',
        changeOrigin: true,
      },
      '/api/notifications': {
        target: 'http://localhost:5097',
        changeOrigin: true,
      },
      '/api/races': {
        target: 'http://localhost:5024',
        changeOrigin: true,
      },
    },
  },
})
