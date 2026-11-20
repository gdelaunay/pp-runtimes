import { Children, createContext, memo, useContext, useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import {
  Button,
  Checkbox,
  SearchBox,
  Link,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableCellLayout,
  TableHeader,
  TableHeaderCell,
  TableRow,
  TableSelectionCell,
} from '@fluentui/react-components';
import { interaction, nameProps, visuallyHidden } from '../a11y';
import { locale, tr } from '../i18n';
import { CLASSIC_ICONS } from '../icons';
import { useRuntime } from '../runtime';
import { bool, cssColor, num, word } from '../style';
import { textOf, type ViewProps } from './view';

const NO_ROWS: string[] = [];

// Hauteurs d'en-tête (cellules de 32) et de ligne (cellules de 44, plus 1 de filet) relevées au player, pas celles de Fluent
const HEADER = 33;
const ROW = 45;
// Lignes gardées dans le DOM de part et d'autre des lignes visibles
const BUFFER = 5;
// Hauteur de la barre de recherche (`Searchable`)
const SEARCH = 32;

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
 * Grille moderne (relevés Studio et du player « ModernDataGrid ») : Fluent `DataGrid` (`role="grid"`), une case
 * à cocher par ligne (radio si `SelectMultiple` est faux) et une case « tout » (état intermédiaire) dans l'en-tête ; les
 * colonnes s'affichent dans l'ordre inverse du YAML. Rien n'est sélectionné au chargement ; une case ou un clic sur la ligne
 * coche sa ligne (`pick` avec toutes les lignes cochées : `Selected` est la dernière), un clic d'en-tête trie en trois états
 * (ascendant, descendant, ordre de `Items` ; `sort`, `aria-sort`). Le survol l'emporte sur la ligne cochée. `Disabled` :
 * grisée, rien ne se coche. Seules les lignes visibles et 5 de chaque côté sont dans le DOM (hauteur de ligne fixe,
 * espaceurs) ; le défilement part au moteur (`viewport`) pour les valeurs des lignes entrées.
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
  const { disabled } = interaction(read);
  const searchable = bool(read('Searchable')) === true;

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

  // Tri d'une colonne : ascendant, descendant, puis retour à l'ordre de `Items` ; une autre colonne repart en ascendant. Le
  // moteur applique l'ordre
  const onSort = (column: string) => {
    if (disabled) return;
    const next = sort?.column !== column ? { column, descending: false } : sort.descending ? null : { column, descending: true };
    setSort(next);
    client.sort(id, next?.column ?? null, next?.descending ?? false);
  };
  // Cases : la sélection complète, la dernière ajoutée en queue
  const toggle = (row: string) => {
    if (disabled) return;
    client.pick(id, !multiple ? [row] : checked.includes(row) ? checked.filter((r) => r !== row) : [...checked, row]);
  };
  // Cases cochées parmi les lignes affichées, et cochées masquées par la recherche (gardées par « tout »)
  const shown = new Set(rows);
  const visibleChecked = checked.filter((r) => shown.has(r));
  const hidden = checked.length - visibleChecked.length;
  const toggleAll = () => {
    if (disabled) return;
    const kept = checked.filter((r) => !shown.has(r));
    client.pick(id, visibleChecked.length === rows.length ? kept : [...kept, ...rows]);
  };

  const state = visibleChecked.length === 0 ? false : visibleChecked.length === rows.length ? true : 'mixed';
  const text: CSSProperties = {
    color: cssColor(read('Color')) ?? 'var(--colorNeutralForeground1)',
    fontFamily: word(read('Font')),
    fontSize: num(read('Size')),
    opacity: disabled ? 0.4 : undefined,
  };
  const columns = (nodes: ReactNode) => Children.toArray(nodes).reverse();

  return (
    <div id={id} style={{ ...box, overflow: 'hidden', ...text }} aria-disabled={disabled || undefined} {...nameProps(read)}>
      {searchable && (
        <div style={{ position: 'absolute', inset: '0 0 auto 0', height: SEARCH, display: 'flex' }}>
          <SearchBox
            style={{ flex: 1 }}
            placeholder={tr`Rechercher`}
            disabled={disabled}
            onChange={(_, data) => client.search(id, data.value)}
          />
          <span role="status" aria-live="polite" style={visuallyHidden}>
            {tr`${rows.length} élément(s) trouvé(s)`}
            {hidden > 0 && ' ' + tr`${hidden} élément(s) sélectionné(s) non affiché(s)`}
          </span>
        </div>
      )}
      <div ref={scroller} onScroll={measure} style={{ position: 'absolute', inset: 0, top: searchable ? SEARCH : 0, overflow: 'auto' }}>
        <Table role="grid" aria-label={tr`Recherche de table`} aria-rowcount={rows.length + (showHeaders ? 1 : 0)} aria-multiselectable={multiple || undefined} style={{ minWidth: 'min-content' }}>
          {showHeaders && (
            <TableHeader style={{ position: 'sticky', top: 0, zIndex: 1, background: 'var(--colorNeutralBackground1)' }}>
              <TableRow role="row" style={{ height: HEADER }}>
                {showSelector &&
                  (multiple ? (
                    <TableSelectionCell role="gridcell" type="checkbox" checked={state} onClick={toggleAll} checkboxIndicator={{ 'aria-label': tr`Sélectionner toutes les lignes` }} />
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
            <GridContext.Provider value={{ header: false, sort }}>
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
    <TableRow
      role="row"
      className="pp-grid-row"
      aria-rowindex={index}
      aria-selected={checked}
      appearance={checked ? 'brand' : 'none'}
      style={{ height: ROW }}
      onClick={() => onToggle(row)}
    >
      {selector && (
        <TableSelectionCell
          role="gridcell"
          type={multiple ? 'checkbox' : 'radio'}
          checked={checked}
          onClick={(e) => {
            e.stopPropagation(); // la case coche sa ligne, la ligne ne la recoche pas
            onToggle(row);
          }}
        />
      )}
      {template && columns(template(row))}
    </TableRow>
  );
});

/**
 * Colonne d'une grille : son en-tête (`FieldDisplayName`, triable au clic), ou sa cellule (`Text`, ou `Value` d'une colonne
 * numérique, avec son `Icon` s'il y en a un) à `Width`. Le `Visible` faux la retire de l'en-tête et des lignes.
 */
export function ModernDataGridColumnView({ id, name, read, variant }: ViewProps) {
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
  return (
    <TableCell id={id} role="gridcell" style={cell} {...nameProps(read)}>
      <TableCellLayout media={icon ? <CellIcon name={icon} /> : undefined}>
        <CellContent id={id} read={read} variant={variant} sorted={part?.sort?.column === name} />
      </TableCellLayout>
    </TableCell>
  );
}

/**
 * Contenu d'une cellule d'après `FieldVariantName` : case, interrupteur ou texte pour un booléen (`DisplayType`), bouton
 * primaire (`OnSelect` de la colonne), image 20 × 20, e-mail et téléphone en couleur de lien, URL en noir, devise (nombre
 * localisé sans symbole), nombre aligné à droite. Sans variante : le texte, et rien pour un booléen ou un bouton.
 */
function CellContent({ id, read, variant, sorted }: { id: string; read: ViewProps['read']; variant: ViewProps['variant']; sorted: boolean }) {
  const { client } = useRuntime();
  const value = read('Text') ?? read('Value');
  switch (word(read('FieldVariantName'))) {
    case 'booleanColumn': {
      // Relevé DOM : texte « true »/« false » par défaut ; case ou interrupteur en lecture seule, nommés « colonne: yes/no », « on/off »
      const checked = bool(value) ?? false;
      const type = word(read('DisplayType'));
      const column = textOf(read('FieldDisplayName'));
      if (type === 'Toggle') return <Switch checked={checked} aria-readonly aria-label={`${column}: ${checked ? 'on' : 'off'}`} onChange={() => {}} />;
      if (type === 'Checkbox') return <Checkbox checked={checked} aria-readonly aria-label={`${column}: ${checked ? 'yes' : 'no'}`} onChange={() => {}} />;
      return <>{String(checked)}</>;
    }
    case 'buttonColumn':
      return (
        <Button
          appearance="primary"
          size="small"
          onClick={(e) => {
            e.stopPropagation();
            client.select(id);
          }}
        >
          {textOf(value)}
        </Button>
      );
    // Relevé DOM : image de 28 × 28 ; e-mail et URL en liens Fluent (`mailto:`, nouvel onglet), nommés par leur texte
    case 'imageColumn':
      return <img src={textOf(read('Image') ?? value)} width={28} height={28} alt="" style={{ display: 'block' }} />;
    case 'emailColumn':
      return <Link href={`mailto:${textOf(value)}`} aria-label={textOf(value)} onClick={(e) => e.stopPropagation()}>{textOf(value)}</Link>;
    case 'phoneColumn':
      return <span style={{ color: 'var(--colorBrandForegroundLink)' }}>{textOf(value)}</span>;
    case 'urlColumn':
      return <Link href={textOf(value)} target="_blank" rel="noopener noreferrer" onClick={(e) => e.stopPropagation()}>{textOf(value)}</Link>;
    case 'currencyColumn':
      // Triée, la colonne devient du texte (tri textuel) : « 12,5 » s'écrit « 12.5 » (relevé)
      return <>{typeof value === 'number' && !sorted ? value.toLocaleString(word(read('ContentLanguage')) || locale()) : textOf(value)}</>;
    case 'dateTimeColumn':
      return <>{dateTimeText(textOf(value), word(read('ContentLanguage')) || locale())}</>;
    case 'numberColumn':
      return <span style={{ display: 'block', textAlign: 'right' }}>{textOf(value)}</span>;
    default:
      // Sans `FieldVariantName`, une colonne `Boolean` ou `Button` n'affiche rien (relevé)
      return <>{variant === 'Boolean' || variant === 'Button' || typeof value === 'boolean' ? '' : textOf(value)}</>;
  }
}

// Date-heure publiée en ISO local (le moteur ignore le `Text` de la colonne) → format du player, relevé : en anglais
// « January 1, 2026 8:30 AM » (date longue, heure courte), en français « mercredi 30 septembre 2026 15:47:35 » (jour de
// semaine, secondes)
function dateTimeText(iso: string, lang: string): string {
  const date = new Date(iso);
  if (!iso || Number.isNaN(date.getTime())) return iso;
  if (lang.toLowerCase().startsWith('fr')) {
    const day = new Intl.DateTimeFormat(lang, { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' }).format(date);
    return `${day} ${new Intl.DateTimeFormat(lang, { hour: '2-digit', minute: '2-digit', second: '2-digit' }).format(date)}`;
  }
  const day = new Intl.DateTimeFormat(lang, { year: 'numeric', month: 'long', day: 'numeric' }).format(date);
  return `${day} ${new Intl.DateTimeFormat(lang, { hour: 'numeric', minute: '2-digit' }).format(date)}`;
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
