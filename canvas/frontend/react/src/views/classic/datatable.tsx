import { createContext, memo, useContext, useLayoutEffect, useRef, useState, type CSSProperties, type MouseEvent, type ReactNode } from 'react';
import { nameProps } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

// Hauteurs d'en-tête et de ligne, et largeur réservée à la barre de défilement dans le corps (relevé du player)
const HEADER = 42;
const ROW = 36;
const SCROLLBAR = 15;

/** Partie de la table où une colonne se rend : son en-tête, ou sa cellule dans une ligne. */
interface ColumnPart {
  header: boolean;
  /** En-tête : look porté par la table (`Heading*`, séparateur). */
  heading?: CSSProperties;
}
const ColumnContext = createContext<ColumnPart | null>(null);

const pt = (v: unknown) => (typeof v === 'number' ? `${v}pt` : undefined);

// Largeurs fixées par les cellules ; la dernière colonne prend le reste (`index.css`, `.pp-datatable`)
const TABLE: CSSProperties = { borderCollapse: 'collapse', tableLayout: 'fixed', width: '100%', position: 'relative' };

/**
 * Table de données classique (relevé du player « DataTable ») : en-tête sur `HeadingFill` en `HeadingColor`, séparé par un
 * filet de 1 px entre colonnes ; lignes sans fond, la sélectionnée sur `SelectedFill`, la survolée sur `HoverFill`. La
 * première ligne est sélectionnée au chargement (moteur), un clic sélectionne la sienne. Comme au player : l'en-tête est une
 * `<table role="grid">` à part, pleine largeur, dont la ligne est seule en `role="row"` ; le corps défile dessous, 15 px plus
 * étroit (barre de défilement). Dans les deux, les colonnes ont leur `Width` sauf la dernière, qui prend le reste. Sélection
 * sans `aria-selected`, le clavier ne déplace rien. Toutes les lignes sont dans le DOM ; le défilement part au moteur
 * (`viewport`) pour les valeurs des lignes entrées.
 */
export function DataTableView({ id, read, rowsOf, selectedOf, box, template, children }: ViewProps) {
  const { client } = useRuntime();
  const rows = rowsOf() ?? NO_ROWS;
  const selected = selectedOf()?.[0];
  const scroller = useRef<HTMLDivElement>(null);
  const sent = useRef<{ from: number; count: number } | null>(null);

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
  const colors = {
    selected: { background: cssColor(read('SelectedFill')), color: cssColor(read('SelectedColor')) },
    hover: { background: cssColor(read('HoverFill')), color: cssColor(read('HoverColor')) },
  };

  return (
    <div id={id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }} {...nameProps(read)}>
      <table role="grid" className="pp-datatable" style={{ ...TABLE, ...body, background: heading.background }}>
        <thead>
          <tr role="row" style={{ height: HEADER }}>
            <ColumnContext.Provider value={{ header: true, heading }}>{children}</ColumnContext.Provider>
          </tr>
        </thead>
      </table>
      <div ref={scroller} tabIndex={-1} onScroll={report} style={{ position: 'absolute', inset: 0, top: HEADER, overflow: 'auto', outline: 'none' }}>
        <table className="pp-datatable" style={{ ...TABLE, ...body, width: `calc(100% - ${SCROLLBAR}px)` }}>
          <tbody>
            <ColumnContext.Provider value={{ header: false }}>
              {rows.map((row) => (
                <DataTableRow key={row} table={id} row={row} selected={row === selected} colors={colors} template={template} />
              ))}
            </ColumnContext.Provider>
          </tbody>
        </table>
        {/* Sans item : le message sous l'en-tête, 14 px quel que soit `Size` */}
        {rows.length === 0 && <div style={{ padding: 1, textAlign: 'center', fontSize: 14, color: body.color, fontFamily: body.fontFamily }}>{textOf(read('NoDataText'))}</div>}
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
 * Table de données classique dépréciée (`DataGrid`, relevé du player) : en-tête de 42 px sur `HeadingFill`, et sans donnée le
 * message centré à 24 px (`Color`, `Font`). Le moteur ne lui connaît ni colonnes ni lignes : toujours le message de la table
 * non connectée.
 */
export function DataGridView({ id, read, box }: ViewProps) {
  const color = cssColor(read('Color'));
  return (
    <div id={id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }} {...nameProps(read)}>
      <div style={{ height: HEADER, background: cssColor(read('HeadingFill')) }} />
      <div style={{ padding: 1, textAlign: 'center', fontSize: 24, color, fontFamily: word(read('Font')) }}>
        Cette table n’est connectée à aucunes données
      </div>
    </div>
  );
}

/**
 * Colonne d'une table de données : son en-tête (`FieldDisplayName`), ou sa cellule (`Text` de la ligne), à `Width`. Le
 * `Visible` faux d'une colonne la retire de l'en-tête et des lignes (`ControlNode`).
 */
export function DataTableColumnView({ id, read }: ViewProps) {
  const { client } = useRuntime();
  const part = useContext(ColumnContext);
  const cell: CSSProperties = { width: num(read('Width')), padding: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', textAlign: 'left', verticalAlign: 'middle' };
  if (part?.header)
    return <th id={id} style={{ ...cell, ...part.heading }} {...nameProps(read)}>{textOf(read('FieldDisplayName'))}</th>;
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
