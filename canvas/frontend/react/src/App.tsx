import { useEffect } from 'react';
import { AppFrame } from './frame';
import { CurrentScreen } from './render';
import { useStatus } from './runtime';

export function App() {
  const connected = useStatus((s) => s.connected);
  const screen = useStatus((s) => s.screen?.name);
  const busy = useStatus((s) => s.busy);
  const error = useStatus((s) => s.error);
  const layout = useStatus((s) => s.layout);

  useEffect(() => {
    if (error) console.error('runtime :', error);
  }, [error]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'system-ui' }}>
      <header style={{ display: 'flex', gap: 12, alignItems: 'center', padding: '6px 12px', background: '#202020', color: '#fff', fontSize: 13 }}>
        <span style={{ color: connected ? '#6fdc8c' : '#f28b82' }}>{connected ? 'connectée' : 'déconnectée'}</span>
        <span>{screen ? `écran ${screen}` : 'aucun écran'}</span>
        {busy && <span>occupée…</span>}
        {error && <span title={error}>⚠ erreur (console)</span>}
      </header>
      <main style={{ flex: 1, overflow: 'auto', background: '#e6e6e6', padding: 16 }}>
        {layout && (
          <AppFrame key={`${layout.width}x${layout.height}`} layout={layout}>
            <CurrentScreen />
          </AppFrame>
        )}
      </main>
    </div>
  );
}
