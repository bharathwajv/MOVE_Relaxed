import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { fileURLToPath, URL } from 'node:url';

const optionalStub = fileURLToPath(new URL('./src/lib/optional-dep-stub.ts', import.meta.url));

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
      html2canvas: optionalStub,
      jspdf: optionalStub,
    },
  },
  optimizeDeps: {
    exclude: ['lucide-react'],
  },
});
