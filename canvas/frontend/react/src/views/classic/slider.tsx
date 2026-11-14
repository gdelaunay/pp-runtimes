import { useState, type CSSProperties, type KeyboardEvent } from 'react';
import { classicFocus, focusRing, nameProps, tabIndex } from '../../a11y';
import { useField } from '../../field';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, textStyle } from '../../style';
import { textOf, type ViewProps } from '../view';

// Touches qui déplacent la poignée : chacune est un cran, donc un `OnChange` (relevé : flèche droite × 5 → +5)
const STEP_KEYS = new Set(['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End']);

/**
 * Curseur classique (relevé du player « Classiques restants ») : `<input type="range">` natif (`Min`, `Max`, `Value`), rail
 * `RailFill`, partie parcourue `ValueFill`, poignée `HandleFill` de `HandleSize`, valeur affichée à droite si `ShowValue`. `Value` suit la
 * poignée pendant le glissé (saisie sans `OnChange`), et `OnChange` part une fois au relâchement, ou à chaque cran au clavier
 * (relevé : +1 par glissé continu, +1 par touche). Horizontal seulement.
 */
export function SliderView({ id, cell, read, box }: ViewProps) {
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const field = useField({ cell: cell('Value'), target: id, remote: textOf(read('Value')), toValue: Number });
  const value = Number(field.value) || 0;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  // La poignée garde sa `HandleSize` même plus haute que la boîte : elle déborde (relevé : 42 → 42 × 42)
  const handle = num(read('HandleSize')) ?? 0;
  const percent = max > min ? ((value - min) / (max - min)) * 100 : 0;
  // `ShowValue` : une bulle au survol et pendant le glissé, au-dessus de la poignée
  const [active, setActive] = useState(false);
  const [dragging, setDragging] = useState(false);
  const hovered = (active || dragging) && !disabled && !inert;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    display: 'flex',
    alignItems: 'center',
    position: 'absolute',
  };
  const slider = {
    flex: 1,
    minWidth: 0,
    ...focusRing(read),
    '--rail-h': `${num(read('RailThickness')) ?? 0}px`,
    // Survol (ou glissé) : piste, partie parcourue et poignée prennent leur `*HoverFill`
    '--rail-fill': (hovered && cssColor(read('RailHoverFill'))) || cssColor(read('RailFill')),
    '--value-fill': (hovered && cssColor(read('ValueHoverFill'))) || cssColor(read('ValueFill')),
    '--handle': `${handle}px`,
    '--handle-fill': (hovered && cssColor(read('HandleHoverFill'))) || cssColor(read('HandleFill')),
    '--pct': `${percent}%`,
  } as CSSProperties;
  return (
    <div style={style} title={textOf(read('Tooltip')) || undefined} onPointerEnter={() => setActive(true)} onPointerLeave={() => setActive(false)}>
      <input
        id={id}
        type="range"
        className={`${classicFocus} pp-slider`}
        style={slider}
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
        <span aria-hidden="true" style={{ position: 'absolute', bottom: '100%', left: `${percent}%`, transform: 'translateX(-50%)', padding: '2px 6px', background: '#323130', color: '#ffffff', fontSize: 12, whiteSpace: 'nowrap', pointerEvents: 'none' }}>
          {Math.round(value)}
        </span>
      )}
    </div>
  );
}
