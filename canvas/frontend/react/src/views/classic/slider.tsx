import { useState, type CSSProperties, type KeyboardEvent } from 'react';
import { focusRing, nameProps, tabIndex } from '../../a11y';
import { useField } from '../../field';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, textStyle, word } from '../../style';
import { textOf, type ViewProps } from '../view';

// Survol et appui (relevé) : les teintes du rail et de la poignée s'éclaircissent de 15 % vers le blanc (15,108,189 →
// 51,130,198 ; 128,130,133 → 147,148,151) quand l'app possède ne donne pas de `*HoverFill` ; à l'appui, la bordure du cadre
// s'assombrit de 30 % (12,59,94 → 8,41,65)
const RGB = /^rgba?\((\d+),(\d+),(\d+)/;
function shade(color: string | undefined, toward: number, amount: number): string | undefined {
  const m = color ? RGB.exec(color) : null;
  if (!m) return color;
  const mix = (v: string) => Math.trunc(Number(v) * (1 - amount) + toward * amount);
  return `rgb(${mix(m[1]!)},${mix(m[2]!)},${mix(m[3]!)})`;
}

// Touches qui déplacent la poignée : chacune est un cran, donc un `OnChange` (relevé : flèche droite × 5 → +5)
const STEP_KEYS = new Set(['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End']);

/**
 * Curseur classique (relevé DOM du player) : rail et poignée dessinés, `<input type="range">` natif transparent par-dessus tout
 * le contrôle (`Min`, `Max`, `Value`). Bande interne de `floor(1,67 × HandleSize)` d'épaisseur, centrée sur le contrôle (elle
 * déborde si plus épaisse) ; poignée ronde `HandleFill`, bordure 3 de `ValueFill`, de `HandleSize` au repos,
 * `ceil(1,33 × HandleSize)` au survol, l'épaisseur de la bande pendant l'appui, centrée sur le rail et bornée au contrôle ; rail
 * de `RailThickness`, `ValueFill` jusqu'à la valeur puis `RailFill`. Survol et appui : `*HoverFill`. `Layout` vertical :
 * symétrique, la valeur monte du bas. `Value` suit la poignée pendant le glissé (saisie sans `OnChange`), et `OnChange` part une
 * fois au relâchement, ou à chaque cran au clavier.
 */
export function SliderView({ id, cell, read, box }: ViewProps) {
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const field = useField({ cell: cell('Value'), target: id, remote: textOf(read('Value')), toValue: Number });
  const value = Number(field.value) || 0;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const vertical = word(read('Layout')) === 'Vertical';
  const fraction = max > min ? Math.min(1, Math.max(0, (value - min) / (max - min))) : 0;
  const [active, setActive] = useState(false);
  const [dragging, setDragging] = useState(false);
  const live = !disabled && !inert;
  const hovered = (active || dragging) && live;

  const width = typeof box.width === 'number' ? box.width : 0;
  const height = typeof box.height === 'number' ? box.height : 0;
  const length = vertical ? height : width;
  const across = vertical ? width : height;
  const handleSize = num(read('HandleSize')) ?? 0;
  const band = Math.floor(1.67 * handleSize);
  const knob = dragging && live ? band : hovered ? Math.ceil(1.33 * handleSize) : handleSize;
  const rail = num(read('RailThickness')) ?? 0;
  const railAt = Math.floor(band / 2 - rail / 2);
  const along = Math.min(Math.max(fraction * length - knob / 2, 0), Math.max(length - knob, 0));
  const knobAt = (band - knob) / 2;

  const pressed = dragging && live;
  // Une teinte de survol posée par l'app l'emporte ; sinon le player éclaircit de 15 %, à l'appui comme au survol
  const lifted = (state: boolean, on: string, off: string) =>
    (state && cssColor(read(on))) || shade(cssColor(read(off)), 255, state ? 0.15 : 0);
  const valueFill = lifted(hovered, 'ValueHoverFill', 'ValueFill');
  const railFill = lifted(hovered, 'RailHoverFill', 'RailFill');
  const handleFill = (hovered && cssColor(read('HandleHoverFill'))) || cssColor(read('HandleFill'));

  // Positions sur l'axe du curseur (`a` depuis le début, `l` longueur) et en travers (`c`, `t`) → boîte CSS
  const place = (a: number, l: number, c: number, t: number): CSSProperties =>
    vertical ? { position: 'absolute', bottom: a, height: l, left: c, width: t } : { position: 'absolute', left: a, width: l, top: c, height: t };

  const base = boxStyle(read);
  const style: CSSProperties = {
    ...box, ...base, ...textStyle(read), position: 'absolute', overflow: 'visible',
    ...(pressed ? { borderColor: shade(base.borderColor as string | undefined, 0, 0.3) } : {}),
  };
  const inner: CSSProperties = vertical
    ? { position: 'absolute', top: 0, height: '100%', left: (across - band) / 2, width: band }
    : { position: 'absolute', left: 0, width: '100%', top: (across - band) / 2, height: band };
  const input: CSSProperties = {
    position: 'absolute', inset: 0, width: '100%', height: '100%', margin: 0, opacity: 0, cursor: 'pointer',
    ...(vertical ? { writingMode: 'vertical-lr', direction: 'rtl' } : {}),
  };
  return (
    <div style={{ ...style, ...focusRing(read) }} className="pp-classic-within" title={textOf(read('Tooltip')) || undefined} onPointerEnter={() => setActive(true)} onPointerLeave={() => setActive(false)}>
      <div aria-hidden="true" style={inner}>
        <div style={{ ...place(0, fraction * length, railAt, rail), background: valueFill }} />
        <div style={{ ...place(fraction * length, length - fraction * length, railAt, rail), background: railFill }} />
        <div style={{ ...place(along, knob, knobAt, knob), boxSizing: 'border-box', border: `3px solid ${valueFill}`, borderRadius: knob / 2, background: handleFill }} />
      </div>
      <input
        id={id}
        type="range"
        style={input}
        min={min}
        max={max}
        step="any"
        value={value}
        disabled={disabled}
        tabIndex={tabIndex(read)}
        {...nameProps(read)}
        onChange={(e) => !inert && field.type(e.target.value, 0)}
        onPointerDown={() => setDragging(true)}
        onPointerUp={() => {
          setDragging(false);
          if (!inert) field.commit();
        }}
        onKeyUp={(e: KeyboardEvent<HTMLInputElement>) => !inert && STEP_KEYS.has(e.key) && field.commit()}
      />
      {(bool(read('ShowValue')) ?? true) && (active || dragging) && (
        <span aria-hidden="true" style={{ position: 'absolute', ...(vertical ? { left: '100%', bottom: `${fraction * 100}%`, transform: 'translateY(50%)' } : { bottom: '100%', left: `${fraction * 100}%`, transform: 'translateX(-50%)' }), padding: '2px 6px', background: '#323130', color: '#ffffff', fontSize: 12, whiteSpace: 'nowrap', pointerEvents: 'none' }}>
          {Math.round(value)}
        </span>
      )}
    </div>
  );
}
