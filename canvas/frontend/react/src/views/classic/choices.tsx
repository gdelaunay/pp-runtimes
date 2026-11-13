import { useEffect, useRef, useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { itemText, textOf, type ViewProps } from '../view';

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
  const root = useRef<HTMLDivElement>(null);
  const shown = open && !inert;

  useEffect(() => {
    if (!shown) return;
    const away = (e: MouseEvent) => !root.current?.contains(e.target as Node) && setOpen(false);
    document.addEventListener('mousedown', away);
    return () => document.removeEventListener('mousedown', away);
  }, [shown]);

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
      className={classicFocus}
      style={style}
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
