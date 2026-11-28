import { Children, createContext, isValidElement, memo, useCallback, useContext, useLayoutEffect, useState, type CSSProperties, type MouseEvent, type ReactNode } from 'react';
import { Button, Dialog, DialogActions, DialogBody, DialogContent, DialogSurface, DialogTitle, Field, Menu, MenuDivider, MenuItem, MenuList, MenuPopover, MenuTrigger, SpinButton, tokens } from '@fluentui/react-components';
import { fromIso } from '../../date';
import { nameProps } from '../../a11y';
import { locale, tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { cssColor, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

// Géométrie relevée : grille à 20 du bord gauche, large de W − 52 (barre de défilement de 12 comprise) ; colonnes dans
// W − 64 moins la colonne d'état (20, 44 en sélection multiple)
const MARGIN = 20;
const SCROLLBAR = 12;
const STATE = 20;
const STATE_MULTI = 44;
const MIN_COLUMN = 40;
const SELECTED = '#EBF3FC';
const SELECTED_HOVER = '#CFE4FA';
const RANGE_EDGE = '#0F6CBD';

/** Largeur initiale d'une colonne par `FieldType` (code du player) : 144 pour les types courts, 250 sinon. */
const initialWidth = (type: string) => (/^[lD$nb]$/.test(type) || type.startsWith('*[') ? 144 : 250);

/**
 * `sizeColumnsToFit` d'ag-grid (relevé) : largeurs initiales mises à l'échelle de la place, de la dernière à la deuxième
 * arrondies, la première prend le reste ; 40 au moins.
 */
export function fitColumns(types: string[], room: number): number[] {
  const initial = types.map(initialWidth);
  const factor = room / initial.reduce((s, w) => s + w, 0);
  const widths = initial.map((w) => Math.max(MIN_COLUMN, Math.round(w * factor)));
  if (widths.length > 0) widths[0] = Math.max(MIN_COLUMN, room - widths.slice(1).reduce((s, w) => s + w, 0));
  return widths;
}

/** Texte d'une cellule selon son `FieldType` (le moteur publie dates en ISO local, nombres en invariant). */
export function cellText(type: string, text: string, lang = locale()): string {
  if (text === '') return text;
  if (type === 'D' || type === 'd') {
    const date = fromIso(text);
    const time = /T(\d{2}):(\d{2})/.exec(text);
    if (!date) return text;
    if (type === 'd' && time) date.setHours(Number(time[1]), Number(time[2]));
    return new Intl.DateTimeFormat(lang, { day: '2-digit', month: '2-digit', year: 'numeric', ...(type === 'd' ? { hour: '2-digit', minute: '2-digit' } : {}) }).format(date);
  }
  if (type === '$' || type === 'n') {
    const n = Number(text);
    if (Number.isNaN(n)) return text;
    // Devise de la locale : euro en français, dollar en anglais
    return type === '$' ? n.toLocaleString(lang, { style: 'currency', currency: lang.startsWith('fr') ? 'EUR' : 'USD' }) : n.toLocaleString(lang);
  }
  return text;
}

interface Sort {
  column: string;
  descending: boolean;
}

interface Cell {
  row: number;
  column: number;
}

/** Ce que la Table partage avec ses colonnes (`OneGridColumnView`). */
interface OneGrid {
  header: boolean;
  widths: Record<string, number>;
  /** Position d'une colonne dans l'ordre affiché, -1 si absente. */
  columnIndex: (name: string) => number;
  rowIndex: (row: string) => number;
  declare: (name: string, type: string) => () => void;
  sortable: boolean;
  sort: Sort | null;
  onSort: (column: string, descending: boolean) => void;
  range: { from: Cell; to: Cell } | null;
  /** Largeur donnée par « Largeur de colonne » ; les autres colonnes gardent la leur. */
  onWidth: (column: string, width: number) => void;
  onCell: (row: string, column: string, shift: boolean) => void;
}
export const OneGridContext = createContext<OneGrid | null>(null);

/**
 * Table OneGrid avec source (relevé du player : grille ag-grid sous `div.pcf-grid`). Grille à 20 du bord gauche ; colonne
 * d'état de 20 (44 avec `EnableMultipleSelection`, case par ligne, sans case « tout ») ; colonnes ajustées à la place
 * (`fitColumns`), filets horizontaux seulement. Ligne de 3 × `FontSize`, en-tête de 42 (3 × `HeaderFontSize` + 1 quand
 * elle est donnée), polices en px. Survol #F5F5F5 (cellule assombrie de 10 %) ; ligne sélectionnée #EBF3FC, survolée
 * #CFE4FA. Un clic de cellule remplace la sélection par sa ligne et encadre la cellule de 2 px noirs ; une case ajoute ou
 * retire sa ligne (`pick` avec l'ensemble). `EnableRangeSelection` : Maj+clic étend une plage depuis la cellule active
 * (fond #EBF3FC, bord 1 px #0F6CBD) et sélectionne la ligne cliquée. `EnableSorting` : l'en-tête ouvre le menu de tri.
 * Pied (`ShowFooter`) : « Nb de lignes : n » (total de la source), « Sélectionnés : n » en multiple. Sans ligne : `NoDataText`.
 */
export function OneGridView({ id, read, rowsOf, selectedOf, textsOf, box, template, children }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const selected = selectedOf() ?? NO_ROWS;
  // total publié par le moteur (CountRows de la source, pas seulement les lignes chargées)
  const total = textsOf()?.[0] ?? String(rows.length);
  const showHeader = word(read('ShowColumnHeaders')) !== 'no';
  const footer = word(read('ShowFooter')) !== 'no';
  const multiple = word(read('EnableMultipleSelection')) === 'yes';
  const ranges = word(read('EnableRangeSelection')) !== 'no';
  const sortable = word(read('EnableSorting')) !== 'no';
  const [types, setTypes] = useState<Record<string, string>>({});
  const [sort, setSort] = useState<Sort | null>(null);
  const [active, setActive] = useState<Cell | null>(null);
  const [range, setRange] = useState<{ from: Cell; to: Cell } | null>(null);

  // Colonnes affichées dans l'ordre des enfants ; chacune déclare son FieldType
  const declare = useCallback((name: string, type: string) => {
    setTypes((t) => (t[name] === type ? t : { ...t, [name]: type }));
    return () => setTypes(({ [name]: _, ...t }) => t);
  }, []);
  const order = Children.toArray(children).flatMap((c) => (isValidElement(c) && c.key !== null ? [String(c.key).replace(/^\.\$/, '')] : [])).filter((n) => n in types);
  const state = multiple ? STATE_MULTI : STATE;
  const width = typeof box.width === 'number' ? box.width : 0;
  const fitted = fitColumns(order.map((n) => types[n] ?? 's'), width - 64 - state);
  const [chosen, setChosen] = useState<Record<string, number>>({});
  const widths = Object.fromEntries(order.map((n, i) => [n, chosen[n] ?? fitted[i] ?? 0]));
  const onWidth = (column: string, w: number) => setChosen((c) => ({ ...c, [column]: w }));
  const rowIndex = (row: string) => rows.indexOf(row);
  const columnIndex = (name: string) => order.indexOf(name);

  const fontSize = num(read('FontSize')) || 14;
  const headerSize = num(read('HeaderFontSize')) || 14;
  const font: CSSProperties = {
    fontFamily: word(read('Font')) || undefined,
    fontSize,
    lineHeight: 1.4,
    color: cssColor(read('FontColor')) ?? tokens.colorNeutralForeground1,
    fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''] ?? 400,
  };
  const headerFont: CSSProperties = {
    fontFamily: word(read('HeaderFont')) || undefined,
    fontSize: headerSize,
    lineHeight: 1.4,
    color: cssColor(read('HeaderFontColor')) ?? tokens.colorNeutralForeground1,
    fontWeight: WEIGHTS[word(read('HeaderFontWeight')) ?? ''] ?? 600,
  };
  const rowHeight = 3 * fontSize;
  const headerHeight = num(read('HeaderFontSize')) ? 3 * headerSize + 1 : 42;

  const onSort = (column: string, descending: boolean) => {
    setSort({ column, descending });
    client.sort(id, column, descending);
  };
  // Clic de cellule : la cellule devient active et sa ligne la sélection ; Maj+clic : plage depuis la cellule active
  const onCell = (row: string, column: string, shift: boolean) => {
    const cell = { row: rowIndex(row), column: columnIndex(column) };
    if (shift && ranges && active) setRange({ from: active, to: cell });
    else {
      setActive(cell);
      setRange(null);
    }
    client.pick(id, [row]);
  };
  const toggle = (row: string) => client.pick(id, selected.includes(row) ? selected.filter((r) => r !== row) : [...selected, row]);

  const grid: Omit<OneGrid, 'header'> = { widths, columnIndex, rowIndex, declare, sortable, sort, onSort, range, onWidth, onCell };
  const table: CSSProperties = { borderCollapse: 'collapse', tableLayout: 'fixed', width: 'max-content' };
  const stateCell = <td aria-hidden style={{ width: state, padding: 0 }} />;
  return (
    <div id={id} className="pp-onegrid" style={{ ...box, background: tokens.colorNeutralBackground1, overflow: 'hidden', display: 'flex', flexDirection: 'column' }} {...nameProps(read)}>
      <div style={{ flex: '1 1 0', minHeight: 0, display: 'flex', flexDirection: 'column', marginLeft: MARGIN, width: width - 52 }}>
        {showHeader && (
          <table role="grid" aria-multiselectable={multiple || undefined} style={{ ...table, ...headerFont }}>
            <thead>
              <tr role="row" style={{ height: headerHeight }}>
                <th aria-hidden style={{ width: state, padding: 0 }} />
                <OneGridContext.Provider value={{ ...grid, header: true }}>{children}</OneGridContext.Provider>
              </tr>
            </thead>
          </table>
        )}
        <div style={{ flex: '1 1 0', minHeight: 0, overflowX: 'hidden', overflowY: 'auto', paddingRight: SCROLLBAR }}>
          <table style={{ ...table, ...font }}>
            <tbody>
              <OneGridContext.Provider value={{ ...grid, header: false }}>
                {rows.map((row) => (
                  <OneGridRow
                    key={row}
                    row={row}
                    height={rowHeight}
                    selected={selected.includes(row)}
                    state={multiple ? <CheckCell checked={selected.includes(row)} width={state} onToggle={() => toggle(row)} /> : stateCell}
                    template={template}
                  />
                ))}
              </OneGridContext.Provider>
            </tbody>
          </table>
          {rows.length === 0 && <div style={{ padding: 12, textAlign: 'center', ...font }}>{textOf(read('NoDataText'))}</div>}
        </div>
      </div>
      {/* Pied : interligne + 25 (45 à 14 px), texte à 20 du bord */}
      {footer && (
        <div style={{ ...font, color: cssColor(read('FontColor')) ?? tokens.colorNeutralForeground2, height: Math.round(fontSize * 1.4 + 25), flex: 'none', display: 'flex', alignItems: 'center', gap: 20, padding: `0 ${MARGIN}px` }}>
          <span>{tr`Nb de lignes : ${total}`}</span>
          {multiple && <span>{tr`Sélectionnés : ${selected.length}`}</span>}
        </div>
      )}
    </div>
  );
}

const OneGridRow = memo(function OneGridRow({ row, height, selected, state, template }: { row: string; height: number; selected: boolean; state: ReactNode; template?: (row: string) => ReactNode }) {
  const [hover, setHover] = useState(false);
  const background = selected ? (hover ? SELECTED_HOVER : SELECTED) : hover ? tokens.colorNeutralBackground1Hover : undefined;
  return (
    <tr aria-selected={selected} style={{ height, background }} onMouseEnter={() => setHover(true)} onMouseLeave={() => setHover(false)}>
      {state}
      {template?.(row)}
    </tr>
  );
});

// Case d'une ligne (relevé) : 16 × 16 à (15, 13), bord 1 px #616161, rayon 2 ; cochée sur la couleur de marque, coche blanche
function CheckCell({ checked, width, onToggle }: { checked: boolean; width: number; onToggle: () => void }) {
  return (
    <td style={{ width, padding: '0 0 0 15px' }}>
      <span
        role="checkbox"
        aria-checked={checked}
        aria-label={tr`Sélectionner la ligne`}
        tabIndex={-1}
        onClick={onToggle}
        style={{
          display: 'flex', alignItems: 'center', justifyContent: 'center', width: 16, height: 16, boxSizing: 'border-box', borderRadius: 2, cursor: 'pointer',
          border: `1px solid ${checked ? tokens.colorBrandBackground : '#616161'}`, background: checked ? tokens.colorBrandBackground : undefined,
        }}
      >
        {checked && (
          <svg width="12" height="12" viewBox="0 0 12 12" aria-hidden>
            <path d="M9.76 3.2a.5.5 0 0 1 .04.7l-4.5 5a.5.5 0 0 1-.72.02l-2.5-2.5a.5.5 0 1 1 .7-.7l2.13 2.12 4.15-4.6a.5.5 0 0 1 .7-.04Z" fill="#fff" />
          </svg>
        )}
      </span>
    </td>
  );
}

const ARROW_DOWN = 'M8 2.5a.5.5 0 0 0-1 0v9.8L4.35 9.65a.5.5 0 0 0-.7.7l3.5 3.5a.5.5 0 0 0 .7 0l3.5-3.5a.5.5 0 0 0-.7-.7L8 12.3V2.5Z';
const ARROW_UP = 'M8 13.5a.5.5 0 0 1-1 0V3.7L4.35 6.35a.5.5 0 1 1-.7-.7l3.5-3.5a.5.5 0 0 1 .7 0l3.5 3.5a.5.5 0 0 1-.7.7L8 3.7v9.8Z';
const Icon = ({ path, size = 16 }: { path: string; size?: number }) => (
  <svg width={size} height={size} viewBox="0 0 16 16" aria-hidden style={{ flex: 'none' }}>
    <path d={path} fill="currentColor" />
  </svg>
);

// Libellés du menu de tri par FieldType (code du player) : date, nombre ou devise, sinon texte
function sortLabels(type: string): [string, string] {
  if (type === 'D' || type === 'd') return [tr`Du plus ancien au plus récent`, tr`Du plus récent au plus ancien`];
  if (type === '$' || type === 'n') return [tr`Du plus petit au plus grand`, tr`Du plus grand au plus petit`];
  return [tr`A à Z`, tr`Z à A`];
}

/**
 * Colonne d'une Table OneGrid (TableDataField) : en-tête `FieldDisplayName` à 12 du bord, cellule `Text` mise en forme par
 * `FieldType` (`cellText` ; option en étiquette 4 8, nombre et devise à droite) à 12 du bord ; filet bas #E0E0E0, texte
 * tronqué. En-tête triable : menu Fluent (deux ordres, « Filtrer par » désactivé ; multi-choix sans tri ; « Largeur de
 * colonne »), flèche du sens et `aria-sort` sur la colonne triée.
 */
export function OneGridColumnView({ id, name, read }: ViewProps) {
  const grid = useContext(OneGridContext)!;
  const type = word(read('FieldType')) ?? 's';
  const { declare } = grid;
  useLayoutEffect(() => declare(name, type), [declare, name, type]);
  const [resizing, setResizing] = useState(false);
  const right = type === '$' || type === 'n';
  const style: CSSProperties = {
    width: grid.widths[name], boxSizing: 'border-box', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap',
    textAlign: right ? 'right' : 'left', verticalAlign: 'middle', borderBottom: `1px solid ${tokens.colorNeutralStroke2}`, padding: '0 12px',
  };
  if (grid.header) {
    const title = textOf(read('FieldDisplayName'));
    const sorted = grid.sort?.column === name ? grid.sort : null;
    const sort = sorted ? (sorted.descending ? 'descending' : 'ascending') : undefined;
    if (!grid.sortable) return <th id={id} style={{ ...style, textAlign: 'left' }} {...nameProps(read)}>{title}</th>;
    const [ascending, descending] = sortLabels(type);
    const multi = type.startsWith('*[');
    const item: CSSProperties = { height: 36, fontSize: 12, color: '#323130' };
    return (
      <th id={id} aria-sort={sort} style={{ ...style, textAlign: 'left' }} {...nameProps(read)}>
        <Menu positioning="below-start">
          <MenuTrigger disableButtonEnhancement>
            <div role="button" tabIndex={-1} style={{ display: 'flex', alignItems: 'center', gap: 4, cursor: 'pointer' }}>
              <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{title}</span>
              {sorted && <Icon path={sorted.descending ? ARROW_DOWN : ARROW_UP} size={12} />}
              <svg width="8" height="8" viewBox="0 0 8 8" aria-hidden style={{ flex: 'none', color: '#616161' }}>
                <path d="M1 2.5 4 5.5 7 2.5" stroke="currentColor" fill="none" />
              </svg>
            </div>
          </MenuTrigger>
          <MenuPopover>
            <MenuList>
              <MenuItem style={item} icon={<Icon path={ARROW_UP} />} disabled={multi} onClick={() => grid.onSort(name, false)}>{ascending}</MenuItem>
              <MenuItem style={item} icon={<Icon path={ARROW_DOWN} />} disabled={multi} onClick={() => grid.onSort(name, true)}>{descending}</MenuItem>
              <MenuDivider />
              <MenuItem style={item} disabled>{tr`Filtrer par`}</MenuItem>
              <MenuDivider />
              <MenuItem style={item} onClick={() => setResizing(true)}>{tr`Largeur de colonne`}</MenuItem>
            </MenuList>
          </MenuPopover>
        </Menu>
        {resizing && <WidthDialog width={grid.widths[name] ?? 0} onClose={(w) => { setResizing(false); if (w !== undefined) grid.onWidth(name, w); }} />}
      </th>
    );
  }
  const row = id.slice(id.lastIndexOf('#') + 1);
  const text = cellText(type, textOf(read('Text')));
  return (
    <td id={id} tabIndex={-1} style={{ ...style, outline: 'none', ...rangeStyle(grid, row, name) }} onClick={(e: MouseEvent) => grid.onCell(`${row}`, name, e.shiftKey)} {...nameProps(read)}>
      {type === 'l' && text !== '' ? <span style={{ padding: '4px 8px', borderRadius: 2 }}>{text}</span> : text}
    </td>
  );
}

// Boîte « Largeur de colonne » (relevé) : « Largeur privilégiée » de 10 à 500, pas de 5 ; fermée sans valeur si annulée
function WidthDialog({ width, onClose }: { width: number; onClose: (width?: number) => void }) {
  const [value, setValue] = useState(Math.min(500, Math.max(10, width)));
  return (
    <Dialog open onOpenChange={(_, data) => !data.open && onClose()}>
      <DialogSurface style={{ maxWidth: 340 }}>
        <DialogBody>
          <DialogTitle>{tr`Largeur de colonne`}</DialogTitle>
          <DialogContent>
            <Field label={tr`Largeur privilégiée`}>
              <SpinButton
                value={value}
                min={10}
                max={500}
                step={5}
                onChange={(_, data) => {
                  const next = data.value ?? Number(data.displayValue);
                  if (Number.isFinite(next)) setValue(Math.min(500, Math.max(10, next)));
                }}
              />
            </Field>
          </DialogContent>
          <DialogActions>
            <Button appearance="primary" onClick={() => onClose(value)}>{tr`Appliquer`}</Button>
            <Button onClick={() => onClose()}>{tr`Annuler`}</Button>
          </DialogActions>
        </DialogBody>
      </DialogSurface>
    </Dialog>
  );
}

// Cellule dans la plage sélectionnée : fond #EBF3FC, bord extérieur de la plage 1 px #0F6CBD
function rangeStyle(grid: OneGrid, row: string, name: string): CSSProperties | undefined {
  if (!grid.range) return undefined;
  const { from, to } = grid.range;
  const [top, bottom] = [Math.min(from.row, to.row), Math.max(from.row, to.row)];
  const [left, right] = [Math.min(from.column, to.column), Math.max(from.column, to.column)];
  const r = grid.rowIndex(row);
  const c = grid.columnIndex(name);
  if (r < top || r > bottom || c < left || c > right) return undefined;
  const edges = [r === top && `inset 0 1px 0 ${RANGE_EDGE}`, r === bottom && `inset 0 -1px 0 ${RANGE_EDGE}`, c === left && `inset 1px 0 0 ${RANGE_EDGE}`, c === right && `inset -1px 0 0 ${RANGE_EDGE}`].filter(Boolean);
  return { background: SELECTED, boxShadow: edges.length ? edges.join(', ') : undefined };
}
