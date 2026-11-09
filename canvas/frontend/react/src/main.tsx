import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import { App } from './App';
import { Client } from './client';
import { RuntimeProvider } from './runtime';
import { Store } from './store';

// Le runtime de dev tient l'état, le front ne fait que le projeter (`FluentProvider` est dans `App`,
// pour que le thème suive les tests qui montent `App`). Le front se branche sur sa propre origine :
// servi par `pp-canvas dev`, `/ws` est au même port ; servi par Vite (`npm run dev`), le proxy `/ws`
// de `vite.config.ts` le mène au moteur. `VITE_WS_URL` reste la surcharge explicite.
//   dotnet run --project ../../engine/src -- dev ../../engine/tests/fixtures/apps/Runtime
const url =
  (import.meta.env.VITE_WS_URL as string | undefined) ??
  `${location.protocol === 'https:' ? 'wss' : 'ws'}://${location.host}/ws`;

const store = new Store();
const runtime = { store, client: new Client(store, url) };
runtime.client.start();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <RuntimeProvider runtime={runtime}>
      <App />
    </RuntimeProvider>
  </StrictMode>,
);
