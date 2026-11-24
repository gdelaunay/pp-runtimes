import { useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, cssColor, displayMode, isDisabled, num, tone, word, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

// `stroke-dasharray` du tracé selon `BorderStyle` (relevé DOM, épaisseur 4) : `Solid` « none », `Dashed` « 5,2 »,
// `Dotted` « 2,2 », en valeurs fixes
const dashes = (style: string | undefined): string =>
  style === 'Dashed' ? '5,2' : style === 'Dotted' ? '2,2' : 'none';

interface Paint {
  /** Remplissage du moment (survol, appui, ou celui de la forme). */
  fill: string | undefined;
  /** Tracé de la bordure du moment, `undefined` sans bordure. */
  stroke: string | undefined;
  width: number;
  height: number;
  thickness: number;
  /** `stroke-dasharray` du `BorderStyle` du moment. */
  dash: string;
}

interface ShapeProps extends Omit<ViewProps, 'template'> {
  /** Remplissage hors survol et appui (l'état `Disabled` ne le change pas toujours). */
  fill: string | undefined;
  draw: (paint: Paint) => React.ReactNode;
  /** Bordure suivant le contour de la forme ; par défaut l'ellipse de `Circle`/`Arrow`. */
  outline?: (paint: Paint) => React.ReactNode;
}

// Forme SVG du player : `viewBox` aux dimensions du contrôle, `preserveAspectRatio` meet ou none selon `PreserveAspectRatio`
// (absente du catalogue, vraie au player relevé),
// `aria-hidden` ; la bordure suit le contour (`outline`, ou l'ellipse par défaut), de `BorderThickness`. Le clic envoie `OnSelect`. Survol et appui :
// `HoverFill` / `PressedFill` remplissent la forme, `HoverBorderColor` / `PressedBorderColor` le tracé ; l'appui dure tant que
// le bouton est tenu, même pointeur sorti de la forme (capture du pointeur).
function Shape({ id, read, box, fill, draw, outline }: ShapeProps) {
  const { client } = useRuntime();
  const inert = displayMode(read) !== 'Edit';
  const [over, setOver] = useState(false);
  const [pressed, setPressed] = useState(false);
  const width = typeof box.width === 'number' ? box.width : 0;
  const height = typeof box.height === 'number' ? box.height : 0;
  // `None` : bordure 0, le remplissage ne se réduit pas (source du player : l'épaisseur effective est nulle).
  const thickness = word(read('BorderStyle')) === 'None' ? 0 : num(read('BorderThickness')) ?? 0;
  const style: CSSProperties = { ...box, ...focusRing(read), cursor: inert ? 'default' : undefined };
  const live = (on: boolean, prop: string) => (!inert && on ? cssColor(read(prop)) : undefined);
  const paint: Paint = {
    fill: live(pressed, 'PressedFill') ?? live(over, 'HoverFill') ?? fill,
    stroke: live(pressed, 'PressedBorderColor') ?? live(over, 'HoverBorderColor') ?? border(read),
    width,
    height,
    thickness,
    dash: dashes(word(read('BorderStyle'))),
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
      {thickness > 0 && (outline ? (
        outline(paint)
      ) : (
        <ellipse cx={width / 2} cy={height / 2} rx={width / 2} ry={height / 2} fill="transparent" stroke={paint.stroke} strokeWidth={thickness} strokeDasharray={paint.dash} />
      ))}
    </svg>
  );
}

// `DisabledBorderColor` n'existe pas sur toutes les formes : sans elle, la bordure garde `BorderColor` (source du player).
const border = (read: Read) => tone(read, 'BorderColor', 'DisabledBorderColor') ?? cssColor(read('BorderColor'));

// Remplissage des formes à contour (source du player) : `DisabledFill` en `Disabled`, vide ou absent → `Fill`.
const shapeFill = (read: Read) => cssColor(read(isDisabled(read) ? 'DisabledFill' : 'Fill')) ?? cssColor(read('Fill'));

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

// Formes à contour (relevé du player : tracés SVG et source des contrôles `AppMagic.Controls.Shapes`).
// Points en fractions de la boîte ; le remplissage est le polygone réduit de `BorderThickness`
// (fractions × (W − BT, H − BT), décalées de BT/2), la bordure le polygone plein, tracé de `BorderThickness`.
type Point = [number, number];

const TRIANGLE: Point[] = [[0.5, 0], [0, 1], [1, 1]];
const RIGHT_ANGLED: Point[] = [[0, 0], [0, 1], [1, 1]];
const STAR_5: Point[] = [[0.5, 0], [0.38, 0.38], [0, 0.38], [0.31, 0.62], [0.19, 1], [0.5, 0.76], [0.81, 1], [0.69, 0.62], [1, 0.38], [0.62, 0.38]];
const STAR_6: Point[] = [[0.5, 0], [0.35, 0.25], [0.07, 0.25], [0.21, 0.5], [0.07, 0.75], [0.35, 0.75], [0.5, 1], [0.65, 0.75], [0.93, 0.75], [0.79, 0.5], [0.93, 0.25], [0.65, 0.25]];
const STAR_8: Point[] = [[0.5, 0], [0.41, 0.28], [0.15, 0.15], [0.28, 0.41], [0, 0.5], [0.28, 0.59], [0.15, 0.85], [0.41, 0.72], [0.5, 1], [0.59, 0.72], [0.85, 0.85], [0.72, 0.59], [1, 0.5], [0.72, 0.41], [0.85, 0.15], [0.59, 0.28]];
const STAR_12: Point[] = [[0.5, 0], [0.42, 0.2], [0.25, 0.07], [0.28, 0.28], [0.07, 0.25], [0.2, 0.42], [0, 0.5], [0.2, 0.58], [0.07, 0.75], [0.28, 0.72], [0.25, 0.93], [0.42, 0.8], [0.5, 1], [0.58, 0.8], [0.75, 0.93], [0.72, 0.72], [0.93, 0.75], [0.8, 0.58], [1, 0.5], [0.8, 0.42], [0.93, 0.25], [0.72, 0.28], [0.75, 0.07], [0.58, 0.2]];
const PENTAGON: Point[] = [[0.5, 0], [0, 0.4], [0.2, 1], [0.8, 1], [1, 0.4]];
const OCTAGON: Point[] = [[0.3, 0], [0, 0.3], [0, 0.7], [0.3, 1], [0.7, 1], [1, 0.7], [1, 0.3], [0.7, 0]];
const HEXAGON: Point[] = [[0.25, 0], [0, 0.5], [0.25, 1], [0.75, 1], [1, 0.5], [0.75, 0]];

const points = (table: Point[], width: number, height: number, thickness: number, inset: boolean) => {
  const w = inset ? width - thickness : width;
  const h = inset ? height - thickness : height;
  const o = inset ? thickness / 2 : 0;
  return table.map(([x, y]) => `${x * w + o},${y * h + o}`).join(' ');
};

function PolygonShape({ table, ...props }: Omit<ShapeProps, 'fill' | 'draw' | 'outline'> & { table: Point[] }) {
  return (
    <Shape
      {...props}
      fill={shapeFill(props.read)}
      draw={(p) => <polygon points={points(table, p.width, p.height, p.thickness, true)} fill={p.fill} />}
      outline={(p) => <polygon points={points(table, p.width, p.height, 0, false)} fill="transparent" stroke={p.stroke} strokeWidth={p.thickness} strokeDasharray={p.dash} />}
    />
  );
}

/** Triangle (relevé player) : pointe en haut au milieu ; variante `RightAngled`, angle droit en haut à gauche. */
export function TriangleView(props: ViewProps) {
  return <PolygonShape {...props} table={props.variant === 'RightAngled' ? RIGHT_ANGLED : TRIANGLE} />;
}

/** Étoile (relevé player) : 5 branches par défaut, variantes `6Points`, `8Points`, `12Points`. */
export function StarView(props: ViewProps) {
  const table = props.variant === '6Points' ? STAR_6 : props.variant === '8Points' ? STAR_8 : props.variant === '12Points' ? STAR_12 : STAR_5;
  return <PolygonShape {...props} table={table} />;
}

/** Pentagone (relevé player) : pointe en haut, base large en bas. */
export function PentagonView(props: ViewProps) {
  return <PolygonShape {...props} table={PENTAGON} />;
}

/** Octogone (relevé player) : côtés coupés aux quatre coins (30 % des côtés). */
export function OctagonView(props: ViewProps) {
  return <PolygonShape {...props} table={OCTAGON} />;
}

/** Hexagone (legacy, absent du volet Insérer ; points relevés dans la source du player) : pointes gauche et droite. */
export function HexagonView(props: ViewProps) {
  return <PolygonShape {...props} table={HEXAGON} />;
}

// Portions de cercle (source du player) : arcs elliptiques de rayons W/2 × H/2. Le remplissage ne se réduit pas
// avec `BorderThickness` ; le tracé de bordure reprend le même chemin avec un segment final `L(W/2 + BT/2),0` (relevé).
const partialPath = (variant: string | null | undefined, width: number, height: number, offset: number) => {
  const x = width / 2;
  const y = height / 2;
  const arc = `A ${x},${y} 0 ${variant === 'ThreeQuarterCircle' ? 1 : 0},1 ${x},0 L${x + offset},0`;
  if (variant === 'QuarterCircle') return `M${x},0 L${x},${y} L0,${y} ${arc}`;
  if (variant === 'ThreeQuarterCircle') return `M${x},0 L${x},${y} L${width},${y} ${arc}`;
  return `M${x},0 L${x},${height} ${arc}`;
};

/** Quart, demi (défaut) ou trois-quarts de cercle (relevé player), variantes `QuarterCircle`, `HalfCircle`, `ThreeQuarterCircle`. */
export function PartialCircleView(props: ViewProps) {
  const { variant } = props;
  return (
    <Shape
      {...props}
      fill={shapeFill(props.read)}
      draw={(p) => <path d={partialPath(variant, p.width, p.height, 0)} fill={p.fill} />}
      outline={(p) => <path d={partialPath(variant, p.width, p.height, p.thickness / 2)} fill="transparent" stroke={p.stroke} strokeWidth={p.thickness} strokeDasharray={p.dash} />}
    />
  );
}
