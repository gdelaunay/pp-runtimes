import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import type { Layout } from './protocol';
import { useRuntime } from './runtime';
import { center, clamp, fit, type Size } from './scale';

// Défauts d'une app neuve, quand le runtime ne publie pas de layout (hôte plus ancien) : Fixe, téléphone portrait.
const FALLBACK: Layout = { mode: 'Fixed', width: 640, height: 1136, maintainAspectRatio: true, showStatusBar: false };

const DEVICES: { label: string; size: Size }[] = [
  { label: 'téléphone', size: { width: 375, height: 667 } },
  { label: 'tablette', size: { width: 1024, height: 768 } },
  { label: 'bureau', size: { width: 1280, height: 800 } },
];

/**
 * Sous-fenêtre de l'app : redimensionnable à la souris (poignées natives) ou en px, avec des presets d'appareils.
 * Fixe : le canvas de conception est mis à l'échelle dedans. Réactif : le canvas prend la taille de la sous-fenêtre,
 * qui est envoyée au moteur (`resize`) — c'est lui qui tient `App.Width/Height`, dont `Screen.Width/Height` dérivent.
 */
export function AppFrame({ layout, children }: { layout: Layout | null; children: ReactNode }) {
  const design = layout ?? FALLBACK;
  const responsive = design.mode === 'Responsive';
  const { client } = useRuntime();
  const [frame, setFrame] = useState<Size>({ width: design.width, height: design.height });
  const box = useRef<HTMLDivElement>(null);
  const seen = useRef<Size>({ width: 0, height: 0 });

  // Les poignées natives écrivent dans le DOM sans passer par React : on remet la taille observée dans l'état
  useEffect(() => {
    const element = box.current;
    if (!element || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(([entry]) => {
      if (!entry) return;
      const size = { width: clamp(entry.contentRect.width), height: clamp(entry.contentRect.height) };
      if (size.width === seen.current.width && size.height === seen.current.height) return;
      seen.current = size;
      setFrame(size);
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // En Réactif, la taille de la sous-fenêtre est l'affaire du moteur : rapportée, sans le noyer pendant un glisser
  useEffect(() => {
    if (!responsive) return;
    const timer = setTimeout(() => client.resize(frame.width, frame.height), 150);
    return () => clearTimeout(timer);
  }, [responsive, frame.width, frame.height, client]);

  const logical = responsive ? frame : { width: design.width, height: design.height };
  const scale = responsive ? { x: 1, y: 1 } : fit(frame, design, design.maintainAspectRatio);
  const drawn = { width: logical.width * scale.x, height: logical.height * scale.y };
  const offset = center(frame, drawn);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', gap: 8, alignItems: 'center', fontSize: 12, color: '#444' }}>
        <span style={{ fontWeight: 600 }}>{responsive ? 'Réactif' : 'Fixe'}</span>
        <span>{`${frame.width} × ${frame.height}`}</span>
        {[{ label: 'conception', size: { width: design.width, height: design.height } }, ...DEVICES].map((preset) => (
          <button key={preset.label} type="button" style={chip} onClick={() => setFrame(preset.size)}>
            {preset.label}
          </button>
        ))}
        <label style={label}>
          largeur
          <input type="number" value={frame.width} min={120} style={field} onChange={(e) => setFrame({ ...frame, width: clamp(Number(e.target.value)) })} />
        </label>
        <label style={label}>
          hauteur
          <input type="number" value={frame.height} min={120} style={field} onChange={(e) => setFrame({ ...frame, height: clamp(Number(e.target.value)) })} />
        </label>
      </div>
      <div
        ref={box}
        style={{
          position: 'relative',
          width: frame.width,
          height: frame.height,
          resize: 'both',
          overflow: 'hidden',
          background: '#dcdcdc',
          boxShadow: '0 0 12px #0003',
          flex: 'none',
        }}
      >
        <div
          style={{
            position: 'absolute',
            left: offset.width,
            top: offset.height,
            width: logical.width,
            height: logical.height,
            transform: scale.x === 1 && scale.y === 1 ? undefined : `scale(${scale.x},${scale.y})`,
            transformOrigin: 'top left',
            background: '#fff',
          }}
        >
          {children}
        </div>
      </div>
    </div>
  );
}

const chip: CSSProperties = {
  padding: '2px 8px',
  fontSize: 12,
  border: '1px solid #bbb',
  background: '#fff',
  borderRadius: 4,
  cursor: 'pointer',
};

const label: CSSProperties = { display: 'flex', gap: 4, alignItems: 'center' };
const field: CSSProperties = { width: 64, fontSize: 12 };
