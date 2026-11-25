import { createContext, memo, useCallback, useContext, useLayoutEffect, useMemo, useRef, useState, type CSSProperties, type MouseEvent, type PointerEvent, type ReactNode } from 'react';
import { tokens } from '@fluentui/react-components';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

// Hauteurs d'en-tête et de ligne, et largeur réservée à la barre de défilement dans le corps (relevé du player)
const HEADER = 42;
const ROW = 36;
const SCROLLBAR = 15;

// DataGrid (relevé DOM) : ligne d'en-tête de 41,63 et filet bas de 1 px (42,63 en tout), texte d'en-tête en marge 8 4
const GRID_HEADER = 41.63;
const GRID_HEADING_TEXT: CSSProperties = { margin: '8px 4px', paddingRight: 4, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' };

/** Partie de la table où une colonne se rend : son en-tête, ou sa cellule dans une ligne. */
interface ColumnPart {
  header: boolean;
  /** En-tête : look porté par la table (`Heading*`, séparateur). */
  heading?: CSSProperties;
  /** DataGrid : en-tête en bloc en marge, tronqué, nommé par `title` ; colonnes `AutoWidth` qui se partagent la place restante. */
  grid?: boolean;
  /** Table OneGrid : look Fluent relevé (`OneGridView`), largeur fixe par colonne, filets horizontaux seulement. */
  oneGrid?: boolean;
}
const ColumnContext = createContext<ColumnPart | null>(null);
const BODY: ColumnPart = { header: false };
const BODY_GRID: ColumnPart = { header: false, grid: true };

/**
 * Largeurs du DataGrid, partagées par l'en-tête et le corps : celles données à la poignée (propres à l'UI) et le `Width` de
 * chaque colonne, que ses en-têtes déclarent pour la répartition des colonnes `AutoWidth`.
 */
interface Widths {
  of: Record<string, number>;
  resize: (column: string, width: number) => void;
  /** Somme des `Width` des colonnes et nombre de colonnes `AutoWidth`. */
  sum: number;
  autos: number;
  declare: (column: string, width: number, auto: boolean) => () => void;
}
const WidthContext = createContext<Widths | null>(null);

// Poignée de redimensionnement d'un en-tête du DataGrid (relevé DOM : 10 × 23,6 au bord droit, `col-resize`, sans couleur)
function ResizeHandle({ column }: { column: string }) {
  const widths = useContext(WidthContext);
  const onPointerDown = (e: PointerEvent<HTMLDivElement>) => {
    const th = e.currentTarget.parentElement;
    if (!widths || !th) return;
    e.preventDefault();
    e.stopPropagation();
    // L'écran est mis à l'échelle : un déplacement à l'écran se ramène en px d'app
    const scale = th.getBoundingClientRect().width / th.offsetWidth || 1;
    const start = { x: e.clientX, width: th.offsetWidth };
    const handle = e.currentTarget;
    handle.setPointerCapture(e.pointerId);
    const move = (m: globalThis.PointerEvent) => widths.resize(column, Math.max(20, start.width + (m.clientX - start.x) / scale));
    const up = () => {
      handle.removeEventListener('pointermove', move);
      handle.removeEventListener('pointerup', up);
    };
    handle.addEventListener('pointermove', move);
    handle.addEventListener('pointerup', up);
  };
  return (
    <div
      className="dyn-gridResizeHandle"
      style={{ position: 'absolute', right: 0, top: '50%', transform: 'translateY(-50%)', width: 10, height: 23.6, cursor: 'col-resize' }}
      onPointerDown={onPointerDown}
      onClick={(e) => e.stopPropagation()}
    />
  );
}

const pt = (v: unknown) => (typeof v === 'number' ? `${v}pt` : undefined);

// Largeurs fixées par les cellules ; la dernière colonne prend le reste (`index.css`, `.pp-datatable`)
const TABLE: CSSProperties = { borderCollapse: 'collapse', tableLayout: 'fixed', width: '100%', position: 'relative' };

/**
 * Table de données classique (relevé du player « DataTable ») : en-tête sur `HeadingFill` en `HeadingColor`, séparé par un
 * filet de 1 px entre colonnes ; lignes sans fond, la sélectionnée sur `SelectedFill`, la survolée sur `HoverFill`. La
 * première ligne est sélectionnée au chargement (moteur), un clic sélectionne la sienne. Comme au player : l'en-tête est une
 * `<table role="grid">` à part, pleine largeur, dont la ligne est seule en `role="row"` ; le corps défile dessous, 15 px plus
 * étroit (barre de défilement). Dans les deux, les colonnes ont leur `Width` sauf la dernière, qui prend le reste (DataTable : sauf une colonne `AutoWidth`, qui le prend). Sélection
 * sans `aria-selected`, le clavier ne déplace rien. Toutes les lignes sont dans le DOM ; le défilement part au moteur
 * (`viewport`) pour les valeurs des lignes entrées.
 */
export function DataTableView(props: ViewProps) {
  return <Table {...props} grid={false} />;
}

/**
 * Table de données classique dépréciée (`DataGrid`, relevé DOM du player) : le rendu de la `DataTable`, ses colonnes venant
 * de l'archive (moteur) ; en-tête de 42,63 fermé par un filet bas de 1 px en `SelectedFill`, texte d'en-tête en marge
 * 8 4 tronqué. Messages à 24 px, centrés (`Color`, `Font`) : sans `Items` (aucune ligne publiée) « Cette table n’est connectée
 * à aucune donnée », sans colonne « Aucun élément à afficher », sans ligne `NoDataText`.
 */
export function DataGridView(props: ViewProps) {
  const { read, rowsOf, box, children } = props;
  const message = rowsOf() === undefined ? tr`Cette table n’est connectée à aucune donnée`
    : (Array.isArray(children) ? children.length : children ? 1 : 0) === 0 ? tr`Aucun élément à afficher` : null;
  if (message === null) return <Table {...props} grid />;
  return (
    <div id={props.id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }} {...nameProps(read)}>
      <div style={{ height: GRID_HEADER + 1, background: cssColor(read('HeadingFill')) }} />
      <div style={{ padding: 1, textAlign: 'center', fontSize: 24, color: cssColor(read('Color')), fontFamily: word(read('Font')) }}>{message}</div>
    </div>
  );
}

function Table({ id, read, rowsOf, selectedOf, box, template, children, grid }: ViewProps & { grid: boolean }) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const header = grid ? GRID_HEADER + 1 : HEADER;
  const selected = selectedOf()?.[0];
  const scroller = useRef<HTMLDivElement>(null);
  const sent = useRef<{ from: number; count: number } | null>(null);
  const [resized, setResized] = useState<Record<string, number>>({});
  const [declared, setDeclared] = useState<Record<string, { width: number; auto: boolean }>>({});
  // Stable : un en-tête redéclare sa colonne quand son `Width` ou son `AutoWidth` change, pas à chaque rendu de la table
  const declare = useCallback((column: string, width: number, auto: boolean) => {
    setDeclared((d) => ({ ...d, [column]: { width, auto } }));
    return () => setDeclared(({ [column]: _, ...d }) => d);
  }, []);
  const widths = useMemo<Widths>(() => {
    const columns = Object.values(declared);
    return {
      of: resized,
      resize: (column, width) => setResized((w) => ({ ...w, [column]: width })),
      sum: columns.reduce((s, c) => s + c.width, 0),
      autos: columns.filter((c) => c.auto).length,
      declare,
    };
  }, [resized, declared, declare]);

  // Lignes au moins en partie visibles (le corps défile sous l'en-tête)
  const report = () => {
    const el = scroller.current;
    if (!el || rows.length === 0) return;
    const from = Math.min(rows.length - 1, Math.floor(el.scrollTop / ROW));
    const count = Math.min(rows.length - from, Math.ceil((el.scrollTop + el.clientHeight) / ROW) - from);
    if (count <= 0 || (sent.current?.from === from && sent.current.count === count)) return;
    sent.current = { from, count };
    client.viewport(id, from, count);
  };
  // eslint-disable-next-line react-hooks/exhaustive-deps -- `report` lit l'état de ce rendu
  useLayoutEffect(report, [rows.length, box.height]);

  const heading: CSSProperties = {
    background: cssColor(read('HeadingFill')),
    color: cssColor(read('HeadingColor')),
    fontFamily: word(read('HeadingFont')),
    fontSize: pt(read('HeadingSize')),
    fontWeight: WEIGHTS[word(read('HeadingFontWeight')) ?? ''] ?? '400',
    borderRight: `1px solid ${cssColor(read('SelectedFill')) ?? 'transparent'}`,
  };
  const body: CSSProperties = {
    color: cssColor(read('Color')),
    fontFamily: word(read('Font')),
    fontSize: pt(read('Size')),
    fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''] ?? '400',
  };
  // DataTable avec une colonne `AutoWidth` : elle prend le reste, la dernière garde son `Width`
  const tableClass = !grid && widths.autos > 0 ? 'pp-datatable pp-autowidth' : 'pp-datatable';
  const colors = {
    selected: { background: cssColor(read('SelectedFill')), color: cssColor(read('SelectedColor')) },
    hover: { background: cssColor(read('HoverFill')), color: cssColor(read('HoverColor')) },
  };

  return (
    <WidthContext.Provider value={widths}>
    <div id={id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }} {...nameProps(read)}>
      <table role="grid" className={tableClass} style={{ ...TABLE, ...body, background: heading.background }}>
        <thead>
          <tr role="row" style={{ height: grid ? GRID_HEADER : HEADER }}>
            <ColumnContext.Provider value={{ header: true, heading: grid ? { ...heading, borderBottom: `1px solid ${cssColor(read('SelectedFill')) ?? 'transparent'}` } : heading, grid }}>
              {children}
            </ColumnContext.Provider>
          </tr>
        </thead>
      </table>
      <div ref={scroller} tabIndex={-1} onScroll={report} style={{ position: 'absolute', inset: 0, top: header, overflow: 'auto', outline: 'none' }}>
        <table className={tableClass} style={{ ...TABLE, ...body, width: `calc(100% - ${SCROLLBAR}px)` }}>
          <tbody>
            <ColumnContext.Provider value={grid ? BODY_GRID : BODY}>
              {rows.map((row) => (
                <DataTableRow key={row} table={id} row={row} selected={row === selected} colors={colors} template={template} />
              ))}
            </ColumnContext.Provider>
          </tbody>
        </table>
        {/* Sans item : le message sous l'en-tête, 14 px quel que soit `Size` (DataGrid : 24 px) */}
        {rows.length === 0 && <div style={{ padding: 1, textAlign: 'center', fontSize: grid ? 24 : 14, color: body.color, fontFamily: body.fontFamily }}>{textOf(read('NoDataText'))}</div>}
      </div>
    </div>
    </WidthContext.Provider>
  );
}

// ─── Table OneGrid (FluentV9, PowerAppsOneGrid) ─────────────────────────────────

const ONE_GRID_ROW = 42;
const ONE_GRID_COLUMN = 89;
const ONE_GRID_STATE = 20;
const ONE_GRID_FOOTER = 46;
const ONE_GRID_HEADER: ColumnPart = { header: true, oneGrid: true };
const ONE_GRID_BODY: ColumnPart = { header: false, oneGrid: true };

/**
 * Table OneGrid avec source (relevé du player : grille ag-grid sous `div.pcf-grid`) : en-tête et lignes de 42, colonne d'état
 * de ligne de 20 en tête, sans libellé ni filet ; colonnes de largeur fixe (`DataTableColumnView`), filets horizontaux
 * seulement. Ligne survolée sur #F5F5F5 (cellule survolée assombrie de 10 %), un clic choisit la ligne (`pick`) :
 * `aria-selected`, fond #EBF3FC, la cellule cliquée encadrée de 2 px noirs (focus). Le corps défile en vertical sous
 * l'en-tête ; pied (`ShowFooter`) de 46 : « Nb de lignes : n » en 14/400 #424242, n le total de la source. Sans ligne :
 * `NoDataText`.
 */
export function OneGridView({ id, read, rowsOf, selectedOf, textsOf, box, template, children }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  // total publié par le moteur (CountRows de la source, pas seulement les lignes chargées)
  const total = textsOf()?.[0] ?? String(rows.length);
  const selected = selectedOf()?.[0];
  const header = word(read('ShowColumnHeaders')) !== 'no';
  const footer = word(read('ShowFooter')) !== 'no';
  const font: CSSProperties = { fontSize: 14, lineHeight: '20px', color: tokens.colorNeutralForeground1, background: tokens.colorNeutralBackground1 };
  const table: CSSProperties = { borderCollapse: 'collapse', tableLayout: 'fixed', width: 'max-content' };
  const state = <td aria-hidden style={{ width: ONE_GRID_STATE, padding: 0 }} />;
  return (
    <div id={id} className="pp-onegrid" style={{ ...box, ...font, overflow: 'hidden', display: 'flex', flexDirection: 'column' }} {...nameProps(read)}>
      {header && (
        <table role="grid" style={table}>
          <thead>
            <tr role="row" style={{ height: ONE_GRID_ROW }}>
              <th aria-hidden style={{ width: ONE_GRID_STATE, padding: 0 }} />
              <ColumnContext.Provider value={ONE_GRID_HEADER}>{children}</ColumnContext.Provider>
            </tr>
          </thead>
        </table>
      )}
      <div style={{ flex: '1 1 0', minHeight: 0, overflowX: 'hidden', overflowY: 'auto' }}>
        <table style={table}>
          <tbody>
            <ColumnContext.Provider value={ONE_GRID_BODY}>
              {rows.map((row) => (
                <OneGridRow key={row} row={row} selected={row === selected} state={state} template={template} pick={() => client.pick(id, [row])} />
              ))}
            </ColumnContext.Provider>
          </tbody>
        </table>
        {rows.length === 0 && <div style={{ padding: 12, textAlign: 'center' }}>{textOf(read('NoDataText'))}</div>}
      </div>
      {footer && (
        <div style={{ height: ONE_GRID_FOOTER, flex: 'none', display: 'flex', alignItems: 'center', padding: '0 12px', color: tokens.colorNeutralForeground2 }}>
          {tr`Nb de lignes : ${total}`}
        </div>
      )}
    </div>
  );
}

const OneGridRow = memo(function OneGridRow({ row, selected, state, template, pick }: { row: string; selected: boolean; state: ReactNode; template?: (row: string) => ReactNode; pick: () => void }) {
  const [hover, setHover] = useState(false);
  const background = selected ? '#EBF3FC' : hover ? tokens.colorNeutralBackground1Hover : undefined;
  return (
    <tr
      aria-selected={selected}
      style={{ height: ONE_GRID_ROW, background }}
      onClick={pick}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
    >
      {state}
      {template?.(row)}
    </tr>
  );
});

interface RowProps {
  table: string;
  row: string;
  selected: boolean;
  colors: { selected: CSSProperties; hover: CSSProperties };
  template?: (row: string) => ReactNode;
}

// Une ligne : ses cellules (les colonnes rendues dans la ligne). Clic : sélection de la ligne
const DataTableRow = memo(function DataTableRow({ table, row, selected, colors, template }: RowProps) {
  const { client } = useRuntime();
  const [hover, setHover] = useState(false);
  const look = selected ? colors.selected : hover ? colors.hover : undefined;
  return (
    <tr
      style={{ height: ROW, ...look }}
      onClick={() => client.select(`${table}#${row}`)}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
    >
      {template?.(row)}
    </tr>
  );
});

/**
 * Colonne d'une table de données : son en-tête (`FieldDisplayName`), ou sa cellule (`Text` de la ligne), à `Width`. Le
 * `Visible` faux d'une colonne la retire de l'en-tête et des lignes (`ControlNode`).
 */
export function DataTableColumnView({ id, name, read }: ViewProps) {
  const { client } = useRuntime();
  const part = useContext(ColumnContext);
  const widths = useContext(WidthContext);
  const resized = widths?.of[name];
  const width = num(read('Width'));
  // DataGrid : une colonne `AutoWidth` vaut son `Width` plus une part égale de la place que laisse la somme des `Width`
  // (`_distributeTableWidth` du player, colonnes de même poids : texte) ; le corps, 15 px plus étroit, partage la même place
  const auto = bool(read('AutoWidth')) === true;
  const declare = part?.header ? widths?.declare : undefined;
  useLayoutEffect(() => declare?.(name, width ?? 0, auto), [declare, name, width, auto]);
  if (part?.oneGrid) {
    // OneGrid (relevé) : colonnes de 89 (90 la première ; règle de largeur non relevée), filet bas #E0E0E0 ; en-tête 14/600
    // à 12 du bord, cellule 14/400 en marge 0 10, centrée verticalement ; texte tronqué
    const style: CSSProperties = {
      width: ONE_GRID_COLUMN, boxSizing: 'border-box', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap',
      textAlign: 'left', verticalAlign: 'middle', borderBottom: `1px solid ${tokens.colorNeutralStroke2}`,
    };
    return part.header
      ? <th id={id} style={{ ...style, padding: '0 0 0 12px', fontWeight: 600 }} {...nameProps(read)}>{textOf(read('FieldDisplayName'))}</th>
      : <td id={id} tabIndex={-1} style={{ ...style, padding: '0 10px', outline: 'none' }} {...nameProps(read)}>{textOf(read('Text'))}</td>;
  }
  const room = `100% + ${part?.header ? 0 : SCROLLBAR}px - ${widths?.sum ?? 0}px`;
  // DataTable : une colonne `AutoWidth` n'a pas de largeur, elle prend la place restante (relevé : a 394, b et c 100 sur 600)
  const share = auto && !part?.grid ? undefined : auto && widths?.autos ? `calc(${width ?? 0}px + round(down, (${room}) / ${widths.autos}, 1px))` : width;
  const cell: CSSProperties = { width: resized ?? share, padding: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', textAlign: 'left', verticalAlign: 'middle' };
  if (part?.header) {
    const title = textOf(read('FieldDisplayName'));
    return (
      <th id={id} style={{ ...cell, ...part.heading, position: part.grid ? 'relative' : undefined }} {...nameProps(read)}>
        {part.grid ? <div title={title} style={GRID_HEADING_TEXT}>{title}</div> : title}
        {part.grid && <ResizeHandle column={name} />}
      </th>
    );
  }
  // Texte centré verticalement (interligne de 32 px), marge de 4 px de chaque côté ; lien : couleur du thème, tronqué par « … »
  const link = bool(read('IsHyperlink')) === true;
  const text: CSSProperties = { margin: '0 4px', lineHeight: '32px', overflow: 'hidden', textOverflow: 'ellipsis' };
  // Un clic sur un lien joue l'`OnSelect` de la colonne et sélectionne la ligne (la cible porte la ligne), sans autre effet
  const select = (e: MouseEvent) => {
    e.stopPropagation();
    client.select(id);
  };
  return (
    <td id={id} style={cell} {...nameProps(read)}>
      <div style={link ? { ...text, color: 'var(--colorBrandForegroundLink)', cursor: 'pointer' } : text} onClick={link ? select : undefined}>
        {textOf(read('Text'))}
      </div>
    </td>
  );
}
