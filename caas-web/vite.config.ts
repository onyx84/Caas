/// <reference types="vitest/config" />
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  // The API's Cors:AllowedOrigins lists this exact origin, so keep the port fixed.
  server: { port: 5173, strictPort: true },
  test: { environment: 'jsdom' },
})
