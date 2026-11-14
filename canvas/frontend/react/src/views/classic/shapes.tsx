import { useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, cssColor, displayMode, num, tone, word, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

// `stroke-dasharray` du tracé selon `BorderStyle` : `Solid` → « none » (relevé) ; tirets et pointillés supposés
const dashes = (style: string | undefined, thickness: number): string =>
  style === 'Dashed' ? `${3 * thickness} ${thickness}` : style === 'Dotted' ? `${thickness} ${thickness}` : 'none';

interface Paint {
  /** Remplissage du moment (survol, appui, ou celui de la forme). */
  fill: string | undefined;
  /** Tracé de la bordure du moment, `undefined` sans bordure. */
  stroke: string | undefined;
  width: number;
  height: number;
  thickness: number;
}

interface ShapeProps extends Omit<ViewProps, 'template'> {
  /** Remplissage hors survol et appui (l'état `Disabled` ne le change pas toujours). */
  fill: string | undefined;
  draw: (paint: Paint) => React.ReactNode;
}

// Forme SVG du player : `viewBox` aux dimensions du contrôle, `preserveAspectRatio` meet ou none selon `PreserveAspectRatio`
// (absente du catalogue, vraie au player relevé),
// `aria-hidden` ; la bordure est une ellipse à part, de `BorderThickness`. Le clic envoie `OnSelect`. Survol et appui :
// `HoverFill` / `PressedFill` remplissent la forme, `HoverBorderColor` / `PressedBorderColor` le tracé ; l'appui dure tant que
// le bouton est tenu, même pointeur sorti de la forme (capture du pointeur).
function Shape({ id, read, box, fill, draw }: ShapeProps) {
  const { client } = useRuntime();
  const inert = displayMode(read) !== 'Edit';
  const [over, setOver] = useState(false);
  const [pressed, setPressed] = useState(false);
  const width = typeof box.width === 'number' ? box.width : 0;
  const height = typeof box.height === 'number' ? box.height : 0;
  const thickness = num(read('BorderThickness')) ?? 0;
  const style: CSSProperties = { ...box, ...focusRing(read), cursor: inert ? 'default' : undefined };
  const live = (on: boolean, prop: string) => (!inert && on ? cssColor(read(prop)) : undefined);
  const paint: Paint = {
    fill: live(pressed, 'PressedFill') ?? live(over, 'HoverFill') ?? fill,
    stroke: live(pressed, 'PressedBorderColor') ?? live(over, 'HoverBorderColor') ?? border(read),
    width,
    height,
    thickness,
  };
  return (
    <svg
      id={id}
      className={classicFocus}
      style={style}
      viewBox={`0 0 ${width} ${height}`}
      preserveAspectRatio={(bool(read('PreserveAspectRatio')) ?? true) ? 'xMidYMid meet' : 'none'}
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
      {draw(paint)}
      {thickness > 0 && word(read('BorderStyle')) !== 'None' && (
        <ellipse cx={width / 2} cy={height / 2} rx={width / 2} ry={height / 2} fill="transparent" stroke={paint.stroke} strokeWidth={thickness} strokeDasharray={dashes(word(read('BorderStyle')), thickness)} />
      )}
    </svg>
  );
}

const border = (read: Read) => tone(read, 'BorderColor', 'DisabledBorderColor');

/**
 * Cercle (relevé DOM du player) : ellipse de remplissage `Fill` de rayons `ceil(W/2 − BT/2)` × `ceil(H/2 − BT/2)`, sous l'ellipse
 * de bordure. `Disabled` ne change rien : le remplissage reste `Fill`.
 */
export function CircleView(props: ViewProps) {
  const { read } = props;
  return (
    <Shape
      {...props}
      fill={cssColor(read('Fill'))}
      draw={({ fill, width, height, thickness }) => (
        <ellipse cx={width / 2} cy={height / 2} rx={Math.max(0, Math.ceil(width / 2 - thickness / 2))} ry={Math.max(0, Math.ceil(height / 2 - thickness / 2))} fill={fill} />
      )}
    />
  );
}

// Flèche du player, en fractions de t = W − 5 et r = H − 5, décalées de 2,5 : avant (relevé DOM) et arrière (source du player)
const FORWARD = { x: [0.25, 0.57, 0.42, 0.57, 0.8, 0.57, 0.42, 0.57, 0.25], y: [0.45, 0.45, 0.3, 0.3, 0.5, 0.7, 0.7, 0.55, 0.55] };
const BACK = { x: [0.2, 0.42, 0.57, 0.42, 0.75, 0.42, 0.57, 0.42, 0.2], y: [0.5, 0.3, 0.3, 0.45, 0.45, 0.55, 0.55, 0.7, 0.7] };

/**
 * Flèche (relevé DOM du player) : un cercle tracé de la couleur de remplissage, d'épaisseur (H − 5)/20, de rayons
 * `ceil(W/2 − BT/2 − ép./2)` × `ceil(H/2 − BT/2 − ép./2)`, et le polygone de la flèche rempli, sans tracé ; variante
 * `BackArrow` vers la gauche. `Disabled` grise le remplissage (`DisabledFill`).
 */
export function ArrowView(props: ViewProps) {
  const { read, variant } = props;
  const shape = variant === 'BackArrow' ? BACK : FORWARD;
  return (
    <Shape
      {...props}
      fill={tone(read, 'Fill', 'DisabledFill')}
      draw={({ fill, width, height, thickness }) => {
        const t = width - 5;
        const r = height - 5;
        const ring = Math.max(0, r / 20);
        const points = shape.x.map((x, i) => `${x * t + 2.5},${shape.y[i]! * r + 2.5}`).join(' ');
        return (
          <>
            <ellipse cx={width / 2} cy={height / 2} rx={Math.max(0, Math.ceil(width / 2 - thickness / 2 - ring / 2))} ry={Math.max(0, Math.ceil(height / 2 - thickness / 2 - ring / 2))} fill="transparent" stroke={fill} strokeWidth={ring} />
            <polygon points={points} fill={fill} />
          </>
        );
      }}
    />
  );
}
