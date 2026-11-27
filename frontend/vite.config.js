import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Fejlesztéskor az /api kéréseket a helyben futó backendhez továbbítjuk
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': 'http://localhost:8080',
    },
  },
})
