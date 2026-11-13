import { Children, createContext, memo, useContext, useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import {
  Table,
  TableBody,
  TableCell,
  TableCellLayout,
  TableHeader,
  TableHeaderCell,
  TableRow,
  TableSelectionCell,
} from '@fluentui/react-components';
import { nameProps } from '../a11y';
import { CLASSIC_ICONS } from '../icons';
import { useRuntime } from '../runtime';
import { bool, cssColor, num, word } from '../style';
import { textOf, type ViewProps } from './view';

const NO_ROWS: string[] = [];

// Hauteurs d'en-tête et de ligne de Fluent (taille moyenne) : non relevées au pixel (NOUVEAUX-RELEVES « ModernDataGrid »)
const HEADER = 44;
const ROW = 44;
// Lignes gardées dans le DOM de part et d'autre des lignes visibles
const BUFFER = 5;

interface Sort {
  column: string;
  descending: boolean;
}

/** Partie de la grille où une colonne se rend : son en-tête (tri), ou sa cellule dans une ligne. */
interface GridPart {
  header: boolean;
  sort?: Sort | null;
  sortable?: boolean;
  onSort?: (column: string) => void;
}
const GridContext = createContext<GridPart | null>(null);

/**
 * Grille moderne (relevés RELEVES-STUDIO et RELEVES-DOM « ModernDataGrid ») : Fluent `DataGrid` (`role="grid"`), une case
 * à cocher par ligne et une case « tout » (état intermédiaire) dans l'en-tête ; les colonnes s'affichent dans l'ordre inverse
 * du YAML. Rien n'est sélectionné au chargement ; une case coche sa ligne (`pick` avec toutes les lignes cochées : `Selected`
 * est la dernière), un clic d'en-tête trie (`sort`, `aria-sort`). Seules les lignes visibles et 5 de chaque côté sont
 * dans le DOM (hauteur de ligne fixe, espaceurs) ; le défilement part au moteur (`viewport`) pour les valeurs des lignes entrées.
 */
export function ModernDataGridView({ id, read, box, rowsOf, selectedOf, children, template }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const checked = selectedOf() ?? NO_ROWS;
  const [sort, setSort] = useState<Sort | null>(null);
  const scroller = useRef<HTMLDivElement>(null);
  const sent = useRef<{ from: number; count: number } | null>(null);
  // Fenêtre de défilement (px) : seules les lignes visibles et quelques voisines sont dans le DOM
  const [scroll, setScroll] = useState({ start: 0, length: typeof box.height === 'number' ? box.height : 0 });
  const showSelector = bool(read('ShowSelector')) ?? true;
  const showHeaders = bool(read('ShowHeaders')) ?? true;
  const multiple = bool(read('SelectMultiple')) ?? true;
  const header = showHeaders ? HEADER : 0;

  // Lignes au moins en partie visibles sous l'en-tête
  const from = Math.min(Math.max(rows.length - 1, 0), Math.floor(scroll.start / ROW));
  const count = Math.max(0, Math.min(rows.length - from, Math.ceil((scroll.start + scroll.length - header) / ROW) - from));
  const measure = () => {
    const el = scroller.current;
    if (el) setScroll({ start: el.scrollTop, length: el.clientHeight });
  };
  useLayoutEffect(measure, [box.height]);
  useLayoutEffect(() => {
    if (count <= 0 || rows.length === 0 || (sent.current?.from === from && sent.current.count === count)) return;
    sent.current = { from, count };
    client.viewport(id, from, count);
  }, [client, id, from, count, rows.length]);
  const first = Math.max(0, from - BUFFER);
  const last = Math.min(rows.length, from + count + BUFFER);

  // Tri d'une colonne : ascendant, puis alterné ; le moteur applique l'ordre
  const onSort = (column: string) => {
    const next = { column, descending: sort?.column === column && !sort.descending };
    setSort(next);
    client.sort(id, next.column, next.descending);
  };
  // Cases : la sélection complète, la dernière ajoutée en queue
  const toggle = (row: string) =>
    client.pick(id, !multiple ? [row] : checked.includes(row) ? checked.filter((r) => r !== row) : [...checked, row]);
  const toggleAll = () => client.pick(id, checked.length === rows.length ? [] : rows);

  const state = checked.length === 0 ? false : checked.length === rows.length ? true : 'mixed';
  const text: CSSProperties = {
    color: cssColor(read('Color')),
    fontFamily: word(read('Font')),
    fontSize: num(read('Size')),
  };
  const columns = (nodes: ReactNode) => Children.toArray(nodes).reverse();

  return (
    <div id={id} style={{ ...box, overflow: 'hidden', ...text }} {...nameProps(read)}>
      <div ref={scroller} onScroll={measure} style={{ position: 'absolute', inset: 0, overflow: 'auto' }}>
        <Table role="grid" aria-rowcount={rows.length + (showHeaders ? 1 : 0)} aria-multiselectable={multiple || undefined} style={{ minWidth: 'min-content' }}>
          {showHeaders && (
            <TableHeader style={{ position: 'sticky', top: 0, zIndex: 1, background: 'var(--colorNeutralBackground1)' }}>
              <TableRow role="row" style={{ height: HEADER }}>
                {showSelector &&
                  (multiple ? (
                    <TableSelectionCell role="gridcell" type="checkbox" checked={state} onClick={toggleAll} checkboxIndicator={{ 'aria-label': 'Sélectionner toutes les lignes' }} />
                  ) : (
                    <TableSelectionCell role="gridcell" type="radio" invisible />
                  ))}
                <GridContext.Provider value={{ header: true, sort, sortable: bool(read('Sortable')) ?? true, onSort }}>
                  {columns(children)}
                </GridContext.Provider>
              </TableRow>
            </TableHeader>
          )}
          <TableBody>
            <GridContext.Provider value={{ header: false }}>
              {first > 0 && <Spacer height={first * ROW} />}
              {rows.slice(first, last).map((row, i) => (
                <GridRow key={row} row={row} index={first + i + 1 + (showHeaders ? 1 : 0)} checked={checked.includes(row)} selector={showSelector} multiple={multiple} onToggle={toggle} template={template} columns={columns} />
              ))}
              {last < rows.length && <Spacer height={(rows.length - last) * ROW} />}
            </GridContext.Provider>
          </TableBody>
        </Table>
      </div>
    </div>
  );
}

interface RowProps {
  row: string;
  /** Position dans la grille (`aria-rowindex`, 1 = en-tête quand il y en a un). */
  index: number;
  checked: boolean;
  selector: boolean;
  multiple: boolean;
  onToggle: (row: string) => void;
  template?: (row: string) => ReactNode;
  columns: (nodes: ReactNode) => ReactNode[];
}

const GridRow = memo(function GridRow({ row, index, checked, selector, multiple, onToggle, template, columns }: RowProps) {
  return (
    <TableRow role="row" aria-rowindex={index} aria-selected={checked} appearance={checked ? 'brand' : 'none'} style={{ height: ROW }}>
      {selector && <TableSelectionCell role="gridcell" type={multiple ? 'checkbox' : 'radio'} checked={checked} onClick={() => onToggle(row)} />}
      {template && columns(template(row))}
    </TableRow>
  );
});

/**
 * Colonne d'une grille : son en-tête (`FieldDisplayName`, triable au clic), ou sa cellule (`Text`, ou `Value` d'une colonne
 * numérique, avec son `Icon` s'il y en a un) à `Width`. Le `Visible` faux la retire de l'en-tête et des lignes.
 */
export function ModernDataGridColumnView({ id, name, read }: ViewProps) {
  const part = useContext(GridContext);
  const width = num(read('Width'));
  const cell: CSSProperties = { width, minWidth: width, maxWidth: width, flex: 'none' };
  if (part?.header) {
    const active = part.sort?.column === name ? part.sort : null;
    return (
      <TableHeaderCell
        id={id}
        role="columnheader"
        style={cell}
        {...nameProps(read)}
        sortable={part.sortable}
        sortDirection={active ? (active.descending ? 'descending' : 'ascending') : undefined}
        aria-sort={part.sortable ? (active ? (active.descending ? 'descending' : 'ascending') : 'none') : undefined}
        onClick={() => part.sortable && part.onSort?.(name)}
      >
        {textOf(read('FieldDisplayName'))}
      </TableHeaderCell>
    );
  }
  const icon = word(read('Icon'));
  const value = read('Text') ?? read('Value');
  return (
    <TableCell id={id} role="gridcell" style={cell} {...nameProps(read)}>
      <TableCellLayout media={icon ? <CellIcon name={icon} /> : undefined}>{textOf(value)}</TableCellLayout>
    </TableCell>
  );
}

function CellIcon({ name }: { name: string }) {
  const Icon = CLASSIC_ICONS[name];
  return Icon ? <Icon /> : null;
}

// Place des lignes hors du DOM, pour que la barre de défilement garde sa course
function Spacer({ height }: { height: number }) {
  return (
    <tr aria-hidden="true" style={{ height }}>
      <td style={{ padding: 0, border: 0 }} />
    </tr>
  );
}
