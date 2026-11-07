import { FluentProvider, webLightTheme } from '@fluentui/react-components';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import { App } from './App';
import { Client } from './client';
import { RuntimeProvider } from './runtime';
import { Store } from './store';

// Le runtime de dev tient l'état, le front ne fait que le projeter. Connexion directe au port du
// moteur, sans proxy : `pp-canvas dev` n'inspecte pas l'origine du WebSocket.
//   dotnet run --project ../../engine/src -- dev ../../engine/tests/fixtures/apps/Runtime
const url = (import.meta.env.VITE_WS_URL as string | undefined) ?? 'ws://localhost:5180/ws';

const store = new Store();
const runtime = { store, client: new Client(store, url) };
runtime.client.start();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <FluentProvider theme={webLightTheme}>
      <RuntimeProvider runtime={runtime}>
        <App />
      </RuntimeProvider>
    </FluentProvider>
  </StrictMode>,
);
