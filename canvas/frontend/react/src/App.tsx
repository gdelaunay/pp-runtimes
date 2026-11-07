import { useEffect } from 'react';
import { useSnapshot } from './runtime';
import { CurrentScreen } from './render';
import { num } from './style';

// Le moteur ne publie pas encore les dimensions de l'app (`App.Width/Height` à `null`, ni le
// `DocumentLayout*` du `.msapr`) : taille de conception par défaut, en attendant l'étape 2 « layout
// de l'app » et le comblement côté moteur (ROADMAP, « À combler »).
const DESIGN = { width: 640, height: 1136 };

export function App() {
  const snapshot = useSnapshot();
  const width = num(snapshot.props.get('App.Width')) ?? DESIGN.width;
  const height = num(snapshot.props.get('App.Height')) ?? DESIGN.height;

  useEffect(() => {
    if (snapshot.error) console.error('runtime :', snapshot.error);
  }, [snapshot.error]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', fontFamily: 'system-ui' }}>
      <header style={{ display: 'flex', gap: 12, alignItems: 'center', padding: '6px 12px', background: '#202020', color: '#fff', fontSize: 13 }}>
        <span style={{ color: snapshot.connected ? '#6fdc8c' : '#f28b82' }}>
          {snapshot.connected ? 'connectée' : 'déconnectée'}
        </span>
        <span>{snapshot.screen ? `écran ${snapshot.screen.name}` : 'aucun écran'}</span>
        {snapshot.busy && <span>occupée…</span>}
        {snapshot.error && <span title={snapshot.error}>⚠ erreur (console)</span>}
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
