import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, tabIndex } from '../../a11y';
import { calendarNames, formatDate, fromIso, toIso } from '../../date';
import { locale, tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { textOf, type ViewProps } from '../view';
import { useDismiss } from './popup';

const WEEK_START: Record<string, number> = { Sunday: 0, Monday: 1, MondayZero: 1, Tuesday: 2, Wednesday: 3, Thursday: 4, Friday: 5, Saturday: 6 };
const nameOf = (options: Intl.DateTimeFormatOptions, date: Date) => new Intl.DateTimeFormat(locale(), options).format(date);

// Format du champ (relevé fr-FR) : `ShortDate`, le défaut, « 15 mars 2025 » ; `LongDate` « samedi 15 mars 2025 » ; un motif
// (« dd mmmm yyyy (ddd) » → « 15 mars 2025 (sam) ») s'applique jeton par jeton. Les formats nommés deviennent le motif de la locale
const PATTERN = /yyyy|yy|mmmm|mmm|mm|m|dddd|ddd|dd|d/gi;
const NAMED: Record<string, Intl.DateTimeFormatOptions> = {
  ShortDate: { day: 'numeric', month: 'long', year: 'numeric' },
  LongDate: { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' },
};
const TOKEN: Partial<Record<Intl.DateTimeFormatPartTypes, string>> = { weekday: 'dddd', day: 'd', month: 'mmmm', year: 'yyyy' };

function patternOf(format: string): string {
  const named = NAMED[/^(?:DateTimeFormat\.)?(\w+)$/.exec(format || 'ShortDate')?.[1] ?? ''];
  if (!named) return format;
  // Littéraux entre guillemets : un motif n'y voit aucun jeton
  return new Intl.DateTimeFormat(locale(), named)
    .formatToParts(new Date(2001, 11, 31))
    .map((p) => TOKEN[p.type] ?? `"${p.value}"`)
    .join('');
}

// Motif découpé en jetons et littéraux (entre guillemets ou hors jeton)
function pieces(pattern: string): { token?: string; text?: string }[] {
  return pattern.split(/("[^"]*")/).flatMap((chunk) => {
    if (chunk.startsWith('"')) return [{ text: chunk.slice(1, -1) }];
    const out: { token?: string; text?: string }[] = [];
    let at = 0;
    for (const m of chunk.matchAll(PATTERN)) {
      if (m.index > at) out.push({ text: chunk.slice(at, m.index) });
      out.push({ token: m[0].toLowerCase() });
      at = m.index + m[0].length;
    }
    if (at < chunk.length) out.push({ text: chunk.slice(at) });
    return out;
  });
}

const two = (n: number) => String(n).padStart(2, '0');
// `ddd` sans le point de l'abréviation (relevé : « sam »)
const bare = (s: string) => s.replace(/\.$/, '');

function fieldText(date: Date, format: string): string {
  return pieces(patternOf(format))
    .map(({ token, text }) => {
      switch (token) {
        case undefined: return text;
        case 'yyyy': return String(date.getFullYear());
        case 'yy': return two(date.getFullYear() % 100);
        case 'mmmm': return nameOf({ month: 'long' }, date);
        case 'mmm': return nameOf({ month: 'short' }, date);
        case 'mm': return two(date.getMonth() + 1);
        case 'm': return String(date.getMonth() + 1);
        case 'dddd': return nameOf({ weekday: 'long' }, date);
        case 'ddd': return bare(nameOf({ weekday: 'short' }, date));
        case 'dd': return two(date.getDate());
        default: return String(date.getDate());
      }
    })
    .join('');
}

const fold = (s: string) => bare(s.toLocaleLowerCase().normalize('NFD').replace(/\p{Diacritic}/gu, ''));
const escape = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&').replace(/\s+/g, '\\s+');

// Saisie (`IsEditable`) : acceptée seulement si elle suit le format affiché (relevé : « 15 mars 2025 » oui, « 15/03/2025 »,
// « 2025-03-19 » ou « 6 avr. 2025 » non) ; null sinon
function parseField(text: string, format: string): Date | null {
  const { months, shortMonths, days, shortDays } = calendarNames(locale());
  const names = (list: string[]) => `(${list.map((n) => escape(fold(n))).join('|')})`;
  const group: Record<string, string> = {
    yyyy: '(\\d{4})', yy: '(\\d{2})', mmmm: names(months), mmm: names(shortMonths), dddd: names(days), ddd: names([...shortDays, ...days.map((d) => d.slice(0, 3))]),
  };
  const parts = pieces(patternOf(format));
  const tokens = parts.flatMap((p) => (p.token ? [p.token] : []));
  const regex = parts.map(({ token, text }) => (token ? (group[token] ?? '(\\d{1,2})') : escape(fold(text!)))).join('');
  const match = new RegExp(`^${regex}$`).exec(fold(text.trim()));
  if (!match) return null;
  let year: number | undefined, month: number | undefined, day: number | undefined;
  tokens.forEach((token, i) => {
    const value = match[i + 1]!;
    if (token.startsWith('y')) year = Number(value) + (token === 'yy' ? 2000 : 0);
    else if (token === 'mmmm') month = months.map(fold).indexOf(value) + 1;
    else if (token === 'mmm') month = shortMonths.map(fold).indexOf(value) + 1;
    else if (token.startsWith('m')) month = Number(value);
    else if (token === 'd' || token === 'dd') day = Number(value);
  });
  if (year === undefined || !month || day === undefined) return null;
  const date = new Date(year, month - 1, day);
  return date.getMonth() === month - 1 && date.getDate() === day ? date : null;
}

const DAY: Intl.DateTimeFormatOptions = { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' };
const sameDay = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();
const addDays = (date: Date, by: number) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + by);
// Clavier dans la grille (relevé) : les flèches déplacent la date retenue d'un jour ou d'une semaine
const STEP: Record<string, number> = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 };
const TODAY_FILL = '#e1dfdd';

/**
 * Sélecteur de date classique (relevés du player) : un `role="button"` nommé « jj/mm/aaaa. Ouvrir le calendrier… » avec un champ
 * en lecture seule (`IsEditable` faux) et une icône sur `IconBackground`. Le champ s'écrit selon `Format` ; sans date, l'invite
 * grise « 31 décembre 2001 ». `IsEditable` : la saisie qui suit le format affiché est acceptée (`OnChange`), sinon le texte reste
 * et `SelectedDate` devient blank ; ouvrir le calendrier rétablit alors la dernière date valide. Le calendrier (`role="dialog"`)
 * montre en en-tête la date retenue sur fond `IconBackground`, le mois (flèches et listes Mois et Année, `StartYear`…`EndYear`),
 * les jours (semaine commençant par `StartOfWeek`, jour courant sur fond gris) sur six lignes fixes, et les boutons OK et
 * Annuler. Cliquer un jour ou y aller aux flèches ne change que la date retenue : `SelectedDate` ne bouge, avec `OnChange` s'il a
 * changé, qu'à OK ou Entrée. Annuler, Échap, Tab ou un clic ailleurs ferment sans rien changer.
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
  // Dernière date valide : rétablie à l'ouverture du calendrier après un texte refusé
  const lastValid = useRef<Date | undefined>(selected);
  useEffect(() => {
    if (selected) lastValid.current = selected;
  }, [selected]);
  const grid = useRef<HTMLTableElement>(null);
  const editable = bool(read('IsEditable')) === true;
  const format = word(read('Format')) ?? '';
  const visible = open && !inert;
  const root = useDismiss<HTMLDivElement>(visible, useCallback(() => setOpen(false), []));

  const send = (next: string) => {
    if (next === remote) return;
    client.input(cell('SelectedDate'), next || null);
    client.change(id);
  };
  const show = () => {
    if (draft !== null) {
      setDraft(null);
      if (lastValid.current) send(toIso(lastValid.current));
    }
    const start = lastValid.current ?? new Date();
    setPending(start);
    setShown(start);
    setOpen(true);
  };
  const commit = () => {
    setOpen(false);
    setDraft(null);
    send(toIso(pending));
  };
  // Saisie validée (Entrée, sortie du champ) : acceptée si elle suit le format, sinon `SelectedDate` devient blank
  const validate = () => {
    if (draft === null) return;
    const date = parseField(draft, format);
    if (date) setDraft(null);
    send(date ? toIso(date) : '');
  };

  const first = WEEK_START[word(read('StartOfWeek')) ?? 'Sunday'] ?? 0;
  const startYear = num(read('StartYear')) ?? 1970;
  const endYear = num(read('EndYear')) ?? 2050;
  const inRange = (date: Date) => date.getFullYear() >= startYear && date.getFullYear() <= endYear;
  const month = new Date(shown.getFullYear(), shown.getMonth(), 1);
  // Mois voisin, tant que son année reste dans `StartYear`…`EndYear` (la flèche est grisée au-delà)
  const neighbour = (by: number) => {
    const next = new Date(month.getFullYear(), month.getMonth() + by, 1);
    return inRange(next) ? next : null;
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
  const weekdays = Array.from({ length: 7 }, (_, i) => bare(nameOf({ weekday: 'short' }, new Date(2001, 0, 7 + ((first + i) % 7)))));
  const today = new Date();

  // Le jour retenu a le focus : à l'ouverture (relevé) et quand les flèches le déplacent
  useEffect(() => {
    if (visible) grid.current?.querySelector<HTMLElement>('[aria-pressed="true"]')?.focus();
  }, [visible, pending]);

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
  const list: CSSProperties = { font: 'inherit', color: 'inherit', background: 'transparent', border: 0, cursor: 'pointer' };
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
            {/* Listes Mois et Année (relevé DOM : deux combobox, « Year » de 1970 à 2050) */}
            <span>
              <select aria-label={tr`Mois`} style={list} value={month.getMonth()} onChange={(e) => setShown(new Date(month.getFullYear(), Number(e.target.value), 1))}>
                {calendarNames(locale()).months.map((name, i) => <option key={i} value={i}>{name}</option>)}
              </select>
              <select aria-label={tr`Année`} style={list} value={month.getFullYear()} onChange={(e) => setShown(new Date(Number(e.target.value), month.getMonth(), 1))}>
                {Array.from({ length: Math.max(0, endYear - startYear + 1) }, (_, i) => startYear + i).map((year) => <option key={year} value={year}>{year}</option>)}
              </select>
            </span>
            <button type="button" style={{ ...flat, opacity: neighbour(1) ? 1 : 0.3 }} aria-label={tr`Mois suivant`} disabled={!neighbour(1)} onClick={() => move(1)}>›</button>
          </div>
          <table
            ref={grid}
            style={{ width: '100%', textAlign: 'center', borderCollapse: 'collapse' }}
            onKeyDown={(e) => {
              const step = STEP[e.key];
              if (step !== undefined) {
                const next = addDays(pending, step);
                if (inRange(next)) {
                  setPending(next);
                  setShown(next);
                }
              } else if (e.key === 'Enter') commit();
              else if (e.key === 'Tab') setOpen(false);
              else return;
              if (e.key !== 'Tab') e.preventDefault();
              e.stopPropagation();
            }}
          >
            <thead>
              <tr>{weekdays.map((d) => <th key={d} scope="col" style={{ fontWeight: 'normal', padding: 4 }}>{d}</th>)}</tr>
            </thead>
            <tbody>
              {Array.from({ length: 6 }, (_, w) => (
                <tr key={w}>
                  {Array.from({ length: 7 }, (_, d) => {
                    const day = cells[w * 7 + d];
                    const on = !!day && sameDay(day, pending);
                    const fill = on ? accent : day && sameDay(day, today) ? TODAY_FILL : 'transparent';
                    return (
                      <td key={d} style={{ padding: 0 }}>
                        {day && (
                          <button type="button" tabIndex={on ? 0 : -1} aria-pressed={on} aria-label={nameOf(DAY, day)} style={{ ...flat, width: '100%', background: fill, color: on ? onAccent : 'inherit' }} onClick={() => setPending(day)}>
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
