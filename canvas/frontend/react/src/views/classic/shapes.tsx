import { useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { cssColor, displayMode, num, tone, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

interface ShapeProps extends ViewProps {
  viewBox: string;
  /** Remplissage du moment (l'état `Disabled` ne le change pas toujours). */
  fill: string | undefined;
  stroke: string | undefined;
  children: React.ReactNode;
}

// Forme SVG étirée à la boîte (`preserveAspectRatio="none"`), `aria-hidden` ; le clic envoie `OnSelect`. Survol et appui :
// `HoverFill` / `PressedFill` remplissent le polygone, `HoverBorderColor` / `PressedBorderColor` le tracé ; l'appui dure tant que
// le bouton est tenu, même pointeur sorti de la forme (capture du pointeur)
function Shape({ id, read, box, viewBox, fill, stroke, children }: Omit<ShapeProps, 'template'>) {
  const { client } = useRuntime();
  const inert = displayMode(read) !== 'Edit';
  const [over, setOver] = useState(false);
  const [pressed, setPressed] = useState(false);
  const thickness = num(read('BorderThickness')) ?? 0;
  const style: CSSProperties = { ...box, ...focusRing(read), cursor: inert ? 'default' : undefined };
  const hover = !inert && over ? cssColor(read('HoverFill')) : undefined;
  const press = !inert && pressed ? cssColor(read('PressedFill')) : undefined;
  const hoverStroke = !inert && over ? cssColor(read('HoverBorderColor')) : undefined;
  const pressStroke = !inert && pressed ? cssColor(read('PressedBorderColor')) : undefined;
  return (
    <svg
      id={id}
      className={classicFocus}
      style={style}
      viewBox={viewBox}
      preserveAspectRatio="none"
      aria-hidden="true"
      tabIndex={tabIndex(read)}
      {...nameProps(read)}
      onClick={inert ? undefined : () => client.select(id)}
      onPointerEnter={() => setOver(true)}
      onPointerLeave={() => setOver(false)}
      onPointerDown={(e) => {
        e.currentTarget.setPointerCapture?.(e.pointerId);
        setPressed(true);
      }}
      onPointerUp={() => setPressed(false)}
      onPointerCancel={() => setPressed(false)}
    >
      <title>{textOf(read('Tooltip'))}</title>
      <g fill={press ?? hover ?? fill} stroke={thickness ? pressStroke ?? hoverStroke ?? stroke : undefined} strokeWidth={thickness || undefined} vectorEffect="non-scaling-stroke">
        {children}
      </g>
    </svg>
  );
}

const border = (read: Read) => tone(read, 'BorderColor', 'DisabledBorderColor');

/**
 * Cercle (relevé du player « Classiques restants ») : SVG `ellipse` de rayon 50 dans un `viewBox` 100×100, rempli de `Fill`.
 * `Disabled` ne change rien : le remplissage reste `Fill` (relevé).
 */
export function CircleView(props: ViewProps) {
  const { read } = props;
  return (
    <Shape {...props} viewBox="0 0 100 100" fill={cssColor(read('Fill'))} stroke={border(read)}>
      <ellipse cx="50" cy="50" rx="50" ry="50" />
    </Shape>
  );
}

/** Flèche : SVG `polygon` (flèche vers la droite) dans un `viewBox` 50×50 ; `Disabled` grise le remplissage (`DisabledFill`, relevé). */
export function ArrowView(props: ViewProps) {
  const { read } = props;
  return (
    <Shape {...props} viewBox="0 0 50 50" fill={tone(read, 'Fill', 'DisabledFill')} stroke={border(read)}>
      <polygon points="13.75,22.75 28.15,22.75 21.4,16 28.15,16 38.5,25 28.15,34 21.4,34 28.15,27.25 13.75,27.25" />
    </Shape>
  );
}
