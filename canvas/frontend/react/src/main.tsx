import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import { createApi } from './api';
import { Host } from './host';
import { french } from './i18n';

// Langue de la page : celle du navigateur, comme ses textes (i18n)
document.documentElement.lang = french() ? 'fr' : 'en';

// Le runtime de dev tient l'état des apps ; la page en ouvre une depuis l'accueil, ou reprend celle qu'on lui donne
// (`pp-canvas dev <app>`). Tout passe par sa propre origine : servie par `pp-canvas dev`, la page, son HTTP (/app, /fs,
// /media) et son WebSocket sont sur le même port ; servie par Vite (`npm run dev`), le proxy de `vite.config.ts` mène
// les mêmes chemins au moteur. `VITE_WS_URL` reste la surcharge explicite de la base du WebSocket.
//   dotnet run --project ../../engine/src -- dev
const wsBase =
  (import.meta.env.VITE_WS_URL as string | undefined) ??
  `${location.protocol === 'https:' ? 'wss' : 'ws'}://${location.host}/ws`;

// Créés une fois, hors de React : leur identité ne doit pas changer au fil des rendus
const api = createApi();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Host api={api} wsBase={wsBase} />
  </StrictMode>,
);
