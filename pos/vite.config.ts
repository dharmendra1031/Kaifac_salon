import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  envDir: '..',
  plugins: [react()],
  resolve: { dedupe: ['react', 'react-dom'] },
  base: process.env.POS_BASE_PATH || '/',
  server: {
    port: 5174,
    // Root /translations ko POS dev server se import karne ke liye repo parent allow hai.
    fs: {
      allow: ['..'],
    },
  },
  preview: {
    port: 4174,
  },
});
