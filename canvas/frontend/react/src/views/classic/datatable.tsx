import { createContext, memo, useContext, useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import { nameProps } from '../../a11y';
import { useRuntime } from '../../runtime';
import { boxStyle, cssColor, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

// Hauteurs d'en-tête et de ligne : non relevées (NOUVEAUX-RELEVES-DOM « Tables de données »)
const HEADER = 40;
const ROW = 40;

/** Partie de la table où une colonne se rend : son en-tête, ou sa cellule dans une ligne. */
interface ColumnPart {
  header: boolean;
  /** En-tête : look porté par la table (`Heading*`, séparateur). */
  heading?: CSSProperties;
}
const ColumnContext = createContext<ColumnPart | null>(null);

const pt = (v: unknown) => (typeof v === 'number' ? `${v}pt` : undefined);

/**
 * Table de données classique (relevé du player « DataTable ») : en-tête sur `HeadingFill` en `HeadingColor`, séparé par un
 * filet de 1 px entre colonnes ; lignes sans fond, la sélectionnée sur `SelectedFill`, la survolée sur `HoverFill`. La
 * première ligne est sélectionnée au chargement (moteur), un clic sélectionne la sienne. Comme au player : `<table
 * role="grid">`, ligne d'en-tête seule en `role="row"`, sélection sans `aria-selected`, et le clavier ne déplace rien.
 * Toutes les lignes sont dans le DOM ; le défilement part au moteur (`viewport`) pour les valeurs des lignes entrées.
 */
export function DataTableView({ id, read, rowsOf, selectedOf, box, template, children }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const selected = selectedOf()?.[0];
  const scroller = useRef<HTMLDivElement>(null);
  const sent = useRef<{ from: number; count: number } | null>(null);

  // Lignes au moins en partie visibles sous l'en-tête
  const report = () => {
    const el = scroller.current;
    if (!el || rows.length === 0) return;
    const from = Math.min(rows.length - 1, Math.floor(el.scrollTop / ROW));
    const count = Math.min(rows.length - from, Math.ceil((el.scrollTop + el.clientHeight - HEADER) / ROW) - from);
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
  const colors = {
    selected: { background: cssColor(read('SelectedFill')), color: cssColor(read('SelectedColor')) },
    hover: { background: cssColor(read('HoverFill')), color: cssColor(read('HoverColor')) },
  };

  return (
    <div id={id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }} {...nameProps(read)}>
      <div ref={scroller} tabIndex={-1} onScroll={report} style={{ position: 'absolute', inset: 0, overflow: 'auto', outline: 'none' }}>
        <table role="grid" style={{ borderCollapse: 'collapse', ...body }}>
          <thead style={{ position: 'sticky', top: 0, background: heading.background }}>
            <tr role="row" style={{ height: HEADER }}>
              <ColumnContext.Provider value={{ header: true, heading }}>{children}</ColumnContext.Provider>
            </tr>
          </thead>
          <tbody>
            <ColumnContext.Provider value={{ header: false }}>
              {rows.map((row) => (
                <DataTableRow key={row} table={id} row={row} selected={row === selected} colors={colors} template={template} />
              ))}
            </ColumnContext.Provider>
          </tbody>
        </table>
        {rows.length === 0 && <div style={{ padding: 10, ...body }}>{textOf(read('NoDataText'))}</div>}
      </div>
    </div>
  );
}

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
export function DataTableColumnView({ id, read }: ViewProps) {
  const part = useContext(ColumnContext);
  const width = num(read('Width'));
  const cell: CSSProperties = { width, minWidth: width, maxWidth: width, padding: '0 8px', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', textAlign: 'left' };
  if (part?.header)
    return <th id={id} style={{ ...cell, ...part.heading }} {...nameProps(read)}>{textOf(read('FieldDisplayName'))}</th>;
  return <td id={id} style={cell} {...nameProps(read)}><div>{textOf(read('Text'))}</div></td>;
}
