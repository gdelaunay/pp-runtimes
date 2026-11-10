import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

// Le runtime de dev sert le front construit (`dist`) à la même origine que son HTTP (/app, /fs, /media) et son
// WebSocket. En développement du front (rechargement à chaud), ce serveur Vite le tient sur 5173 et proxie ces mêmes
// chemins vers le moteur sur 5180 : deux voies, une seule origine pour le front (`location.host`).
export default defineConfig({
  plugins: [react()],
  // Noms de sortie stables (pas de hash) : le build du moteur embarque « dist » par chemin, évalué avant que npm ne
  // tourne — des noms qui changent à chaque build ne seraient pas repris de la passe en cours. La ressource se sert
  // donc en « no-cache » (Hosting/DevServer), comme la page de garde en « no-store ».
  build: {
    rollupOptions: {
      output: { entryFileNames: 'assets/app.js', chunkFileNames: 'assets/app.js', assetFileNames: 'assets/app[extname]' },
    },
  },
  server: {
    port: 5173,
    proxy: {
      '/ws': { target: 'ws://localhost:5180', ws: true },
      '/app': 'http://localhost:5180',
      '/fs': 'http://localhost:5180',
      '/media': 'http://localhost:5180',
    },
  },
  test: {
    environment: 'node',
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
