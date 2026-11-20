import { useCallback, useEffect, useState, type CSSProperties, type KeyboardEvent } from 'react';
import { classicHover, focusRing, nameProps, tabIndex, visuallyHidden } from '../../a11y';
import { useField } from '../../field';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, hoverStyle, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { itemText, textOf, type ViewProps } from '../view';
import { useDismiss } from './popup';

// L'`<input>` natif (focalisable, nommé, cible des événements) recouvre la boîte visuelle du choix sans se voir
const overlay: CSSProperties = { position: 'absolute', inset: 0, width: '100%', height: '100%', margin: 0, appearance: 'none', background: 'transparent', border: 0, cursor: 'inherit' };

const rowsOfItems = (items: unknown): unknown[] => (Array.isArray(items) ? items : []);

// Volet de `DropDown` (relevé du player) : lignes de 43, défilement au-delà de 400 ; chevron de 34 de large
const PANEL_ROW = 43;
const PANEL_MAX = 400;
const CHEVRON = 34;

/**
 * Boutons radio classiques (relevé DOM du player) : `role="radiogroup"` et un `<input type="radio">` natif par ligne de `Items`,
 * pastille SVG de 0,8 × `RadioSize` (40 → 32, cercles r 16 et r 8 sur 36) sur `RadioBackgroundFill`, bordure `RadioBorderColor`,
 * point `RadioSelectionFill` ; la hauteur d'une ligne est `RadioSize`, ce qui rogne la dernière quand la boîte est trop basse. `Layout`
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
  // Option (player) : retrait gauche de 10, puis le libellé — pastille (marge 4) et texte (marges 0 10 2) ; en horizontal, le
  // pas entre options est donc la largeur du libellé + 10. Survol et appui : texte et fond de l'option, hors pastille.
  const option: CSSProperties = { position: 'relative', flex: 'none', height: size, display: 'flex', alignItems: 'center', paddingLeft: 10, boxSizing: 'border-box' };
  // `Align` aligne le texte du libellé, sans déplacer la pastille
  const align = word(read('Align'))?.toLowerCase() as CSSProperties['textAlign'];
  return (
    <div id={id} role="radiogroup" className="pp-classic-within" style={style} aria-disabled={disabled || undefined} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      {ids.map((row, i) => (
        <label key={row} className="pp-hover" style={{ ...option, ...hoverStyle(read, option) }}>
          {/* L'input couvre le libellé entier (pastille et texte), comme au player */}
          <input
            type="radio"
            name={id}
            style={overlay}
            checked={row === selected}
            disabled={disabled}
            tabIndex={tabIndex(read)}
            onChange={() => !inert && client.pick(id, [row])}
          />
          <svg viewBox="0 0 36 36" width={dot} height={dot} aria-hidden="true" style={{ flex: 'none', margin: 4 }}>
            <circle cx="18" cy="18" r="16" strokeWidth="2" fill={cssColor(read('RadioBackgroundFill'))} stroke={border} />
            <circle cx="18" cy="18" r="8" fill={tone(read, 'RadioSelectionFill', 'DisabledBorderColor')} opacity={row === selected ? 1 : 0} />
          </svg>
          <span style={{ flex: horizontal ? 'none' : 1, padding: '0 10px 2px', lineHeight: 1.2, whiteSpace: 'nowrap', textAlign: align }}>{itemText(items[i])}</span>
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
 * Liste à choix multiple (relevé du player « Classiques restants ») : `role="listbox"` et `aria-multiselectable` (`SelectMultiple`,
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
  // Ligne : fond et texte au survol (`HoverFill`, `HoverColor`), la bordure change sur le contrôle
  // Relevé DOM : `padding: 10px` (la gauche suit `ItemPaddingLeft`, 10 par défaut), interligne 1,2 → 40,8 en 13pt
  const rowStyle: CSSProperties = { padding: `10px 10px 10px ${num(read('ItemPaddingLeft')) ?? 10}px`, lineHeight: 1.2, transition: 'background-color 0.2s', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' };
  const toggle = (row: string) => {
    if (inert) return;
    client.pick(id, !multiple ? [row] : isSelected.has(row) ? selected.filter((r) => r !== row) : [...selected, row]);
  };
  // Clavier : une option active (`aria-activedescendant`, liseré pointillé), ↑/↓/Début/Fin la déplacent, Espace la choisit ou la retire
  const [active, setActive] = useState(-1);
  const optionId = (i: number) => `${id}-option-${i}`;
  const onKey = (e: KeyboardEvent<HTMLDivElement>) => {
    const from = active < 0 ? Math.max(0, ids.indexOf(selected[selected.length - 1] ?? '')) : active;
    const move: Record<string, number> = { ArrowDown: active < 0 ? from : from + 1, ArrowUp: active < 0 ? from : from - 1, Home: 0, End: ids.length - 1 };
    if (e.key in move && ids.length > 0) {
      e.preventDefault();
      const next = Math.min(ids.length - 1, Math.max(0, move[e.key]!));
      setActive(next);
      document.getElementById(optionId(next))?.scrollIntoView?.({ block: 'nearest' });
    } else if (e.key === ' ' && active >= 0) {
      e.preventDefault();
      toggle(ids[active]!);
    }
  };
  return (
    <div
      id={id}
      role="listbox"
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style, false, true) }}
      aria-activedescendant={active >= 0 ? optionId(active) : undefined}
      onKeyDown={inert ? undefined : onKey}
      onBlur={() => setActive(-1)}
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
            id={optionId(i)}
            role="option"
            aria-selected={on}
            className={on ? 'selected pp-hover' : 'pp-hover'}
            style={{ ...rowStyle, background: fill, color, outline: i === active ? '1px dotted currentColor' : undefined, outlineOffset: -2, ...hoverStyle(read, { background: fill, color }) }}
            onClick={() => {
              setActive(i);
              toggle(row);
            }}
          >
            {itemText(items[i])}
          </div>
        );
      })}
    </div>
  );
}

/**
 * Liste déroulante classique (relevé du player « Classiques restants ») : un `role="button"` `aria-haspopup="listbox"` nommé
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
  // Option active du volet (clavier) : à l'ouverture, la choisie, sinon la première
  const [active, setActive] = useState(0);
  // Sans ligne dans `Items`, pas de volet
  const shown = open && !inert && ids.length > 0;
  const root = useDismiss<HTMLDivElement>(shown, useCallback(() => setOpen(false), []));
  // Volet au-dessus du champ quand il ne tient pas dessous
  const [up, setUp] = useState(false);
  const toggleOpen = () => {
    const rect = root.current?.getBoundingClientRect();
    if (rect) setUp(window.innerHeight - rect.bottom < Math.min(PANEL_MAX, ids.length * PANEL_ROW) && rect.top > window.innerHeight - rect.bottom);
    setActive(Math.max(0, current));
    setOpen(!open);
  };
  const optionId = (i: number) => `${id}-option-${i}`;
  // Relevé DOM : le focus passe sur l'option active (`tabindex="-1"`), que le volet désigne par `aria-activedescendant`
  useEffect(() => {
    if (shown) document.getElementById(optionId(active))?.focus();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `optionId` ne dépend que de `id`
  }, [shown, active, id]);
  const close = () => {
    setOpen(false);
    root.current?.focus();
  };
  const onPanelKey = (e: KeyboardEvent<HTMLDivElement>) => {
    e.stopPropagation();
    const move: Record<string, number> = { ArrowDown: active + 1, ArrowUp: active - 1, Home: 0, End: ids.length - 1 };
    if (e.key in move) {
      e.preventDefault();
      setActive(Math.min(ids.length - 1, Math.max(0, move[e.key]!)));
    } else if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      pick(ids[active]!);
      root.current?.focus();
    } else if (e.key === 'Escape' || e.key === 'Tab') {
      if (e.key === 'Escape') e.preventDefault();
      close();
    }
  };
  const allowEmpty = bool(read('AllowEmptySelection')) === true;
  const label = word(read('AccessibleLabel')) ?? '';
  const text = current >= 0 ? itemText(items[current]) : '';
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
  // `AllowEmptySelection` : un clic sur la ligne choisie la retire (`Selected` blank, `OnChange`)
  const pick = (row: string) => {
    client.pick(id, allowEmpty && row === selected ? [] : [row]);
    setOpen(false);
  };
  return (
    <div
      ref={root}
      id={id}
      role="button"
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style, false, true) }}
      aria-haspopup="listbox"
      aria-expanded={shown}
      aria-disabled={disabled || undefined}
      aria-label={`${label}. ${text}`}
      title={textOf(read('Tooltip')) || undefined}
      tabIndex={disabled ? undefined : tabIndex(read)}
      lang={word(read('ContentLanguage')) || undefined}
      onClick={() => !inert && toggleOpen()}
      onKeyDown={(e) => {
        if (e.key === 'Escape') setOpen(false);
        else if ((e.key === 'Enter' || e.key === ' ') && !inert) {
          e.preventDefault();
          toggleOpen();
        }
      }}
    >
      {/* Texte long : il passe à la ligne, ni rogné ni en ellipse (relevé) */}
      <span style={{ flex: 1, minWidth: 0, whiteSpace: 'normal', overflowWrap: 'anywhere' }}>{text}</span>
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: CHEVRON, display: 'flex', alignItems: 'center', justifyContent: 'center', background: chevron }}>
        <svg viewBox="0 0 12 12" width="12" height="12">
          <polygon points="1,3 11,3 6,9" fill={arrow} />
        </svg>
      </span>
      {shown && (
        <div
          role="listbox"
          aria-label={tr`${label} éléments`}
          aria-activedescendant={optionId(active)}
          onKeyDown={onPanelKey}
          style={{ position: 'absolute', [up ? 'bottom' : 'top']: '100%', left: 0, minWidth: '100%', zIndex: 1000, boxSizing: 'border-box', background: '#ffffff', border: `2px solid ${cssColor(read('HoverBorderColor')) ?? cssColor(read('BorderColor'))}`, color: '#000000', maxHeight: PANEL_MAX, overflowY: 'auto' }}
        >
          {ids.map((row, i) => {
            const on = row === selected;
            return (
              <div
                key={row}
                id={optionId(i)}
                role="option"
                tabIndex={-1}
                aria-selected={on}
                onMouseEnter={() => setActive(i)}
                style={{ outline: i === active ? '1px dotted currentColor' : undefined, outlineOffset: -2, minHeight: PANEL_ROW, boxSizing: 'border-box', display: 'flex', alignItems: 'center', padding: `0 ${num(read('PaddingRight')) ?? 0}px 0 ${num(read('PaddingLeft')) ?? 0}px`, background: on ? cssColor(read('SelectionFill')) : undefined, color: on ? cssColor(read('SelectionColor')) : undefined, whiteSpace: 'normal', overflowWrap: 'anywhere' }}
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

// Texte d'une colonne d'une ligne de `ComboBox` ; une ligne de simple texte n'a que la colonne `Value`
// (`DisplayFields`/`SearchFields` arrivent en table de textes : chaque colonne est un record `{ Value }`)
function columnText(row: unknown, field: unknown): string {
  const column = field && typeof field === 'object' ? (field as { Value?: unknown }).Value : field;
  if (typeof column !== 'string') return '';
  const record = row as Record<string, unknown> | null;
  if (record && typeof record === 'object') return column in record ? String(record[column] ?? '') : '';
  return column === 'Value' ? String(row ?? '') : '';
}

// Texte d'une ligne de `ComboBox` : la première colonne de `DisplayFields` seulement, même s'il y en a plusieurs ; sans
// `DisplayFields` (ou sans cette colonne dans la ligne), rien — une liste de textes exige `["Value"]` (relevé)
const comboText = (row: unknown, fields: unknown): string => columnText(row, Array.isArray(fields) ? fields[0] : undefined);

// La ligne contient le texte dans l'une des colonnes de `SearchFields`, seules à compter (sous-chaîne, sans la casse)
const comboMatches = (row: unknown, searchFields: unknown, query: string): boolean =>
  Array.isArray(searchFields) && searchFields.some((column) => columnText(row, column).toLocaleLowerCase().includes(query.toLocaleLowerCase()));

/**
 * Liste déroulante à recherche classique (relevés) : un `role="button"` `aria-haspopup="dialog"` dont le champ montre une pastille
 * par choix sur `SelectionTagFill` (avec un × qui retire le choix, volet ouvert seulement), ou l'invite « Rechercher des éléments »
 * sans choix. Ouvert, un volet `role="dialog"` : champ `role="searchbox"` (`IsSearchable`, filtre sur le texte des lignes) et liste
 * `role="listbox"` (vide à pleine hauteur sans `Items`). Un clic sur une ligne, ou Entrée sous le curseur que ↓/↑ déplacent, la
 * choisit ou la retire et laisse le volet ouvert ; `pick` envoie la sélection dans l'ordre des choix (`SelectedItems`).
 * `SelectMultiple` faux : un choix remplace la sélection et ferme le volet ; fermé, le choix s'affiche en texte simple, et rouvert
 * il sert d'indication à la recherche.
 */
export function ComboBoxView({ id, cell, read, box, rowsOf, selectedOf }: ViewProps) {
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
  // Ligne sous le curseur clavier du volet (cadre pointillé, relevé) ; null avant la première flèche
  const [cursor, setCursor] = useState<string | null>(null);
  // La saisie de recherche est `SearchText` : publiée par le moteur, gardée après la fermeture de la liste
  const search = useField({ cell: cell('SearchText'), target: id, remote: textOf(read('SearchText')), toValue: String });
  const query = search.value;
  const setQuery = (text: string) => search.type(text, 0);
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
  const searchFields = read('SearchFields');
  const listed = Array.isArray(fields) && fields.length > 0 ? ids : [];
  const rowHover = { '--pp-h-bg': cssColor(read('HoverFill')), '--pp-h-color': cssColor(read('HoverColor')) } as CSSProperties;
  const visibleRows = listed.filter((row) => !searchable || !query || comboMatches(items[ids.indexOf(row)], searchFields, query));
  const toggleOpen = () => {
    setCursor(null);
    setOpen(!open);
  };
  // Clavier du volet (relevé) : ↓/↑ déplacent le curseur, Entrée choisit ou retire sa ligne
  const onPanelKey = (e: KeyboardEvent) => {
    const at = cursor === null ? -1 : visibleRows.indexOf(cursor);
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      const next = visibleRows[Math.min(visibleRows.length - 1, Math.max(0, at + (e.key === 'ArrowDown' ? 1 : -1)))];
      if (next !== undefined) setCursor(next);
    } else if (e.key === 'Enter' && cursor !== null && at >= 0) toggle(cursor);
    else return;
    e.preventDefault();
    e.stopPropagation();
  };
  // Choix unique, volet fermé : la valeur en texte simple ; les ✕ des pastilles ne s'affichent que volet ouvert (relevé)
  const plain = !multiple && !shown;
  // Volet ouvert en choix multiple : les pastilles passent à la ligne et le champ grandit, le volet descend (relevé)
  const grows = multiple && shown;
  return (
    <div
      ref={root}
      id={id}
      role="button"
      className={classicHover}
      style={{ ...style, ...(grows ? { height: 'auto', minHeight: box.height } : {}), ...hoverStyle(read, style, false, true) }}
      aria-haspopup="dialog"
      aria-expanded={shown}
      aria-disabled={disabled || undefined}
      aria-label={label || undefined}
      aria-describedby={`${id}-hint`}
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
      <span style={{ flex: 1, minWidth: 0, display: 'flex', alignItems: 'center', gap: 4, overflow: 'hidden', whiteSpace: 'nowrap', flexWrap: grows ? 'wrap' : undefined }}>
        {selected.length === 0 && <span style={{ opacity: 0.6 }}>{placeholder}</span>}
        {plain && selected.map((row) => <span key={row}>{textOfRow(row)}</span>)}
        {!plain && selected.map((row) => (
          <span key={row} style={{ flex: 'none', display: 'inline-flex', alignItems: 'center', gap: 4, padding: '0 6px', background: tagFill, color: tagColor }}>
            {textOfRow(row)}
            {shown && <span
              role="presentation"
              style={{ cursor: 'pointer' }}
              onClick={(e) => {
                e.stopPropagation();
                if (!inert) client.pick(id, selected.filter((r) => r !== row));
              }}
            >
              ×
            </span>}
          </span>
        ))}
      </span>
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: height, display: 'flex', alignItems: 'center', justifyContent: 'center', background: tone(read, 'ChevronBackground', 'ChevronDisabledBackground') }}>
        <svg viewBox="0 0 12 12" width="12" height="12">
          <polygon points="1,3 11,3 6,9" fill={tone(read, 'ChevronFill', 'ChevronDisabledFill')} />
        </svg>
      </span>
      {/* Masquée (hors du nom du bouton), lue quand même comme description */}
      <span id={`${id}-hint`} hidden>{tr`Ouvrez la fenêtre contextuelle pour sélectionner des éléments.`}</span>
      {/* Nombre d'éléments annoncé à l'ouverture (relevé) */}
      <span aria-live="assertive" style={visuallyHidden}>{shown ? tr`Nombre d’éléments : ${visibleRows.length}` : ''}</span>
      {shown && (
        <div
          role="dialog"
          aria-modal="true"
          style={{ position: 'absolute', top: '100%', left: 0, minWidth: '100%', zIndex: 1000, boxSizing: 'border-box', background: '#ffffff', color: '#000000', border: `2px solid ${cssColor(read('BorderColor'))}`, cursor: 'default' }}
          onClick={(e) => e.stopPropagation()}
          onKeyDown={onPanelKey}
        >
          {searchable && (
            <input
              type="text"
              role="searchbox"
              autoFocus
              value={query}
              placeholder={!multiple && selected[0] !== undefined ? textOfRow(selected[0]) : placeholder}
              style={{ width: '100%', boxSizing: 'border-box', padding: 6, border: 0, borderBottom: '1px solid #c8c6c4', outline: 0, font: 'inherit' }}
              onChange={(e) => setQuery(e.target.value)}
            />
          )}
          {/* `Items` vide : volet à pleine hauteur, vide, sans message (relevé) */}
          <div
            ref={(el) => {
              if (el && !searchable && document.activeElement !== el) el.focus();
            }}
            role="listbox"
            tabIndex={-1}
            aria-multiselectable={multiple}
            aria-activedescendant={cursor !== null ? `${id}-row-${cursor}` : undefined}
            style={{ maxHeight: 300, height: ids.length === 0 ? 300 : undefined, overflowY: 'auto', outline: 'none' }}
          >
            {visibleRows.map((row) => {
              const on = isSelected.has(row);
              return (
                <div
                  key={row}
                  id={`${id}-row-${row}`}
                  role="option"
                  aria-selected={on}
                  className="pp-hover"
                  // Survol en `HoverFill`/`HoverColor` ; l'appui ne change rien (relevé : pas de `PressedFill`)
                  style={{ outline: row === cursor ? '1px dotted currentColor' : undefined, outlineOffset: -2, padding: '4px 10px', background: on ? cssColor(read('SelectionFill')) : undefined, color: on ? cssColor(read('SelectionColor')) : undefined, whiteSpace: 'nowrap', cursor: 'pointer', ...rowHover }}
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
