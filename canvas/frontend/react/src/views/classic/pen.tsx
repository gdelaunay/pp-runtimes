import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, cssColor, displayMode, num, word } from '../../style';
import { textOf, type ViewProps } from '../view';

// Pastilles du menu Couleur (relevé, dans l'ordre ; la dernière : transparent)
const SWATCHES = [
  'rgb(192, 0, 0)', 'rgb(255, 0, 0)', 'rgb(197, 90, 17)', 'rgb(255, 192, 0)', 'rgb(255, 242, 0)', 'rgb(146, 208, 80)',
  'rgb(0, 176, 80)', 'rgb(0, 176, 240)', 'rgb(0, 112, 192)', 'rgb(0, 32, 96)', 'rgb(112, 48, 160)', 'rgb(127, 127, 127)',
  'rgb(69, 69, 69)', 'rgb(0, 0, 0)', 'rgb(255, 255, 255)', 'transparent',
];
const GOLD = 'rgb(194, 164, 112)';

// Icônes de la barre, tracées en `currentColor` (dessins maison, à la place des fichiers du player)
const ICONS: Record<string, ReactNode> = {
  draw: <path d="M5 19l2-6L16 4l4 4-9 9-6 2zM14 6l4 4" />,
  erase: <path d="M4 16l8-8 6 6-6 6H8l-4-4zM9 11l6 6M8 20h12" />,
  clear: <path d="M6 6l12 12M18 6L6 18" />,
  color: <path d="M6 15l1.5-4.5L14 4l3 3-6.5 6.5L6 15z" />,
};
const SIZE_WIDTHS = [1, 1.5, 2.5, 3.5];

function Icon({ kind, active, bar }: { kind: string; active: boolean; bar?: string }) {
  const stroke = active ? GOLD : '#fff';
  return (
    <span style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', width: 36, height: 36, background: active ? 'rgb(50, 50, 50)' : 'rgb(0, 0, 0)' }}>
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke={stroke} strokeWidth={1.5} strokeLinejoin="round" strokeLinecap="round">
        {kind === 'size'
          ? SIZE_WIDTHS.map((w, i) => <path key={i} d={`M4 ${5 + i * 4.7}h16`} strokeWidth={w} strokeLinecap="butt" />)
          : ICONS[kind]}
        {bar !== undefined && <rect x="3" y="18" width="18" height="3.5" fill={bar} stroke="#fff" strokeWidth={1} />}
      </svg>
    </span>
  );
}

const panel: CSSProperties = {
  position: 'absolute', bottom: 60, zIndex: 10, width: 269, boxSizing: 'border-box', padding: '10px 12px', background: 'rgb(0, 0, 0)',
};
const field: CSSProperties = { width: 43, height: 35, boxSizing: 'border-box', border: 'none', background: '#fff', textAlign: 'center' };

/**
 * Entrée du stylo (relevé du player) : cadre `BorderThickness` (2) en `BorderColor` qui déborde de moitié, fond `Fill`
 * (transparent), canvas à la taille du contrôle. Barre `ShowControls` en bas : 60 de haut, noire ; Dessiner, Gomme, Effacer
 * tout, séparateur, Épaisseur (curseur 0–20 et champ), Couleur (16 pastilles, opacité 0–1) ; bouton actif sur fond
 * rgb(50, 50, 50), tracé doré. Trait : `Color`, `Size` (2) ; `Mode` choisit le bouton. Chaque trait part au moteur en PNG
 * à la taille du contrôle (`files` → `Image`). Disabled : barre à 0,35 d'opacité, pas de dessin ; View : sans cadre, barre
 * pleine, pas de dessin. Largeur de la gomme supposée (5 × `Size`) ; `Reset`, `Strokes`, `RecognizedText`, `Input` non
 * rendus : non relevés.
 */
export function PenInputView(props: ViewProps) {
  const { client } = useRuntime();
  return (
    <PenSurface
      {...props}
      // Relevé : `OnSelect` part à chaque relâchement, un clic sans tracé compris
      onImage={(url) => client.files(props.id, [{ name: '', value: url }])}
      onSelect={() => client.select(props.id)}
    />
  );
}

// Surface et barre du stylet ; `onImage` reçoit le dessin (PNG à la taille du contrôle) après chaque trait et chaque effacement
export function PenSurface({ id, read, box, onImage, onSelect }: Pick<ViewProps, 'id' | 'read' | 'box'> & {
  onImage: (url: string) => void;
  onSelect?: () => void;
}) {
  const mode = displayMode(read);
  const editable = mode === 'Edit';
  const width = num(read('Width')) ?? 368;
  const height = num(read('Height')) ?? 230;
  const canvas = useRef<HTMLCanvasElement>(null);
  const last = useRef<{ x: number; y: number } | null>(null);
  const propMode = word(read('Mode')) === 'Erase' ? 'erase' : 'draw';
  const [tool, setTool] = useState<'draw' | 'erase'>(propMode);
  const [menu, setMenu] = useState<'size' | 'color' | null>(null);
  const propSize = num(read('Size')) ?? 2;
  const propColor = cssColor(read('Color')) ?? 'rgb(0, 0, 0)';
  const [size, setSize] = useState(propSize);
  const [color, setColor] = useState(propColor);
  const [opacity, setOpacity] = useState(1);
  useEffect(() => setTool(propMode), [propMode]);
  useEffect(() => setSize(propSize), [propSize]);
  useEffect(() => setColor(propColor), [propColor]);

  const send = () => canvas.current && onImage(canvas.current.toDataURL('image/png'));
  const point = (e: React.PointerEvent) => {
    const r = canvas.current!.getBoundingClientRect();
    return { x: ((e.clientX - r.left) * width) / r.width, y: ((e.clientY - r.top) * height) / r.height };
  };
  const line = (to: { x: number; y: number }) => {
    const ctx = canvas.current?.getContext('2d');
    const from = last.current;
    if (!ctx || !from) return;
    ctx.globalCompositeOperation = tool === 'erase' ? 'destination-out' : 'source-over';
    ctx.strokeStyle = color;
    ctx.globalAlpha = tool === 'erase' ? 1 : opacity;
    ctx.lineWidth = size;
    ctx.lineCap = ctx.lineJoin = 'round';
    ctx.beginPath();
    ctx.moveTo(from.x, from.y);
    ctx.lineTo(to.x === from.x && to.y === from.y ? to.x + 0.01 : to.x, to.y);
    ctx.stroke();
    last.current = to;
  };
  const clear = () => {
    canvas.current?.getContext('2d')?.clearRect(0, 0, width, height);
    send();
  };

  const thickness = mode === 'View' ? 0 : num(read('BorderThickness')) ?? 2;
  const style: CSSProperties = {
    ...box, background: cssColor(read('Fill')),
    ...(thickness > 0 ? { outline: `${thickness}px ${(word(read('BorderStyle')) ?? 'solid').toLowerCase()} ${cssColor(read('BorderColor'))}`, outlineOffset: -thickness / 2 } : {}),
  };
  const button = (kind: string, label: string, active: boolean, onClick: () => void, bar?: string) => (
    <button
      type="button" aria-label={label} aria-pressed={active} disabled={!editable} onClick={onClick}
      style={{ width: 50, height: 60, padding: 0, border: 'none', background: 'transparent', display: 'flex', alignItems: 'center', justifyContent: 'center', cursor: editable ? 'pointer' : 'default' }}
    >
      <Icon kind={kind} active={active} bar={bar} />
    </button>
  );
  return (
    <div id={id} style={style} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      <canvas
        ref={canvas} width={width} height={height}
        style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', touchAction: 'none', cursor: editable ? 'crosshair' : 'default' }}
        onPointerDown={(e) => {
          if (!editable || e.button !== 0) return;
          setMenu(null);
          e.currentTarget.setPointerCapture(e.pointerId);
          last.current = point(e);
          line(last.current);
        }}
        onPointerMove={(e) => last.current && line(point(e))}
        onPointerUp={() => {
          if (!last.current) return;
          last.current = null;
          send();
          onSelect?.();
        }}
      />
      {bool(read('ShowControls')) !== false && (
        <div
          role="toolbar"
          style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 60, display: 'flex', justifyContent: 'center', alignItems: 'center', background: 'rgb(0, 0, 0)', opacity: mode === 'Disabled' ? 0.35 : 1 }}
        >
          {button('draw', tr`Dessiner`, tool === 'draw', () => setTool('draw'))}
          {button('erase', tr`Gomme`, tool === 'erase', () => setTool('erase'))}
          {button('clear', tr`Effacer tout`, false, clear)}
          <span style={{ width: 2, height: 40, margin: '0 10px', background: 'rgb(166, 166, 166)' }} />
          {button('size', tr`Épaisseur`, menu === 'size', () => setMenu(menu === 'size' ? null : 'size'))}
          {button('color', tr`Couleur`, menu === 'color', () => setMenu(menu === 'color' ? null : 'color'), color)}
          {menu === 'size' && (
            <div role="dialog" aria-label={tr`Épaisseur`} style={{ ...panel, display: 'flex', alignItems: 'center', gap: 10 }}>
              <input type="range" min={0} max={20} value={size} onChange={(e) => setSize(Number(e.target.value))} style={{ flex: 1 }} />
              <input type="text" value={size} onChange={(e) => Number.isFinite(Number(e.target.value)) && setSize(Math.min(20, Math.max(0, Number(e.target.value))))} style={field} />
            </div>
          )}
          {menu === 'color' && (
            <div role="dialog" aria-label={tr`Couleur`} style={panel}>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(6, 33px)', gap: 8 }}>
                {SWATCHES.map((s) => (
                  <button
                    key={s} type="button" aria-label={s} aria-pressed={s === color} onClick={() => setColor(s)}
                    style={{ width: 33, height: 33, padding: 0, background: s, boxSizing: 'border-box', border: s === color ? '2px solid #fff' : '1px solid rgb(166, 166, 166)', cursor: 'pointer' }}
                  />
                ))}
              </div>
              <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginTop: 12 }}>
                <input type="range" min={0} max={1} step={0.1} value={opacity} onChange={(e) => setOpacity(Number(e.target.value))} style={{ flex: 1 }} />
                <input type="text" value={opacity} onChange={(e) => Number.isFinite(Number(e.target.value)) && setOpacity(Math.min(1, Math.max(0, Number(e.target.value))))} style={field} />
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
