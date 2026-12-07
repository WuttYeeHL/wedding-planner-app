/// <reference types="vitest/config" />
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // Forward /api calls to the ASP.NET Core API (http profile in launchSettings.json).
    // The browser only ever talks to the Vite dev server, so no CORS setup is needed locally.
    proxy: {
      '/api': 'http://localhost:5280',
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
  },
})
