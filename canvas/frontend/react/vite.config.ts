import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

// Le runtime de dev sert le front construit (`dist`) à la même origine que son WebSocket. En
// développement du front (rechargement à chaud), ce serveur Vite le tient sur 5173 et proxy `/ws`
// vers le moteur sur 5180 : deux voies, une seule origine pour le front (`location.host`).
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/ws': { target: 'ws://localhost:5180', ws: true },
    },
  },
  test: {
    environment: 'node',
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
