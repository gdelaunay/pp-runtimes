import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

// Le runtime de dev sert le front construit (`dist`) à la même origine que son HTTP (/app, /fs, /media) et son
// WebSocket. En développement du front (rechargement à chaud), ce serveur Vite le tient sur 5173 et proxie ces mêmes
// chemins vers le moteur sur 5180 : deux voies, une seule origine pour le front (`location.host`).

// Bibliothèques chargées au besoin (import() d'une vue) : chacune en un seul fichier à son nom. Pas Babylon : il charge
// lui-même ses shaders un par un (imports dynamiques), et tout regrouper ferait 4,5 Mo ; ses morceaux vont dans
// assets/babylon/, sous leur nom
const LAZY: [string, RegExp][] = [
  ['pdfjs', /[/\\]pdfjs-dist[/\\]build[/\\]pdf\.mjs$/],
  ['barcode-detector', /[/\\](barcode-detector|zxing-wasm)[/\\].*\.js$/],
];
const BABYLON = /[/\\]@babylonjs[/\\]/;

export default defineConfig({
  plugins: [react()],
  // Noms de sortie stables (pas de hash) : servis en « no-cache » (Hosting/DevServer), le navigateur revalide à
  // chaque page. L'app dans app.js et app.css, chaque bibliothèque de LAZY dans le sien, Babylon dans assets/babylon/,
  // les fichiers annexes (worker, WASM) sous leur nom.
  build: {
    // Licences des dépendances embarquées dans le bundle (THIRD-PARTY-NOTICES.md à la racine), servies sur /licenses.md
    license: { fileName: 'licenses.md' },
    rollupOptions: {
      output: {
        entryFileNames: 'assets/app.js',
        codeSplitting: { groups: LAZY.map(([name, test]) => ({ name, test })) },
        // Adresse d'un fichier annexe (import ?url) : petit module à part, nommé d'après le fichier
        chunkFileNames: (chunk) => {
          const ids = [...chunk.moduleIds, chunk.facadeModuleId ?? ''];
          if (ids.some((id) => BABYLON.test(id))) return `assets/babylon/${chunk.name}.js`;
          return chunk.moduleIds.length > 0 && chunk.moduleIds.every((id) => id.endsWith('?url')) ? `assets/${chunk.name}.url.js` : `assets/${chunk.name}.js`;
        },
        assetFileNames: (asset) => (asset.names.some((n) => n.endsWith('.css')) ? 'assets/app.css' : 'assets/[name][extname]'),
      },
    },
  },
  server: {
    port: 5173,
    proxy: {
      '/ws': { target: 'ws://localhost:5180', ws: true },
      '/app': 'http://localhost:5180',
      '/fs': 'http://localhost:5180',
      '/media': 'http://localhost:5180',
      '/blob': 'http://localhost:5180',
    },
  },
  test: {
    environment: 'node',
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: ['src/test-setup.ts'],
  },
});
