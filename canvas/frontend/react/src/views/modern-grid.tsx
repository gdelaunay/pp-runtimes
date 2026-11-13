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
 * est la dernière), un clic d'en-tête trie (`sort`, `aria-sort`). Toutes les lignes chargées sont dans le DOM ; le
 * défilement part au moteur (`viewport`) pour les valeurs des lignes entrées.
 */
export function ModernDataGridView({ id, read, box, rowsOf, selectedOf, children, template }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const checked = selectedOf() ?? NO_ROWS;
  const [sort, setSort] = useState<Sort | null>(null);
  const scroller = useRef<HTMLDivElement>(null);
  const sent = useRef<{ from: number; count: number } | null>(null);
  const showSelector = bool(read('ShowSelector')) ?? true;
  const showHeaders = bool(read('ShowHeaders')) ?? true;
  const multiple = bool(read('SelectMultiple')) ?? true;
  const header = showHeaders ? HEADER : 0;

  const report = () => {
    const el = scroller.current;
    if (!el || rows.length === 0) return;
    const from = Math.min(rows.length - 1, Math.floor(el.scrollTop / ROW));
    const count = Math.min(rows.length - from, Math.ceil((el.scrollTop + el.clientHeight - header) / ROW) - from);
    if (count <= 0 || (sent.current?.from === from && sent.current.count === count)) return;
    sent.current = { from, count };
    client.viewport(id, from, count);
  };
  // eslint-disable-next-line react-hooks/exhaustive-deps -- `report` lit l'état de ce rendu
  useLayoutEffect(report, [rows.length, box.height]);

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
      <div ref={scroller} onScroll={report} style={{ position: 'absolute', inset: 0, overflow: 'auto' }}>
        <Table role="grid" aria-multiselectable={multiple || undefined} style={{ minWidth: 'min-content' }}>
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
              {rows.map((row) => (
                <GridRow key={row} row={row} checked={checked.includes(row)} selector={showSelector} multiple={multiple} onToggle={toggle} template={template} columns={columns} />
              ))}
            </GridContext.Provider>
          </TableBody>
        </Table>
      </div>
    </div>
  );
}

interface RowProps {
  row: string;
  checked: boolean;
  selector: boolean;
  multiple: boolean;
  onToggle: (row: string) => void;
  template?: (row: string) => ReactNode;
  columns: (nodes: ReactNode) => ReactNode[];
}

const GridRow = memo(function GridRow({ row, checked, selector, multiple, onToggle, template, columns }: RowProps) {
  return (
    <TableRow role="row" aria-selected={checked} appearance={checked ? 'brand' : 'none'} style={{ height: ROW }}>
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
