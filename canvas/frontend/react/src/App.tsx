import { useEffect } from 'react';
import { useRuntime, useStatus, useTarget } from './runtime';
import { CurrentScreen } from './render';
import { num } from './style';

// Taille par défaut tant que le moteur ne publie pas le layout de l'app (ROADMAP, « À combler »).
const DESIGN = { width: 640, height: 1136 };

export function App() {
  const { store } = useRuntime();
  const connected = useStatus((s) => s.connected);
  const screen = useStatus((s) => s.screen?.name);
  const busy = useStatus((s) => s.busy);
  const error = useStatus((s) => s.error);
  useTarget('App');
  const width = num(store.get('App.Width')) ?? DESIGN.width;
  const height = num(store.get('App.Height')) ?? DESIGN.height;

  useEffect(() => {
    if (error) console.error('runtime :', error);
  }, [error]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'system-ui' }}>
      <header style={{ display: 'flex', gap: 12, alignItems: 'center', padding: '6px 12px', background: '#202020', color: '#fff', fontSize: 13 }}>
        <span style={{ color: connected ? '#6fdc8c' : '#f28b82' }}>
          {connected ? 'connectée' : 'déconnectée'}
        </span>
        <span>{screen ? `écran ${screen}` : 'aucun écran'}</span>
        {busy && <span>occupée…</span>}
        {error && <span title={error}>⚠ erreur (console)</span>}
        <span style={{ marginLeft: 'auto', opacity: 0.7 }}>{`${width} × ${height}`}</span>
      </header>
      <main style={{ flex: 1, overflow: 'auto', background: '#e6e6e6', padding: 16 }}>
        <div style={{ position: 'relative', width, height, background: '#fff', boxShadow: '0 0 12px #0003', flex: 'none' }}>
          <CurrentScreen />
        </div>
      </main>
    </div>
  );
}
