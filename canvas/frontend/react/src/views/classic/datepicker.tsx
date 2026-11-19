import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, tabIndex } from '../../a11y';
import { formatDate, fromIso, parseDate, toIso } from '../../date';
import { locale, tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { textOf, type ViewProps } from '../view';
import { useDismiss } from './popup';

const WEEK_START: Record<string, number> = { Sunday: 0, Monday: 1, MondayZero: 1, Tuesday: 2, Wednesday: 3, Thursday: 4, Friday: 5, Saturday: 6 };
const nameOf = (options: Intl.DateTimeFormatOptions, date: Date) => new Intl.DateTimeFormat(locale(), options).format(date);
// Format du champ (relevé fr-FR et en-US) : `ShortDate`, le défaut, s'affiche « 12/11/2026 » (« 11/12/2026 ») ; `LongDate`
// « jeudi 12 novembre 2026 » ; un motif (« dd/mm/yyyy » → « 12/11/2026 ») s'applique jeton par jeton
const FIELD: Intl.DateTimeFormatOptions = { day: 'numeric', month: 'numeric', year: 'numeric' };
const PATTERN = /yyyy|yy|mmmm|mmm|mm|m|dddd|ddd|dd|d/gi;
const NAMED = /^(?:DateTimeFormat\.)?(ShortDate|LongDate)$/;

function fieldText(date: Date, format: string): string {
  const named = NAMED.exec(format)?.[1] ?? (format === '' ? 'ShortDate' : undefined);
  if (named === 'LongDate') return formatDate(date, 'LongAbbreviated');
  if (named) return nameOf(FIELD, date);
  const two = (n: number) => String(n).padStart(2, '0');
  return format.replace(PATTERN, (token) => {
    switch (token.toLowerCase()) {
      case 'yyyy': return String(date.getFullYear());
      case 'yy': return two(date.getFullYear() % 100);
      case 'mmmm': return nameOf({ month: 'long' }, date);
      case 'mmm': return nameOf({ month: 'short' }, date);
      case 'mm': return two(date.getMonth() + 1);
      case 'm': return String(date.getMonth() + 1);
      case 'dddd': return nameOf({ weekday: 'long' }, date);
      case 'ddd': return nameOf({ weekday: 'short' }, date);
      case 'dd': return two(date.getDate());
      default: return String(date.getDate());
    }
  });
}

// Saisie suivant le `Format` : null si elle ne le suit pas. Un motif numérique se lit jeton par jeton, les autres formats
// comme la saisie du sélecteur moderne
function parseField(text: string, format: string): Date | null {
  if (NAMED.test(format) || format === '') return parseDate(text);
  const tokens = format.match(PATTERN) ?? [];
  const pattern = format.replace(/[.*+?^${}()|[\]\\]/g, '\\$&').replace(PATTERN, (t) => (/^(?:yyyy)$/i.test(t) ? '(\\d{4})' : '(\\d{1,2})'));
  const match = new RegExp(`^${pattern}$`).exec(text.trim());
  if (!match || tokens.some((t) => /^(?:mmmm|mmm|dddd|ddd)$/i.test(t))) return null;
  const part = (kind: string) => {
    const i = tokens.findIndex((t) => t.toLowerCase().startsWith(kind));
    return i < 0 ? undefined : Number(match[i + 1]);
  };
  const [year, month, day] = [part('y'), part('m'), part('d')];
  if (year === undefined || month === undefined || day === undefined) return null;
  const date = new Date(year < 100 ? 2000 + year : year, month - 1, day);
  return date.getMonth() === month - 1 && date.getDate() === day ? date : null;
}

// Liste des années (relevé) : `StartYear`…`EndYear`, une vingtaine visibles avec ascenseur, l'année courante sur fond gris ;
// ↑/↓ d'une année, PageUp/PageDown de 19, Home/End aux bornes, Entrée (ou clic) applique l'année au mois affiché. Hauteur
// des lignes supposée.
const YEAR_ROW = 20;
const YEAR_PAGE = 19;

interface YearListProps {
  first: number;
  last: number;
  cursor: number;
  current: number;
  onMove: (year: number) => void;
  onPick: (year: number) => void;
}

function YearList({ first, last, cursor, current, onMove, onPick }: YearListProps) {
  const list = useRef<HTMLDivElement>(null);
  const clamp = (year: number) => Math.min(last, Math.max(first, year));
  useEffect(() => list.current?.focus(), []);
  // Le curseur reste visible
  useEffect(() => {
    const row = list.current?.querySelector<HTMLElement>(`[data-year="${cursor}"]`);
    row?.scrollIntoView?.({ block: 'nearest' });
  }, [cursor]);
  const keys: Record<string, () => number> = {
    ArrowUp: () => cursor - 1,
    ArrowDown: () => cursor + 1,
    PageUp: () => cursor - YEAR_PAGE,
    PageDown: () => cursor + YEAR_PAGE,
    Home: () => first,
    End: () => last,
  };
  return (
    <div
      ref={list}
      role="listbox"
      aria-label={tr`Année`}
      aria-activedescendant={`year-${cursor}`}
      tabIndex={0}
      style={{ height: YEAR_ROW * 20, overflowY: 'auto', outline: 'none' }}
      onKeyDown={(e) => {
        const to = keys[e.key];
        if (to) onMove(clamp(to()));
        else if (e.key === 'Enter') onPick(cursor);
        else return;
        e.preventDefault();
        e.stopPropagation();
      }}
    >
      {Array.from({ length: Math.max(0, last - first + 1) }, (_, i) => first + i).map((year) => (
        <div
          key={year}
          id={`year-${year}`}
          data-year={year}
          role="option"
          aria-selected={year === cursor}
          style={{ height: YEAR_ROW, lineHeight: `${YEAR_ROW}px`, textAlign: 'center', cursor: 'pointer', background: year === current ? '#e1dfdd' : undefined, outline: year === cursor ? '1px dotted currentColor' : undefined, outlineOffset: -1 }}
          onClick={() => onPick(year)}
        >
          {year}
        </div>
      ))}
    </div>
  );
}

const DAY: Intl.DateTimeFormatOptions = { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' };
const sameDay = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();

/**
 * Sélecteur de date classique (relevé du player « Classiques restants ») : un `role="button"` nommé « jj/mm/aaaa. Ouvrir le
 * calendrier… » avec un champ en lecture seule (`IsEditable` faux) et une icône sur `IconBackground`. Le champ s'écrit selon
 * `Format` ; sans date, l'invite grise « 31/12/2001 ». `IsEditable` : la saisie qui suit le `Format` est acceptée (`OnChange`),
 * sinon le texte reste et `SelectedDate` devient blank. Le calendrier (`role="dialog"`) montre en en-tête la date retenue sur fond
 * `IconBackground`, un mois à flèches (grisées aux bornes `StartYear`/`EndYear`), les jours (semaine commençant par
 * `StartOfWeek`, dimanche par défaut, pas de jours des mois voisins, nommés par leur date complète) sur six lignes fixes, et les boutons OK
 * et Annuler. Cliquer un jour ne change que la date retenue : `SelectedDate` ne bouge, avec `OnChange` s'il a changé, qu'à OK
 * (relevé). Annuler, Échap ou un clic ailleurs ferment sans rien changer.
 */
export function DatePickerView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const remote = textOf(read('SelectedDate'));
  const selected = useMemo(() => fromIso(remote), [remote]);
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const [open, setOpen] = useState(false);
  const [pending, setPending] = useState<Date>(new Date());
  const [shown, setShown] = useState<Date>(new Date());
  // Texte tapé (`IsEditable`) tant qu'il n'est pas validé ; refusé, il reste affiché
  const [draft, setDraft] = useState<string | null>(null);
  // Liste des années ouverte : l'année sous le curseur clavier ; null fermée
  const [years, setYears] = useState<number | null>(null);
  const editable = bool(read('IsEditable')) === true;
  const format = word(read('Format')) ?? '';
  const visible = open && !inert;
  const root = useDismiss<HTMLDivElement>(visible, useCallback(() => setOpen(false), []));

  const show = () => {
    const start = selected ?? new Date();
    setPending(start);
    setShown(start);
    setYears(null);
    setOpen(true);
  };
  const commit = () => {
    setOpen(false);
    const next = toIso(pending);
    setDraft(null);
    if (next === remote) return;
    client.input(cell('SelectedDate'), next);
    client.change(id);
  };
  // Saisie validée (Entrée, sortie du champ) : acceptée si elle suit le `Format`, sinon `SelectedDate` devient blank
  const validate = () => {
    if (draft === null) return;
    const date = parseField(draft, format);
    const next = date ? toIso(date) : '';
    if (date) setDraft(null);
    if (next === remote) return;
    client.input(cell('SelectedDate'), next || null);
    client.change(id);
  };

  const first = WEEK_START[word(read('StartOfWeek')) ?? 'Sunday'] ?? 0;
  const startYear = num(read('StartYear')) ?? 1970;
  const endYear = num(read('EndYear')) ?? 2050;
  const month = new Date(shown.getFullYear(), shown.getMonth(), 1);
  // Mois voisin, tant que son année reste dans `StartYear`…`EndYear` (la flèche est grisée au-delà)
  const neighbour = (by: number) => {
    const next = new Date(month.getFullYear(), month.getMonth() + by, 1);
    return next.getFullYear() >= startYear && next.getFullYear() <= endYear ? next : null;
  };
  const move = (by: number) => {
    const next = neighbour(by);
    if (next) setShown(next);
  };
  const lead = (month.getDay() - first + 7) % 7;
  const count = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  // Six lignes de semaines toujours : le bas du calendrier ne bouge pas d'un mois à l'autre
  const cells = [...Array<null>(lead).fill(null), ...Array.from({ length: count }, (_, i) => new Date(month.getFullYear(), month.getMonth(), i + 1))];
  while (cells.length < 42) cells.push(null);
  const weekdays = Array.from({ length: 7 }, (_, i) => nameOf({ weekday: 'short' }, new Date(2001, 0, 7 + ((first + i) % 7))).replace(/\.$/, ''));

  const accent = cssColor(read('IconBackground'));
  const onAccent = cssColor(read('IconFill'));
  const text = draft ?? (selected ? fieldText(selected, format) : '');
  const hint = tr`Ouvrir le calendrier pour sélectionner une date`;
  const label = selected ? `${formatDate(selected, 'Numeric')}. ${hint}` : hint;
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
  const flat: CSSProperties = { border: 0, background: 'transparent', color: 'inherit', font: 'inherit', cursor: 'pointer', padding: 4 };
  const toggle = () => (open ? setOpen(false) : show());
  return (
    <div
      ref={root}
      id={id}
      role="button"
      className={classicFocus}
      style={style}
      aria-label={label}
      aria-haspopup="dialog"
      aria-expanded={visible}
      aria-disabled={disabled || undefined}
      lang={word(read('ContentLanguage')) || undefined}
      title={textOf(read('Tooltip')) || undefined}
      tabIndex={disabled ? -1 : tabIndex(read)}
      onClick={() => !inert && toggle()}
      onKeyDown={(e) => {
        if (e.key === 'Escape') setOpen(false);
        else if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget && !inert) {
          e.preventDefault();
          toggle();
        }
      }}
    >
      <input
        type="text"
        readOnly={!editable}
        disabled={disabled}
        tabIndex={-1}
        value={text}
        placeholder={fieldText(new Date(2001, 11, 31), format)}
        aria-hidden="true"
        style={{ flex: 1, minWidth: 0, border: 0, outline: 0, background: 'transparent', color: 'inherit', font: 'inherit', cursor: 'inherit', padding: 0 }}
        onChange={(e) => setDraft(e.target.value)}
        onBlur={validate}
        onKeyDown={(e) => {
          if (e.key === 'Enter') validate();
          e.stopPropagation();
        }}
        onClick={editable ? (e) => e.stopPropagation() : undefined}
      />
      {/* Icône de 34 de large, quelle que soit la hauteur (relevé DOM, comme le chevron du DropDown) */}
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: 34, display: 'flex', alignItems: 'center', justifyContent: 'center', background: tone(read, 'IconBackground', 'DisabledBorderColor') }}>
        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke={tone(read, 'IconFill', 'DisabledFill')} strokeWidth="2">
          <rect x="3" y="5" width="18" height="16" rx="1" />
          <path d="M3 10h18M8 3v4M16 3v4" />
        </svg>
      </span>
      {visible && (
        <div
          role="dialog"
          aria-label={tr`Calendrier`}
          style={{ position: 'absolute', top: '100%', left: 0, zIndex: 1000, width: 350, boxSizing: 'border-box', background: '#ffffff', color: '#000000', border: `2px solid ${cssColor(read('BorderColor'))}`, cursor: 'default' }}
          onClick={(e) => e.stopPropagation()}
        >
          <div style={{ background: accent, color: onAccent, padding: 12, lineHeight: 1.2 }}>
            <div>{nameOf({ weekday: 'long' }, pending)}</div>
            <div>{nameOf({ month: 'long' }, pending)}</div>
            <div style={{ fontSize: 32 }}>{pending.getDate()}</div>
            <div>{pending.getFullYear()}</div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: 8 }}>
            <button type="button" style={{ ...flat, opacity: neighbour(-1) ? 1 : 0.3 }} aria-label={tr`Mois précédent`} disabled={!neighbour(-1)} onClick={() => move(-1)}>‹</button>
            <span>
              {nameOf({ month: 'long' }, month)}{' '}
              <button
                type="button"
                style={flat}
                aria-haspopup="listbox"
                aria-expanded={years !== null}
                onClick={() => setYears(years === null ? month.getFullYear() : null)}
                onKeyDown={(e) => {
                  // Entrée sur l'année, liste fermée : ferme tout le calendrier (relevé)
                  if (e.key === 'Enter' && years === null) {
                    e.preventDefault();
                    e.stopPropagation();
                    setOpen(false);
                  }
                }}
              >
                {month.getFullYear()}
              </button>
            </span>
            <button type="button" style={{ ...flat, opacity: neighbour(1) ? 1 : 0.3 }} aria-label={tr`Mois suivant`} disabled={!neighbour(1)} onClick={() => move(1)}>›</button>
          </div>
          {years !== null && (
            <YearList
              first={startYear}
              last={endYear}
              cursor={years}
              current={new Date().getFullYear()}
              onMove={setYears}
              onPick={(year) => {
                setShown(new Date(year, month.getMonth(), 1));
                setYears(null);
              }}
            />
          )}
          <table hidden={years !== null} style={{ width: '100%', textAlign: 'center', borderCollapse: 'collapse' }}>
            <thead>
              <tr>{weekdays.map((d) => <th key={d} scope="col" style={{ fontWeight: 'normal', padding: 4 }}>{d}</th>)}</tr>
            </thead>
            <tbody>
              {Array.from({ length: 6 }, (_, w) => (
                <tr key={w}>
                  {Array.from({ length: 7 }, (_, d) => {
                    const day = cells[w * 7 + d];
                    const on = !!day && sameDay(day, pending);
                    return (
                      <td key={d} style={{ padding: 0 }}>
                        {day && (
                          <button type="button" aria-pressed={on} aria-label={nameOf(DAY, day)} style={{ ...flat, width: '100%', background: on ? accent : 'transparent', color: on ? onAccent : 'inherit' }} onClick={() => setPending(day)}>
                            {day.getDate()}
                          </button>
                        )}
                      </td>
                    );
                  })}
                </tr>
              ))}
            </tbody>
          </table>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, padding: 8 }}>
            <button type="button" style={{ ...flat, background: accent, color: onAccent, padding: '4px 16px' }} onClick={commit}>OK</button>
            <button type="button" style={{ ...flat, padding: '4px 16px' }} onClick={() => setOpen(false)}>{tr`Annuler`}</button>
          </div>
        </div>
      )}
    </div>
  );
}
