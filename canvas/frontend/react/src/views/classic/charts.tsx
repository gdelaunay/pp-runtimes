// Graphiques classiques : BarChart (histogramme), LineChart, PieChart et Legend. Le player les dessine avec Flotr2 (canevas,
// étiquettes en HTML) piloté par Charts.js ; on en reprend la géométrie en SVG, avec les mêmes étiquettes HTML :
//   · marges du tracé : titre fantôme (hauteur d'un texte gras de 15px) + 1 en haut ; en bas, la largeur de la plus longue
//     étiquette X (complétée à 8 « X », 30 % de Height au plus) + labelMargin + 1 ; à gauche, la plus large étiquette Y
//     + labelMargin + 1. Textes mesurés dans la police du player (Segoe UI) à Size × 1,2 px ;
//   · axe Y : 5 graduations « rondes » (1, 2, 2,5, 5 × 10ⁿ), une graduation de marge de part et d'autre, 0 si les données
//     sont positives ; histogramme : bornes SeriesAxisMin/Max, courbe : YAxisMin/Max ;
//   · grille (GridStyle) : lignes horizontales #DDDDDD, axes #545454 (bas, gauche) ;
//   · histogramme à une série : une couleur par barre ; à plusieurs, une par série, barres côte à côte ; plus large que
//     la place, il défile (MinimumBarWidth) ; Markers : la valeur au-dessus de la barre (MarkerSuffix) ;
//   · secteurs : depuis l'angle π²/2 (sic), rayon 30 % du côté, étiquettes à l'extérieur (LabelPosition), tronquées à 15
//     caractères, masquées sous 1/15 du total ; sélection : disque éclaté de 5 px, secteur éclairci de 30 %, bord assombri ;
//     survol : de même, sans le bord ;
//   · clic (DisplayMode Edit) : histogramme, la barre ; courbe, la série (tracée en 5 px) ; secteur, le secteur. Le moteur
//     en tire Selected et SelectedItems (Runtime.Charts).
// Données : Items publié avec ses colonnes lues (« __Labels », « __SeriesN », « __Series », AppLoader.ChartItems).
import { useLayoutEffect, useMemo, useRef, useState, type CSSProperties, type MouseEvent, type ReactElement, type ReactNode } from 'react';
import { nameProps, tabIndex, visuallyHidden } from '../../a11y';
import { locale, tr } from '../../i18n';
import type { Value } from '../../protocol';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, num, word, WEIGHTS, type Read } from '../../style';
import type { ViewProps } from '../view';

// ---- Données et couleurs ----

type Row = Record<string, unknown>;

const rowsOf = (v: Value | undefined): Row[] => (Array.isArray(v) ? v.filter((r): r is Row => typeof r === 'object' && r !== null) : []);

/** Colonne lue d'une ligne : la projection du moteur (`__Labels`), sinon la colonne de ce nom (Items sans colonnes Studio). */
const column = (row: Row, name: string): unknown => (`__${name}` in row ? row[`__${name}`] : row[name]);

/** Valeur dessinée : un nombre, 0 sinon (Charts.js : `Series1 ? Series1 : 0`). */
const amount = (v: unknown): number => (typeof v === 'number' && Number.isFinite(v) ? v : 0);

interface Rgba {
  r: number;
  g: number;
  b: number;
  a: number;
}

// Palette du player sans ItemColorSet (Charts.js)
const DEFAULT_COLORS: Rgba[] = [
  [1, 176, 241], [146, 208, 81], [112, 48, 160], [253, 193, 0], [176, 0, 0], [0, 210, 210], [119, 119, 119], [255, 131, 6], [2, 33, 97], [0, 175, 82],
].map(([r, g, b]) => ({ r: r!, g: g!, b: b!, a: 1 }));

function parseColor(v: unknown): Rgba | undefined {
  const m = typeof v === 'string' ? /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(v) : null;
  return m ? { r: parseInt(m[1]!, 16), g: parseInt(m[2]!, 16), b: parseInt(m[3]!, 16), a: parseInt(m[4]!, 16) / 255 } : undefined;
}

/** `ColorFade` : vers le blanc (positif) ou le noir (négatif). */
function fade(c: Rgba, f: number): Rgba {
  const ch = (v: number) => Math.round(f >= 0 ? v + (255 - v) * f : v * (1 + f));
  return { r: ch(c.r), g: ch(c.g), b: ch(c.b), a: c.a };
}

/**
 * Couleurs d'`ItemColorSet` comme le player : aucune, la palette par défaut ; une seule, cinq éclaircies puis cinq
 * assombries (pas de 15 %) ; sinon telles quelles. Répétées jusqu'à `count`.
 */
function itemColors(set: Value | undefined, count: number): Rgba[] {
  const list = rowsOf(set).map((r) => parseColor(r.Value ?? Object.values(r)[0])).filter((c): c is Rgba => c !== undefined);
  const base =
    list.length === 0 ? DEFAULT_COLORS
    : list.length === 1 ? [0, 1, 2, 3, 4, -1, -2, -3, -4, -5].map((i) => fade(list[0]!, 0.15 * i))
    : list;
  return Array.from({ length: count }, (_, i) => base[i % base.length]!);
}

const css = (c: Rgba, alpha = c.a) => `rgba(${c.r},${c.g},${c.b},${alpha})`;

// ---- Textes ----

// Police du corps de page du player, celle où Flotr mesure ses étiquettes (relevé : 15px Segoe UI)
const MEASURE_FONT = '"Segoe UI", Tahoma, Helvetica, sans-serif';
let measureContext: CanvasRenderingContext2D | null | undefined;

function textWidth(text: string, font: string, px: number): number {
  if (measureContext === undefined)
    measureContext = typeof document === 'undefined' || /jsdom/i.test(globalThis.navigator?.userAgent ?? '') ? null : document.createElement('canvas').getContext('2d');
  if (!measureContext) return text.length * px * 0.55;
  measureContext.font = font;
  return measureContext.measureText(text).width;
}

/** Boîte d'un texte comme `offsetWidth`/`offsetHeight` d'une div du player (hauteur de ligne normale de Segoe UI). */
function textBox(text: string, px: number, bold = false): { w: number; h: number } {
  if (!text) return { w: 0, h: 0 };
  return { w: Math.round(textWidth(text, `${bold ? 'bold ' : ''}${px}px ${MEASURE_FONT}`, px)), h: Math.round(px * 1.33) };
}

/** Police du contrôle, repli sans-serif comme au player (`"Open Sans", sans-serif`). */
const withFallback = (font: string | undefined) => (font ? `${font}, sans-serif` : undefined);

/** `Text(n)` : nombre sans séparateur de milliers, virgule décimale en français. */
const numberText = (n: number) => (locale() === 'fr-FR' ? String(n).replace('.', ',') : String(n));

// ---- Axes (Flotr2) ----

function tickSize(min: number, max: number, decimals: number | null): number {
  const delta = (max - min) / 5;
  const magn = Math.pow(10, Math.floor(Math.log(delta) / Math.LN10));
  const norm = delta / magn;
  const size = norm < 1.5 ? 1 : norm < 2.25 ? 2 : norm < 3 ? (decimals === 0 ? 2 : 2.5) : norm < 7.5 ? 5 : 10;
  return size * magn;
}

interface Range {
  min: number;
  max: number;
  tick: number;
}

/** Bornes d'un axe (`calculateRange`) : bornes données, sinon les données ; `autoscale`, une graduation de marge. */
function range(datamin: number, datamax: number, fixedMin: number | undefined, fixedMax: number | undefined, autoscale: boolean): Range {
  let min = fixedMin ?? datamin;
  let max = fixedMax ?? datamax;
  if (max === min) {
    const widen = max ? 0.01 : 1;
    if (fixedMin === undefined) min -= widen;
    if (fixedMax === undefined) max += widen;
  }
  const tick = tickSize(min, max, null);
  if (fixedMin === undefined && autoscale) {
    min -= tick;
    if (min < 0 && datamin >= 0) min = 0;
    min = tick * Math.floor(min / tick);
  }
  if (fixedMax === undefined && autoscale) {
    max += tick;
    if (max > 0 && datamax <= 0 && datamax !== datamin) max = 0;
    max = tick * Math.ceil(max / tick);
  }
  if (min === max) max = min + 1;
  return { min, max, tick };
}

interface Tick {
  v: number;
  label: string;
}

function ticks({ min, max, tick }: Range): Tick[] {
  const out: Tick[] = [];
  const start = tick * Math.ceil(min / tick);
  const decimals = Math.max(0, 1 - Math.floor(Math.log(tick) / Math.LN10));
  for (let i = 0, v = start; v <= max; v = start + ++i * tick) {
    const fixed = parseFloat(v.toFixed(decimals));
    out.push({ v: fixed, label: numberText(fixed) });
  }
  return out;
}

/** Étiquette X trop longue : coupée avec « … » (`getMaxLength` de Charts.js). */
const cut = (text: string, max: number) => (text.length > max ? `${text.slice(0, max)}…` : text);

type Grid = 'all' | 'xonly' | 'yonly' | 'none';

function gridStyle(read: Read, fallback: Grid): Grid {
  const g = (word(read('GridStyle')) ?? '').toLowerCase();
  return g === 'all' || g === 'xonly' || g === 'yonly' || g === 'none' ? g : fallback;
}

interface Frame {
  left: number;
  top: number;
  plotW: number;
  plotH: number;
  x: (v: number) => number;
  y: (v: number) => number;
  yRange: Range;
  yTicks: Tick[];
  yLabel: { w: number; h: number };
  xBox: number;
}

interface FrameInput {
  width: number;
  height: number;
  size: number;
  margin: number;
  xLabels: string[];
  grid: Grid;
  yAngle: number;
  xMin: number;
  xMax: number;
  yRange: Range;
  maxLabelHeight: number;
}

/** Mesures d'étiquettes qui ne dépendent pas de la largeur : boîte X, boîte Y (`calculateTextDimensions`). */
function labelBoxes(xLabels: string[], yTicks: Tick[], grid: Grid, size: number, yAngle: number, maxLabelHeight: number) {
  const px = size * 1.2;
  const longest = (list: string[]) => list.reduce((a, b) => (b.length > a.length ? b : a), '');
  const xLongest = grid === 'yonly' || grid === 'none' ? '' : longest(xLabels);
  const xBox = Math.min(textBox(xLongest.length < 8 ? `${xLongest}XXXXXXXX`.slice(0, 8) : xLongest, px).w, maxLabelHeight);
  const yLongest = grid === 'xonly' || grid === 'none' ? '' : longest(yTicks.map((t) => t.label));
  const yLabel = textBox(yLongest, px);
  const angled = yLabel.w * Math.abs(Math.sin((yAngle / 180) * Math.PI)) * 1.34;
  return { xBox, yLabel: { w: yLabel.w, h: Math.max(yLabel.h, angled) } };
}

function frame(input: FrameInput): Frame {
  const { width, height, margin, grid, xMin, xMax, yRange } = input;
  const yTicks = ticks(yRange);
  const { xBox, yLabel } = labelBoxes(input.xLabels, yTicks, grid, input.size, input.yAngle, input.maxLabelHeight);
  const xShow = grid !== 'yonly' && grid !== 'none';
  const yShow = grid !== 'xonly' && grid !== 'none';
  const top = Math.floor(textBox('placeholder', 15, true).h + 1);
  const bottom = (xShow ? xBox + margin : 0) + 1;
  const left = (yShow ? yLabel.w + margin : 0) + 1;
  const plotW = width - left - 1;
  const plotH = height - top - bottom;
  return {
    left,
    top,
    plotW,
    plotH,
    x: (v) => ((v - xMin) * plotW) / (xMax - xMin),
    y: (v) => plotH - ((v - yRange.min) * plotH) / (yRange.max - yRange.min),
    yRange,
    yTicks,
    yLabel,
    xBox,
  };
}

/** Grille, axes et étiquettes d'un histogramme ou d'une courbe ; les données dessinées en enfants (coordonnées du tracé). */
function Axes({ f, grid, xLabels, xAngle, yAngle, margin, children, overlay }: {
  f: Frame;
  grid: Grid;
  xLabels: [number, string][];
  xAngle: number;
  yAngle: number;
  margin: number;
  children: ReactNode;
  overlay?: ReactNode;
}): ReactElement {
  const xShow = grid !== 'yonly' && grid !== 'none';
  const yShow = grid !== 'xonly' && grid !== 'none';
  const { min, max } = f.yRange;
  const outline = grid === 'none' ? '' : grid === 'xonly' ? 's' : grid === 'yonly' ? 'w' : 'ws';
  const o = -0.5;
  const pw = f.plotW - 0.5;
  const ph = f.plotH + 0.5;
  const angle = ((xAngle % 360) + 360) % 360;
  return (
    <>
      <svg style={{ position: 'absolute', left: 0, top: 0, overflow: 'hidden' }} width="100%" height="100%" aria-hidden="true">
        <g transform={`translate(${f.left},${f.top})`}>
          {yShow &&
            f.yTicks
              .filter((t) => t.v > min && t.v < max)
              .map((t) => <line key={t.v} x1={0} x2={f.plotW} y1={Math.floor(f.y(t.v)) + 0.5} y2={Math.floor(f.y(t.v)) + 0.5} stroke="#DDDDDD" />)}
          {children}
          {outline.includes('s') && <line x1={pw} y1={ph} x2={o} y2={ph} stroke="#545454" />}
          {outline.includes('w') && <line x1={o} y1={ph} x2={o} y2={o} stroke="#545454" />}
        </g>
      </svg>
      <div className="pp-chart-labels" style={{ fontSize: 'smaller', whiteSpace: 'nowrap' }} aria-hidden="true">
        {xShow &&
          xLabels.map(([v, text], i) => {
            let left = f.left + f.x(v);
            let top = f.top + f.plotH + margin;
            if (left < 0 || left > f.left + f.plotW + 1) return null;
            // Angles de 180 à 360 : l'étiquette part vers la gauche, décalée pour rester sous l'axe (getTransformedCoordinates)
            if (angle > 180 && angle <= 270) {
              left += f.xBox * Math.cos(((angle - 180) / 180) * Math.PI);
              top += f.xBox * Math.sin(((angle - 180) / 180) * Math.PI);
            } else if (angle > 270) {
              left -= f.xBox * Math.cos(((360 - angle) / 180) * Math.PI);
              top += f.xBox * Math.sin(((360 - angle) / 180) * Math.PI);
            }
            return (
              <div
                key={i}
                style={{ position: 'absolute', top, left, width: f.xBox, textAlign: angle >= 180 ? 'right' : 'left', transform: `rotate(${angle}deg)`, transformOrigin: '0 50%' }}
              >
                {text}
              </div>
            );
          })}
        {yShow &&
          f.yTicks.map((t) => (
            <div
              key={t.v}
              style={{ position: 'absolute', top: f.top + f.y(t.v) - f.yLabel.h / 2, left: 0, width: f.left - margin, textAlign: 'right', transform: `rotate(${((yAngle % 360) + 360) % 360}deg)` }}
            >
              {t.label}
            </div>
          ))}
      </div>
      {overlay}
    </>
  );
}

// ---- Accessibilité (Charts.js) : un tableau des données et un bouton par élément, hors de la vue ----

function DataTable({ id, caption, head, rows }: { id?: string; caption: string; head: string[]; rows: string[][] }): ReactElement {
  return (
    <table style={visuallyHidden}>
      <caption id={id}>{caption}</caption>
      <tbody>
        <tr>{head.map((h, i) => <th key={i} scope="col">{h}</th>)}</tr>
        {rows.map((r, i) => (
          <tr key={i}>
            <th scope="row">{r[0]}</th>
            {r.slice(1).map((c, j) => <td key={j}>{c}</td>)}
          </tr>
        ))}
      </tbody>
    </table>
  );
}

/**
 * Bouton d'accessibilité d'un élément de graphique (Charts.js) : hors de la vue à gauche, il vient en haut à gauche du
 * graphique quand il a le focus (relevé : x -380 px, puis visible à (20, 104)), au style natif du navigateur, dans la police
 * du contrôle.
 */
const a11yButton = (focused: boolean): CSSProperties => ({ position: 'absolute', left: focused ? 0 : -380, top: 0, font: 'inherit' });

// Le graphique lui-même n'est pas un arrêt de tabulation (relevé : Tab entre directement dans la première barre), seuls ses
// boutons le sont ; un `TabIndex` positif reste honoré
const chartTabIndex = (read: Read) => ((num(read('TabIndex')) ?? 0) > 0 ? 0 : -1);

const ariaValue = (label: string, v: unknown) =>
  v === null || v === undefined ? tr`${label}, aucune valeur` : tr`${label}, valeur ${typeof v === 'number' ? numberText(v) : String(v)}`;

// ---- Conteneur commun ----

function useChart(read: Read) {
  const edit = displayMode(read) === 'Edit';
  const font: CSSProperties = {
    fontFamily: withFallback(word(read('Font'))),
    fontSize: `${num(read('Size')) ?? 10}pt`,
    color: cssColor(read('Color')),
  };
  const padding = (side: string) => num(read(`Padding${side}`)) ?? 0;
  return { edit, font, pad: { top: padding('Top'), right: padding('Right'), bottom: padding('Bottom'), left: padding('Left') } };
}

/** Sélection locale (dessin), remise à zéro quand Items change, comme au player. */
function useSelection<T>(items: Value | undefined): [T | null, (v: T | null) => void] {
  const key = useMemo(() => JSON.stringify(items ?? null), [items]);
  const [state, setState] = useState<{ key: string; value: T | null }>({ key, value: null });
  return [state.key === key ? state.value : null, (value) => setState({ key, value })];
}

// ---- Histogramme ----

export function BarChartView({ id, read, box }: ViewProps): ReactElement {
  const { client } = useRuntime();
  const { edit, font, pad } = useChart(read);
  const items = read('Items');
  const rows = rowsOf(items);
  const [selected, setSelected] = useSelection<{ item: number; series: number }>(items);
  // Bouton d'accessibilité qui a le focus : sa barre prend un cadre noir (relevé)
  const [focused, setFocused] = useState<string | null>(null);
  const tableId = `${id}-donnees`;
  const size = num(read('Size')) ?? 10;
  const width = num(read('Width')) ?? 400;
  const height = num(read('Height')) ?? 400;
  const grid = gridStyle(read, 'xonly');
  const xAngle = num(read('XLabelAngle')) ?? 60;
  const yAngle = num(read('YLabelAngle')) ?? 0;
  const gap = (num(read('ItemsGap')) ?? 0) / 100;
  const markers = bool(read('Markers')) === true;
  const suffix = word(read('MarkerSuffix')) ?? '';
  const seriesNames = rowsOf(read('SeriesLabels')).map((r) => String(r.Value ?? ''));
  const colors = itemColors(read('ItemColorSet'), 1000);
  const alpha = colors[0]?.a ?? 1;

  // Séries numériques (Series1…, tant qu'une des 100 premières lignes a un nombre), NumberOfSeries au plus
  let dataCount = 0;
  for (let s = 1; s <= 10 && rows.slice(0, 100).some((r) => typeof column(r, `Series${s}`) === 'number'); s++) dataCount++;
  const shown = num(read('NumberOfSeries')) ?? 1;
  const count = shown > 0 && shown < 11 && dataCount > shown ? shown : dataCount;
  const barWidth = gap > 0 ? 1 / (count + count * gap) : 1 / Math.max(count, 1);
  const step = gap > 0 ? 1 / count : (1 + gap) / count;
  // Une série : un « série » par barre (une couleur chacune) ; plusieurs : une série par colonne, barres côte à côte
  const series: { item: number; series: number; x: number; y: number }[][] =
    rows.length === 0 || count === 0 ? [[{ item: 0, series: 0, x: 0, y: 0 }]]
    : count === 1 ? rows.map((r, i) => [{ item: i, series: 0, x: i, y: amount(column(r, 'Series1')) }])
    : Array.from({ length: count }, (_, s) => rows.map((r, i) => ({ item: i, series: s, x: i + step * s, y: amount(column(r, `Series${s + 1}`)) })));
  const points = series.flat();

  const maxLength = Math.ceil((0.3 * height) / (1.34 * Math.max(1, size)));
  const xLabels: [number, string][] = rows.map((r, i) => {
    const l = column(r, 'Labels');
    return [i, cut(typeof l === 'string' ? l : `[${i + 1}]`, maxLength)];
  });

  // Axes : X sans marge d'autoscale, élargi d'une demi-barre (grille sans lignes) ou d'une barre ; Y avec marge
  const xs = points.map((p) => p.x);
  let xMin = Math.min(...xs);
  let xMax = Math.max(...xs);
  if (xMin === xMax) {
    const widen = xMax ? 0.01 : 1;
    xMin -= widen;
    xMax += widen;
  }
  const side = grid === 'xonly' || grid === 'none' ? barWidth / 2 + 0.05 : barWidth;
  xMin = Math.min(Math.min(...xs) - side, xMin);
  xMax = Math.max(Math.max(...xs) + side, xMax);
  const ys = points.map((p) => p.y);
  const fixedMax = num(read('SeriesAxisMax'));
  const yr = range(Math.min(...ys), Math.max(...ys), num(read('SeriesAxisMin')), fixedMax, true);
  if (fixedMax === undefined && yr.max === Math.max(...ys)) yr.max += 0.1 * (yr.max - yr.min);

  // Largeur du canevas : la place (Width - marges + 50, moins la dernière étiquette X), ou MinimumBarWidth par barre et défilement
  const maxLabelHeight = 0.3 * height;
  const boxes = labelBoxes(xLabels.map(([, t]) => t), ticks(yr), grid, size, yAngle, maxLabelHeight);
  const xPad = grid === 'yonly' || grid === 'none' || rows.length === 0 ? 0 : boxes.xBox;
  const yPad = grid === 'xonly' || grid === 'none' ? 0 : Math.max(0, boxes.yLabel.w);
  const room = width - pad.left - pad.right - yPad - xPad + 50;
  const needed = (count === 1 ? series.length : (series[0]?.length ?? 0)) * Math.max(count, 1) * (num(read('MinimumBarWidth')) ?? 25);
  const canvasW = needed > room ? needed + yPad : room + yPad;
  const canvasH = height - pad.top - pad.bottom;
  const f = frame({ width: canvasW, height: canvasH, size, margin: 10, xLabels: xLabels.map(([, t]) => t), grid, yAngle, xMin, xMax, yRange: yr, maxLabelHeight });

  const geometry = (p: { x: number; y: number }) => {
    const left = f.x(p.x - barWidth / 2);
    const right = f.x(p.x + barWidth / 2);
    const top = f.y(p.y);
    const bottom = Math.max(0, f.y(0));
    return { x: Math.min(left, right), w: Math.abs(right - left), y: Math.min(top, bottom), h: Math.abs(bottom - top) };
  };
  const colorOf = (p: { item: number; series: number }) => (count === 1 ? colors[p.item % colors.length]! : colors[p.series % colors.length]!);
  const pick = (p: { item: number; series: number }) => {
    if (!edit || rows.length === 0) return;
    setSelected({ item: p.item, series: p.series });
    client.chart(id, p.item, p.series);
  };
  const chosen = selected && points.find((p) => p.item === selected.item && p.series === selected.series);
  // Barre du bouton d'accessibilité qui a le focus
  const keyboardBar = focused && points.find((p) => `${p.item}-${p.series}` === focused);

  const markerFor = (p: { x: number; y: number }, i: number) => {
    const label = numberText(p.y) + suffix;
    const w = Math.floor(textWidth(label, '10px sans-serif', 10) + 2 + 4);
    const h = Math.floor(size + 6 + 4);
    const cx = f.x(p.x);
    const cy = f.y(p.y);
    if (!(cx > 0 && cy < f.plotH)) return null;
    const left = Math.floor(cx - w / 2 - 2) + 0.5 + f.left + 2;
    const top = Math.floor(cy - h - 4) + 0.5 + f.top;
    return <div key={i} style={{ position: 'absolute', left: left + 2, top: top + 2, lineHeight: 0.8 }}>{label}</div>;
  };

  const head = ['', ...seriesNames];
  return (
    <div id={id} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box' }} tabIndex={chartTabIndex(read)} {...nameProps(read)}>
      <div style={{ ...font, boxSizing: 'border-box', width: '100%', height: '100%', padding: `${pad.top}px ${pad.right}px ${pad.bottom}px ${pad.left}px` }}>
        <div aria-hidden="true" style={{ width: width - pad.left - pad.right + 50, height: canvasH, overflowX: 'auto', overflowY: 'hidden' }}>
          <div style={{ position: 'relative', width: canvasW, height: canvasH, paddingRight: needed > room ? xPad : 0 }}>
            <Axes
              f={f}
              grid={grid}
              xLabels={xLabels}
              xAngle={xAngle}
              yAngle={yAngle}
              margin={10}
              overlay={markers && rows.length > 0 ? points.map(markerFor) : null}
            >
              {rows.length > 0 &&
                points.map((p, i) => {
                  const g = geometry(p);
                  return <rect key={i} x={g.x} y={g.y} width={g.w} height={g.h} fill={css(colorOf(p), alpha)} onClick={() => pick(p)} />;
                })}
              {chosen && (() => {
                const g = geometry(chosen);
                return <rect x={g.x} y={g.y} width={g.w} height={g.h} fill="none" stroke={css(fade(colors[chosen.series % colors.length]!, -0.5))} strokeWidth={2} pointerEvents="none" />;
              })()}
              {keyboardBar && (() => {
                const g = geometry(keyboardBar);
                return <rect x={g.x} y={g.y} width={g.w} height={g.h} fill="none" stroke="#000000" strokeWidth={3} pointerEvents="none" />;
              })()}
            </Axes>
          </div>
        </div>
        {displayMode(read) !== 'View' && (
          <div style={{ position: 'absolute', left: 0, top: 0, width: 0, height: 0 }}>
            {rows.flatMap((r, i) =>
              Array.from({ length: shown }, (_, s) => {
                const label = typeof column(r, 'Labels') === 'string' ? (column(r, 'Labels') as string) : `[${i + 1}]`;
                const key = `${i}-${s}`;
                return (
                  <button
                    key={key} type="button" disabled={!edit} aria-label={ariaValue(label, column(r, `Series${s + 1}`))}
                    aria-describedby={tableId} style={a11yButton(focused === key)}
                    onFocus={() => setFocused(key)}
                    onBlur={() => setFocused((f) => (f === key ? null : f))}
                    onClick={() => pick({ item: i, series: s })}
                  >
                    {tr`Sélectionner ${label}, ${seriesNames[s] ?? ''}`}
                  </button>
                );
              }),
            )}
          </div>
        )}
        <DataTable
          id={tableId}
          caption={tr`Données du graphique à barres`}
          head={head}
          rows={rows.map((r) => [String(column(r, 'Labels') ?? ''), ...seriesNames.map((_, s) => String(column(r, `Series${s + 1}`) ?? ''))])}
        />
      </div>
    </div>
  );
}

// ---- Courbes ----

export function LineChartView({ id, read, box }: ViewProps): ReactElement {
  const { client } = useRuntime();
  const { edit, font, pad } = useChart(read);
  const items = read('Items');
  const rows = rowsOf(items);
  const [selected, setSelected] = useSelection<{ item: number; series: number }>(items);
  const size = num(read('Size')) ?? 11;
  const width = num(read('Width')) ?? 400;
  const height = num(read('Height')) ?? 400;
  const grid = gridStyle(read, 'all');
  const xAngle = num(read('XLabelAngle')) ?? 60;
  const yAngle = num(read('YLabelAngle')) ?? 0;
  const markers = read('Markers') === null || bool(read('Markers')) !== false;
  const showValues = bool(read('ShowValues')) === true;
  const seriesNames = rowsOf(read('SeriesLabels')).map((r) => String(r.Value ?? ''));
  const colors = itemColors(read('ItemColorSet'), 10);

  let dataCount = 0;
  for (let s = 1; s <= 10 && rows.slice(0, 100).some((r) => typeof column(r, `Series${s}`) === 'number'); s++) dataCount++;
  const shown = num(read('NumberOfSeries')) ?? 1;
  const count = shown > 0 && shown <= 10 && dataCount > shown ? shown : dataCount;
  const series: number[][] =
    rows.length === 0 || count === 0 ? [[0]] : Array.from({ length: count }, (_, s) => rows.map((r) => amount(column(r, `Series${s + 1}`))));
  const n = series[0]?.length ?? 0;

  const maxLength = Math.ceil((0.3 * height) / 10);
  const xLabels: [number, string][] = rows.map((r, i) => {
    const l = column(r, 'Labels');
    return [i, cut(typeof l === 'string' ? l : `[${i + 1}]`, maxLength)];
  });
  const values = series.flat();
  const yr = range(Math.min(...values), Math.max(...values), num(read('YAxisMin')), num(read('YAxisMax')), true);
  const canvasW = width - pad.left - pad.right;
  const canvasH = height - pad.top - pad.bottom;
  const f = frame({ width: canvasW, height: canvasH, size, margin: 5, xLabels: xLabels.map(([, t]) => t), grid, yAngle, xMin: -0.5, xMax: n - 0.25, yRange: yr, maxLabelHeight: 0.3 * height });

  const inside = (x: number, y: number) => x >= 0 && x <= f.plotW && y >= 0 && y <= f.plotH;
  // Point visé (hit de Flotr, en unités des axes) : près d'un point (5 % d'une graduation sur chaque axe) ou d'un segment
  // (produit vectoriel non normalisé sous 0,5, entre ses deux x), l'extrémité la plus proche ; la dernière série touchée gagne
  const xTick = tickSize(-0.5, n - 0.25, null);
  const hitAt = (e: MouseEvent<HTMLDivElement>): { item: number; series: number } | null => {
    if (rows.length === 0) return null;
    const r = e.currentTarget.getBoundingClientRect();
    const scale = r.width / e.currentTarget.offsetWidth || 1;
    const x = -0.5 + (((e.clientX - r.left) / scale - f.left) * (n - 0.25 + 0.5)) / f.plotW;
    const y = yr.min + ((f.plotH - ((e.clientY - r.top) / scale - f.top)) * (yr.max - yr.min)) / f.plotH;
    let found: { item: number; series: number } | null = null;
    series.forEach((values, s) => {
      for (let i = 0; i < values.length - 1; i++) {
        const [x1, y1, x2, y2] = [i, values[i]!, i + 1, values[i + 1]!];
        const nearPoint = Math.abs(x - x1) <= xTick * 0.05 && Math.abs(y - y1) <= yr.tick * 0.05;
        const nearSegment = Math.abs((y1 - y2) * x + (x2 - x1) * y + (x1 * y2 - x2 * y1)) < 0.5 && x >= x1 && x <= x2;
        if (nearPoint || nearSegment) {
          const first = (x - x1) ** 2 + (y - y1) ** 2 <= (x - x2) ** 2 + (y - y2) ** 2;
          found = { item: first ? i : i + 1, series: s };
          break;
        }
      }
    });
    return found;
  };
  // Info-bulle « (valeur) » : suit le dernier point visé tant que la souris reste sur le graphique ; celle du point cliqué reste
  const [hover, setHover] = useState<{ item: number; series: number } | null>(null);
  // Bouton d'accessibilité qui a le focus : il vient en haut à gauche, sans surligner la courbe (relevé)
  const [focused, setFocused] = useState<number | null>(null);
  const tableId = `${id}-donnees`;
  const track = !showValues && displayMode(read) !== 'Disabled';
  const click = (e: MouseEvent<HTMLDivElement>) => {
    if (!edit || rows.length === 0) return;
    const hit = hitAt(e);
    if (hit) {
      setSelected({ item: hit.item, series: hit.series });
      client.chart(id, hit.item, hit.series);
    } else if (selected) {
      setSelected(null);
      client.chart(id, -1, 0);
    }
  };

  const valueBoxes = showValues && rows.length > 0
    ? series.flatMap((values, s) =>
        values.map((v, i) => {
          const x = f.x(i);
          const y = f.y(v);
          if (!(x > 0 && y < f.plotH)) return null;
          return (
            <div
              key={`${s}-${i}`}
              style={{ position: 'absolute', left: Math.floor(x) + 0.5 + f.left + 2 + 2, top: Math.floor(y) + 0.5 + f.top + 2, backgroundColor: '#000000b3', borderRadius: 5, padding: 5, color: '#ffffff', lineHeight: 1.2 }}
            >
              {`(${v})`}
            </div>
          );
        }),
      )
    : null;

  // Style de Flotr (S_MOUSETRACK), à 8 px en bas à droite du point ; valeur à une décimale (trackDecimals), 0 tel quel
  const tooltip = (p: { item: number; series: number } | null, key: string) => {
    const v = p && series[p.series]?.[p.item];
    if (!track || !p || v === undefined || v === null) return null;
    return (
      <div
        key={key}
        className="flotr-mouse-value"
        style={{ position: 'absolute', top: 8 + f.top + f.y(v), left: 8 + f.left + f.x(p.item), opacity: 0.7, backgroundColor: '#000', color: '#fff', padding: '2px 8px', borderRadius: 4, whiteSpace: 'nowrap' }}
      >
        {`(${v ? v.toFixed(1) : v})`}
      </div>
    );
  };
  const sameAsSelected = hover && selected && hover.item === selected.item && hover.series === selected.series;

  return (
    <div id={id} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box' }} tabIndex={chartTabIndex(read)} {...nameProps(read)}>
      <div style={{ ...font, boxSizing: 'border-box', width: '100%', height: '100%', padding: `${pad.top}px ${pad.right}px ${pad.bottom}px ${pad.left}px` }}>
        <div
          aria-hidden="true"
          style={{ position: 'relative', width: canvasW, height: canvasH }}
          onClick={click}
          onMouseMove={(e) => {
            const hit = hitAt(e);
            if (hit && (hit.item !== hover?.item || hit.series !== hover?.series)) setHover(hit);
          }}
          onMouseLeave={() => setHover(null)}
        >
          <Axes
            f={f}
            grid={grid}
            xLabels={xLabels}
            xAngle={xAngle}
            yAngle={yAngle}
            margin={5}
            overlay={<>{valueBoxes}{tooltip(selected, 'selected')}{!sameAsSelected && tooltip(hover, 'hover')}</>}
          >
            {rows.length > 0 &&
              series.map((values, s) => {
                const color = css(colors[s % colors.length]!);
                const path = values.map((v, i) => `${i === 0 ? 'M' : 'L'}${f.x(i)},${f.y(v)}`).join('');
                return (
                  <g key={s}>
                    {values.length > 1 && <path d={path} fill="none" stroke={color} strokeWidth={selected?.series === s ? 5 : 2} strokeLinejoin="round" />}
                    {markers &&
                      values.map((v, i) =>
                        inside(f.x(i), f.y(v)) ? <circle key={i} cx={f.x(i)} cy={f.y(v)} r={3} fill="#FFFFFF" stroke={color} strokeWidth={2} /> : null,
                      )}
                  </g>
                );
              })}
            {selected && rows.length > 0 && series[selected.series] && (
              <circle
                cx={f.x(selected.item)}
                cy={f.y(series[selected.series]![selected.item] ?? 0)}
                r={3}
                fill="#FFFFFF"
                stroke={css(fade(colors[selected.series % colors.length]!, -0.5))}
                strokeWidth={2}
              />
            )}
          </Axes>
        </div>
        {displayMode(read) !== 'View' && (
          <div style={{ position: 'absolute', left: 0, top: 0, width: 0, height: 0 }}>
            {seriesNames.map((name, s) => (
              <button
                key={s}
                type="button"
                disabled={!edit}
                aria-describedby={tableId}
                style={a11yButton(focused === s)}
                onFocus={() => setFocused(s)}
                onBlur={() => setFocused((f) => (f === s ? null : f))}
                onClick={() => {
                  if (!edit || rows.length === 0) return;
                  setSelected({ item: 0, series: s });
                  client.chart(id, 0, s);
                }}
              >
                {tr`Sélectionner ${name}`}
              </button>
            ))}
          </div>
        )}
        <DataTable
          id={tableId}
          caption={tr`Données du graphique en courbes`}
          head={['', ...seriesNames]}
          rows={rows.map((r) => [String(column(r, 'Labels') ?? ''), ...seriesNames.map((_, s) => String(column(r, `Series${s + 1}`) ?? ''))])}
        />
      </div>
    </div>
  );
}

// ---- Secteurs ----

const PIE_START = 2 * Math.PI * (Math.PI / 4);

function slicePath(cx: number, cy: number, r: number, start: number, end: number): string {
  if (end - start >= 2 * Math.PI - 1e-9) {
    return `M${cx + r},${cy}A${r},${r} 0 1 1 ${cx - r},${cy}A${r},${r} 0 1 1 ${cx + r},${cy}Z`;
  }
  const large = end - start > Math.PI ? 1 : 0;
  return `M${cx},${cy}L${cx + r * Math.cos(start)},${cy + r * Math.sin(start)}A${r},${r} 0 ${large} 1 ${cx + r * Math.cos(end)},${cy + r * Math.sin(end)}Z`;
}

export function PieChartView({ id, read, box }: ViewProps): ReactElement {
  const { client } = useRuntime();
  const { edit, font } = useChart(read);
  const items = read('Items');
  const all = rowsOf(items).slice(0, 100);
  const [selected, setSelected] = useSelection<number>(items);
  const [hover, setHover] = useState<number | null>(null);
  const width = Math.max(1, num(read('Width')) ?? 400);
  const height = Math.max(1, num(read('Height')) ?? 400);
  const colors = itemColors(read('ItemColorSet'), 100);
  const alpha = colors[0]?.a ?? 1;
  const showLabels = bool(read('ShowLabels')) !== false;
  const outside = (word(read('LabelPosition')) ?? 'Outside').toLowerCase() !== 'inside';
  const thickness = num(read('ItemBorderThickness')) ?? 2;
  const border = thickness < 1 ? undefined : cssColor(read('ItemBorderColor'));
  const labelOf = (r: Row, i: number) => (typeof column(r, 'Labels') === 'string' ? (column(r, 'Labels') as string) : `Item(${i + 1})`);

  // Secteurs : lignes à valeur positive ou nulle (Series ≥ 0), si une des lignes a un nombre
  const numeric = all.some((r) => typeof column(r, 'Series') === 'number');
  const slices = numeric
    ? all.flatMap((r, i) => {
        const v = column(r, 'Series');
        return v === null || v === undefined || (typeof v === 'number' && v >= 0) ? [{ item: i, value: amount(v), label: labelOf(r, i) }] : [];
      })
    : [];
  const total = slices.reduce((s, x) => s + x.value, 0);
  const explode = Math.max(0, num(read('Explode')) ?? 0) + ((selected !== null || hover !== null) && slices.length > 1 ? 5 : 0);
  const radius = (Math.min(width, height) * 0.6) / 2;
  const cx = width / 2;
  const cy = height / 2;

  const before = slices.map((_, k) => slices.slice(0, k).reduce((sum, x) => sum + x.value, 0));
  const drawn = slices.map((s, k) => {
    const start = PIE_START + (total ? (2 * Math.PI * before[k]!) / total : 0);
    const end = start + (total ? (2 * Math.PI * s.value) / total : 0);
    return { ...s, k, start, end, mid: (start + end) / 2 };
  });

  const hit = (e: MouseEvent<HTMLDivElement>): number | null => {
    const r = e.currentTarget.getBoundingClientRect();
    const scale = r.width / e.currentTarget.offsetWidth || 1;
    const x = (e.clientX - r.left) / scale - cx;
    const y = (e.clientY - r.top) / scale - cy;
    const d = Math.hypot(x, y);
    if (d >= radius + explode || d <= explode) return null;
    const theta = (Math.atan2(y, x) + 2 * Math.PI) % (2 * Math.PI);
    const found = drawn.find((s) => {
      const a = s.start % (2 * Math.PI);
      const b = s.end % (2 * Math.PI);
      return a < b ? theta > a && theta < b : theta > a || theta < b;
    });
    return found ? found.k : null;
  };

  return (
    <div id={id} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box' }} tabIndex={tabIndex(read)} {...nameProps(read)}>
      <div style={{ ...font, width: '100%', height: '100%' }}>
        <div
          aria-hidden="true"
          style={{ position: 'relative', width, height }}
          onMouseMove={(e) => edit && setHover(hit(e))}
          onMouseLeave={() => setHover(null)}
          onClick={(e) => {
            if (!edit || slices.length === 0) return;
            const k = hit(e);
            if (k === null) {
              if (selected !== null) client.chart(id, -1, 0);
              setSelected(null);
              return;
            }
            setSelected(k);
            client.chart(id, drawn[k]!.item, 0);
          }}
        >
          <svg style={{ position: 'absolute', left: 0, top: 0 }} width={width} height={height}>
            {drawn.map((s) => {
              const ex = Math.cos(s.mid) * explode;
              const ey = Math.sin(s.mid) * explode;
              const base = colors[s.k % colors.length]!;
              const color = s.k === selected || s.k === hover ? fade(base, 0.3) : base;
              return (
                <path
                  key={s.k}
                  d={slicePath(cx + ex, cy + ey, radius, s.start, s.end)}
                  fill={css(color, alpha)}
                  stroke={border ?? css(color, alpha)}
                  strokeWidth={Math.max(1, thickness)}
                />
              );
            })}
            {selected !== null && drawn[selected] && (() => {
              const s = drawn[selected]!;
              return (
                <path
                  d={slicePath(cx + Math.cos(s.mid) * explode, cy + Math.sin(s.mid) * explode, radius, s.start, s.end)}
                  fill="none"
                  stroke={css(fade(colors[s.k % colors.length]!, -0.5))}
                  pointerEvents="none"
                />
              );
            })()}
          </svg>
          {showLabels &&
            drawn.map((s) => {
              const full = s.k === selected || s.k === hover;
              if (!full && !(total / s.value < 15)) return null;
              const text = full ? s.label : cut(s.label, 15);
              const coeff = (explode + radius + 4) * (outside ? 1 : 0.5);
              const dx = Math.cos(s.mid) * coeff;
              const dy = Math.sin(s.mid) * coeff;
              const style: CSSProperties = { position: 'absolute' };
              if (dy > 0) style.top = height / 2 + dy;
              else style.bottom = height / 2 - dy;
              if (dx < 0) style.right = width / 2 - dx;
              else style.left = width / 2 + dx;
              return <div key={s.k} style={style}>{text}</div>;
            })}
        </div>
        {displayMode(read) !== 'View' && (
          <div style={visuallyHidden}>
            {all.map((r, i) => (
              <button
                key={i}
                type="button"
                tabIndex={-1}
                disabled={!edit}
                aria-label={ariaValue(labelOf(r, i), column(r, 'Series'))}
                onClick={() => {
                  if (!edit) return;
                  const k = drawn.findIndex((s) => s.item === i);
                  setSelected(k < 0 ? null : k);
                  client.chart(id, i, 0);
                }}
              >
                {tr`Sélectionner ${labelOf(r, i)}`}
              </button>
            ))}
          </div>
        )}
        <DataTable
          caption={tr`Données du graphique en secteurs`}
          head={['', '']}
          rows={all.map((r, i) => [labelOf(r, i), String(column(r, 'Series') ?? '')])}
        />
      </div>
    </div>
  );
}

// ---- Légende ----

/** Une pastille et un libellé par ligne (100 au plus), en lignes qui passent à la ligne, de même largeur (la plus large). */
export function LegendView({ id, read, box }: ViewProps): ReactElement {
  const list = useRef<HTMLUListElement>(null);
  const labels = rowsOf(read('Items')).slice(0, 100).map((r) => String(column(r, 'Value') ?? ''));
  const colors = itemColors(read('ItemColorSet'), 100);
  const [itemWidth, setItemWidth] = useState<number | undefined>(undefined);
  const key = labels.join('\u0000') + String(read('Size')) + String(read('Font'));
  useLayoutEffect(() => {
    const lis = Array.from(list.current?.querySelectorAll('li') ?? []);
    lis.forEach((li) => (li.style.width = 'auto'));
    const max = Math.max(0, ...lis.map((li) => li.scrollWidth));
    lis.forEach((li) => (li.style.width = ''));
    setItemWidth(max || undefined);
  }, [key]);
  const disabled = displayMode(read) === 'Disabled';
  return (
    <div id={id} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box' }} {...nameProps(read)}>
      <div
        aria-hidden="true"
        style={{
          width: '100%',
          height: '100%',
          overflow: 'auto',
          fontFamily: withFallback(word(read('Font'))),
          fontSize: `${num(read('Size')) ?? 18}pt`,
          fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''] ?? '400',
          fontStyle: bool(read('Italic')) ? 'italic' : 'normal',
          color: cssColor(read(disabled ? 'DisabledColor' : 'Color')),
          background: disabled ? cssColor(read('DisabledFill')) : undefined,
        }}
      >
        <ul ref={list} style={{ margin: 0, padding: 0, listStyle: 'none', display: 'flex', flexFlow: 'wrap' }}>
          {labels.map((label, i) => (
            <li key={i} style={{ display: 'block', margin: 0, padding: '0 5px', whiteSpace: 'nowrap', lineHeight: 1.6, width: itemWidth }}>
              <svg viewBox="0 0 48 48" aria-hidden="true" focusable="false" style={{ display: 'inline-block', width: '1.5em', height: '1.5em', verticalAlign: 'middle' }}>
                <circle cx={24} cy={24} r={20} fill={css(colors[i]!)} />
              </svg>
              {' '}
              <span style={{ verticalAlign: 'middle', minHeight: 10, minWidth: 20 }}>{label}</span>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
