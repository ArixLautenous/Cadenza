import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    host: true,
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: 'http://localhost:5158', changeOrigin: false },
      '/Images': { target: 'http://localhost:5158', changeOrigin: false },
      '/images': { target: 'http://localhost:5158', changeOrigin: false },
      '/Audio': { target: 'http://localhost:5158', changeOrigin: false },
      '/audio': { target: 'http://localhost:5158', changeOrigin: false },
    },
  },
});
