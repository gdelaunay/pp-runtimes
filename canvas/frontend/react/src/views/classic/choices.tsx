import { useCallback, useState, type CSSProperties } from 'react';
import { classicFocus, classicHover, focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, hoverStyle, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { itemText, textOf, type ViewProps } from '../view';
import { useDismiss } from './popup';

// L'`<input>` natif (focalisable, nommé, cible des événements) recouvre la boîte visuelle du choix sans se voir
const overlay: CSSProperties = { position: 'absolute', inset: 0, width: '100%', height: '100%', margin: 0, appearance: 'none', background: 'transparent', border: 0, cursor: 'inherit' };

const rowsOfItems = (items: unknown): unknown[] => (Array.isArray(items) ? items : []);

/**
 * Boutons radio classiques (relevé RELEVES-DOM « Classiques restants ») : `role="radiogroup"` et un `<input type="radio">` natif par
 * ligne de `Items`, pastille de 0,8 × `RadioSize` (40 → 32) sur `RadioBackgroundFill`, bordure `RadioBorderColor`, point
 * `RadioSelectionFill` ; la hauteur d'une ligne est `RadioSize`, ce qui rogne la dernière quand la boîte est trop basse. `Layout`
 * vertical ou horizontal. Un choix envoie `pick` (`Selected`, puis `OnChange`). `Disabled` : groupe `aria-disabled`, radios
 * `disabled`. Sans `Default`, rien n'est choisi.
 */
export function RadioView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const ids = rowsOf() ?? [];
  const items = rowsOfItems(read('Items'));
  const selected = selectedOf()?.[0];
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const size = num(read('RadioSize')) ?? 0;
  const dot = size * 0.8;
  const horizontal = word(read('Layout')) === 'Horizontal';
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    color: tone(read, 'Color', 'DisabledColor'),
    ...paddingStyle(read),
    ...focusRing(read),
    display: 'flex',
    flexDirection: horizontal ? 'row' : 'column',
    overflow: 'hidden',
    cursor: disabled ? 'default' : 'pointer',
  };
  const border = tone(read, 'RadioBorderColor', 'DisabledBorderColor');
  return (
    <div id={id} role="radiogroup" className="pp-classic-within" style={style} aria-disabled={disabled || undefined} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      {ids.map((row, i) => (
        <label key={row} style={{ flex: 'none', height: size, display: 'flex', alignItems: 'center', gap: 8, paddingRight: horizontal ? 16 : 0 }}>
          <span style={{ position: 'relative', flex: 'none', width: dot, height: dot, borderRadius: '50%', background: cssColor(read('RadioBackgroundFill')), border: `2px solid ${border}` }}>
            <input
              type="radio"
              name={id}
              style={overlay}
              checked={row === selected}
              disabled={disabled}
              tabIndex={tabIndex(read)}
              onChange={() => !inert && client.pick(id, [row])}
            />
            {row === selected && <span aria-hidden="true" style={{ position: 'absolute', inset: 4, borderRadius: '50%', background: tone(read, 'RadioSelectionFill', 'DisabledBorderColor') }} />}
          </span>
          <span style={{ whiteSpace: 'nowrap' }}>{itemText(items[i])}</span>
        </label>
      ))}
    </div>
  );
}

const STAR = '12,2 15.1,8.6 22,9.3 16.8,14 18.4,21 12,17.3 5.6,21 7.2,14 2,9.3 8.9,8.6';

/**
 * Notation classique : `role="radiogroup"` nommé « N sur Max » (`aria-label` et `title`), une étoile par valeur sur `RatingFill`,
 * pleine jusqu'à `Value`. Le survol remplit jusqu'à l'étoile survolée sans changer `Value` (relevé) ; un clic saisit la valeur
 * de l'étoile puis envoie `OnChange`.
 */
export function RatingView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const value = num(read('Value')) ?? 0;
  const max = Math.max(0, Math.floor(num(read('Max')) ?? 5));
  const [hover, setHover] = useState(0);
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const shown = hover || value;
  const height = typeof box.height === 'number' ? box.height : 0;
  const color = tone(read, 'RatingFill', 'DisabledColor');
  const label = `${value} sur ${max}`;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...focusRing(read),
    display: 'flex',
    alignItems: 'center',
    cursor: disabled ? 'default' : 'pointer',
    overflow: 'hidden',
  };
  return (
    <div id={id} role="radiogroup" className="pp-classic-within" style={style} aria-disabled={disabled || undefined} aria-label={label} title={label} {...nameProps(read)} onMouseLeave={() => setHover(0)}>
      {Array.from({ length: max }, (_, i) => i + 1).map((n) => (
        <label key={n} style={{ position: 'relative', flex: 'none', width: height, height, display: 'block' }} onMouseEnter={() => !inert && setHover(n)}>
          <input
            type="radio"
            name={id}
            style={overlay}
            checked={n === value}
            disabled={disabled}
            tabIndex={tabIndex(read)}
            aria-label={`${n}`}
            onChange={() => {
              if (inert) return;
              client.input(cell('Value'), n);
              client.change(id);
            }}
          />
          <svg viewBox="0 0 24 24" width="100%" height="100%" aria-hidden="true">
            <polygon points={STAR} fill={n <= shown ? color : 'none'} stroke={color} strokeWidth="1.5" />
          </svg>
        </label>
      ))}
    </div>
  );
}

/**
 * Liste à choix multiple (relevé RELEVES-DOM « Classiques restants ») : `role="listbox"` et `aria-multiselectable` (`SelectMultiple`,
 * vrai par défaut), une ligne `role="option"` par ligne de `Items`. Un clic ajoute la ligne à la sélection, ou la retire si elle y est ;
 * `pick` envoie la sélection dans l'ordre des choix (`SelectedItems` ; `Selected` : la dernière). Ligne choisie sur `SelectionFill` en
 * `SelectionColor`. Faux : un clic remplace la sélection.
 */
export function ListBoxView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const ids = rowsOf() ?? [];
  const items = rowsOfItems(read('Items'));
  const selected = selectedOf() ?? [];
  const isSelected = new Set(selected);
  const multiple = bool(read('SelectMultiple')) ?? true;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    background: cssColor(read(disabled ? 'DisabledFill' : 'Fill')),
    overflowY: 'auto',
    cursor: disabled ? 'default' : 'pointer',
  };
  const toggle = (row: string) => {
    if (inert) return;
    client.pick(id, !multiple ? [row] : isSelected.has(row) ? selected.filter((r) => r !== row) : [...selected, row]);
  };
  return (
    <div
      id={id}
      role="listbox"
      className={classicFocus}
      style={style}
      aria-multiselectable={multiple}
      aria-disabled={disabled || undefined}
      tabIndex={tabIndex(read)}
      title={textOf(read('Tooltip')) || undefined}
      {...nameProps(read)}
    >
      {ids.map((row, i) => {
        const on = isSelected.has(row);
        const fill = on ? cssColor(read(disabled ? 'DisabledSelectionFill' : 'SelectionFill')) : undefined;
        const color = on ? cssColor(read(disabled ? 'DisabledSelectionColor' : 'SelectionColor')) : undefined;
        return (
          <div
            key={row}
            role="option"
            aria-selected={on}
            className={on ? 'selected' : undefined}
            style={{ padding: `4px 0 4px ${num(read('ItemPaddingLeft')) ?? 0}px`, background: fill, color, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}
            onClick={() => toggle(row)}
          >
            {itemText(items[i])}
          </div>
        );
      })}
    </div>
  );
}

/**
 * Liste déroulante classique (relevé RELEVES-DOM « Classiques restants ») : un `role="button"` `aria-haspopup="listbox"` nommé
 * « étiquette. valeur » (`AccessibleLabel` puis la ligne choisie), bordure `BorderThickness`, chevron SVG sur `ChevronBackground`.
 * Ouvert, un volet `role="listbox"` (`aria-label` « étiquette éléments ») sous le champ : une ligne `role="option"` par ligne de
 * `Items`, la choisie sur `SelectionFill` en `SelectionColor`. Un choix envoie `pick` (`Selected`, puis `OnChange`) et ferme le
 * volet ; Échap ou un clic ailleurs le ferme aussi. `Disabled` : `aria-disabled`, hors tabulation, volet inouvrable.
 */
export function DropDownView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const ids = rowsOf() ?? [];
  const items = rowsOfItems(read('Items'));
  const selected = selectedOf()?.[0];
  const current = ids.indexOf(selected ?? '');
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const [open, setOpen] = useState(false);
  const shown = open && !inert;
  const root = useDismiss<HTMLDivElement>(shown, useCallback(() => setOpen(false), []));

  const label = word(read('AccessibleLabel')) ?? '';
  const text = current >= 0 ? itemText(items[current]) : '';
  const height = typeof box.height === 'number' ? box.height : 0;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...paddingStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    display: 'flex',
    alignItems: 'center',
    cursor: disabled ? 'default' : 'pointer',
    boxSizing: 'border-box',
  };
  const chevron = tone(read, 'ChevronBackground', 'ChevronDisabledBackground');
  const arrow = tone(read, 'ChevronFill', 'ChevronDisabledFill');
  const pick = (row: string) => {
    client.pick(id, [row]);
    setOpen(false);
  };
  return (
    <div
      ref={root}
      id={id}
      role="button"
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style) }}
      aria-haspopup="listbox"
      aria-expanded={shown}
      aria-disabled={disabled || undefined}
      aria-label={`${label}. ${text}`}
      title={textOf(read('Tooltip')) || undefined}
      tabIndex={disabled ? undefined : tabIndex(read)}
      lang={word(read('ContentLanguage')) || undefined}
      onClick={() => !inert && setOpen(!open)}
      onKeyDown={(e) => {
        if (e.key === 'Escape') setOpen(false);
        else if ((e.key === 'Enter' || e.key === ' ') && !inert) {
          e.preventDefault();
          setOpen(!open);
        }
      }}
    >
      <span style={{ flex: 1, minWidth: 0, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{text}</span>
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: height, display: 'flex', alignItems: 'center', justifyContent: 'center', background: chevron }}>
        <svg viewBox="0 0 12 12" width="12" height="12">
          <polygon points="1,3 11,3 6,9" fill={arrow} />
        </svg>
      </span>
      {shown && (
        <div
          role="listbox"
          aria-label={`${label} éléments`}
          style={{ position: 'absolute', top: '100%', left: 0, minWidth: '100%', zIndex: 1000, boxSizing: 'border-box', background: '#ffffff', border: `2px solid ${cssColor(read('HoverBorderColor')) ?? cssColor(read('BorderColor'))}`, color: '#000000', maxHeight: 300, overflowY: 'auto' }}
        >
          {ids.map((row, i) => {
            const on = row === selected;
            return (
              <div
                key={row}
                role="option"
                aria-selected={on}
                style={{ padding: `4px ${num(read('PaddingRight')) ?? 0}px 4px ${num(read('PaddingLeft')) ?? 0}px`, background: on ? cssColor(read('SelectionFill')) : undefined, color: on ? cssColor(read('SelectionColor')) : undefined, whiteSpace: 'nowrap' }}
                onClick={(e) => {
                  e.stopPropagation();
                  pick(row);
                }}
              >
                {itemText(items[i])}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}

// Texte d'une ligne de `ComboBox` : la première colonne de `DisplayFields` quand elle existe dans la ligne, sinon `Value` ou la
// première colonne scalaire
function comboText(row: unknown, fields: unknown): string {
  const column = Array.isArray(fields) ? fields[0] : undefined;
  const record = row as Record<string, unknown> | null;
  return typeof column === 'string' && record && typeof record === 'object' && column in record ? String(record[column] ?? '') : itemText(row);
}

/**
 * Liste déroulante à recherche classique (relevé « Classiques restants ») : un `role="button"` `aria-haspopup="dialog"` dont le
 * champ montre une pastille « texte × » par choix sur `SelectionTagFill` (le × retire le choix), ou l'invite « Rechercher des
 * éléments » sans choix. Ouvert, un volet `role="dialog"` : champ `role="searchbox"` (`IsSearchable`, filtre sur le texte des lignes)
 * et liste `role="listbox"` à choix multiple (`SelectMultiple`, vrai par défaut). Un clic sur une ligne la choisit ou la retire et
 * laisse le volet ouvert (relevé) ; `pick` envoie la sélection dans l'ordre des choix (`SelectedItems`). `SelectMultiple` faux : un
 * choix remplace la sélection et ferme le volet.
 */
export function ComboBoxView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const ids = rowsOf() ?? [];
  const items = rowsOfItems(read('Items'));
  const fields = read('DisplayFields');
  const selected = selectedOf() ?? [];
  const isSelected = new Set(selected);
  const multiple = bool(read('SelectMultiple')) ?? true;
  const searchable = bool(read('IsSearchable')) ?? true;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const shown = open && !inert;
  const root = useDismiss<HTMLDivElement>(shown, useCallback(() => setOpen(false), []));

  const label = word(read('AccessibleLabel')) ?? '';
  const placeholder = textOf(read('InputTextPlaceholder')) || 'Rechercher des éléments';
  const textOfRow = (row: string) => comboText(items[ids.indexOf(row)], fields);
  const height = typeof box.height === 'number' ? box.height : 0;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...paddingStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    display: 'flex',
    alignItems: 'center',
    boxSizing: 'border-box',
    cursor: disabled ? 'default' : 'pointer',
  };
  const tagFill = cssColor(read('SelectionTagFill'));
  const tagColor = cssColor(read('SelectionTagColor'));
  const toggle = (row: string) => {
    if (inert) return;
    client.pick(id, !multiple ? [row] : isSelected.has(row) ? selected.filter((r) => r !== row) : [...selected, row]);
    if (!multiple) setOpen(false);
  };
  const visibleRows = ids.filter((row) => !searchable || !query || textOfRow(row).toLocaleLowerCase().includes(query.toLocaleLowerCase()));
  const toggleOpen = () => {
    setQuery('');
    setOpen(!open);
  };
  return (
    <div
      ref={root}
      id={id}
      role="button"
      className={classicFocus}
      style={style}
      aria-haspopup="dialog"
      aria-expanded={shown}
      aria-disabled={disabled || undefined}
      aria-label={label || undefined}
      title={textOf(read('Tooltip')) || undefined}
      tabIndex={disabled ? undefined : tabIndex(read)}
      lang={word(read('ContentLanguage')) || undefined}
      onClick={() => !inert && toggleOpen()}
      onKeyDown={(e) => {
        if (e.key === 'Escape') setOpen(false);
        else if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget && !inert) {
          e.preventDefault();
          toggleOpen();
        }
      }}
    >
      <span style={{ flex: 1, minWidth: 0, display: 'flex', alignItems: 'center', gap: 4, overflow: 'hidden', whiteSpace: 'nowrap' }}>
        {selected.length === 0 && <span style={{ opacity: 0.6 }}>{placeholder}</span>}
        {selected.length > 0 && !multiple && textOfRow(selected[0]!)}
        {multiple &&
          selected.map((row) => (
            <span key={row} style={{ flex: 'none', display: 'inline-flex', alignItems: 'center', gap: 4, padding: '0 6px', background: tagFill, color: tagColor }}>
              {textOfRow(row)}
              <span
                role="presentation"
                style={{ cursor: 'pointer' }}
                onClick={(e) => {
                  e.stopPropagation();
                  if (!inert) client.pick(id, selected.filter((r) => r !== row));
                }}
              >
                ×
              </span>
            </span>
          ))}
      </span>
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: height, display: 'flex', alignItems: 'center', justifyContent: 'center', background: tone(read, 'ChevronBackground', 'ChevronDisabledBackground') }}>
        <svg viewBox="0 0 12 12" width="12" height="12">
          <polygon points="1,3 11,3 6,9" fill={tone(read, 'ChevronFill', 'ChevronDisabledFill')} />
        </svg>
      </span>
      {shown && (
        <div
          role="dialog"
          aria-modal="true"
          style={{ position: 'absolute', top: '100%', left: 0, minWidth: '100%', zIndex: 1000, boxSizing: 'border-box', background: '#ffffff', color: '#000000', border: `2px solid ${cssColor(read('BorderColor'))}`, cursor: 'default' }}
          onClick={(e) => e.stopPropagation()}
        >
          {searchable && (
            <input
              type="text"
              role="searchbox"
              autoFocus
              value={query}
              placeholder={placeholder}
              style={{ width: '100%', boxSizing: 'border-box', padding: 6, border: 0, borderBottom: '1px solid #c8c6c4', outline: 0, font: 'inherit' }}
              onChange={(e) => setQuery(e.target.value)}
            />
          )}
          <div role="listbox" aria-multiselectable={multiple} style={{ maxHeight: 300, overflowY: 'auto' }}>
            {visibleRows.map((row) => {
              const on = isSelected.has(row);
              return (
                <div
                  key={row}
                  role="option"
                  aria-selected={on}
                  style={{ padding: '4px 10px', background: on ? cssColor(read('SelectionFill')) : undefined, color: on ? cssColor(read('SelectionColor')) : undefined, whiteSpace: 'nowrap', cursor: 'pointer' }}
                  onClick={() => toggle(row)}
                >
                  {textOfRow(row)}
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}
