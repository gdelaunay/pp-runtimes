import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

// Le frontend n'est servi que par le runtime de dev à l'étape 7 (intégration) : ici, un serveur
// Vite seul, qui parle directement au WebSocket du runtime (aucun CORS sur /ws côté moteur).
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
  },
  test: {
    environment: 'node',
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
