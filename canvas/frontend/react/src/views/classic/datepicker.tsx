import { useEffect, useMemo, useRef, useState, type CSSProperties } from 'react';
import { classicFocus, focusRing, tabIndex } from '../../a11y';
import { formatDate, fromIso, toIso } from '../../date';
import { useRuntime } from '../../runtime';
import { boxStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { textOf, type ViewProps } from '../view';

const WEEK_START: Record<string, number> = { Sunday: 0, Monday: 1, MondayZero: 1, Tuesday: 2, Wednesday: 3, Thursday: 4, Friday: 5, Saturday: 6 };
const nameOf = (options: Intl.DateTimeFormatOptions, date: Date) => new Intl.DateTimeFormat(undefined, options).format(date);
// Format du champ : `ShortDate` s'affiche en date longue sans jour de semaine (relevé : « 12 novembre 2026 ») ; les autres
// formats ne sont pas relevés
const FIELD: Intl.DateTimeFormatOptions = { day: 'numeric', month: 'long', year: 'numeric' };
const sameDay = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();

/**
 * Sélecteur de date classique (relevé RELEVES-DOM « Classiques restants ») : un `role="button"` nommé « jj/mm/aaaa. Ouvrir le
 * calendrier… » avec un champ en lecture seule (`IsEditable` faux) et une icône sur `IconBackground`. Le calendrier (`role="dialog"`)
 * montre en en-tête la date retenue sur fond `IconBackground`, un mois à flèches, les jours (semaine commençant par `StartOfWeek`,
 * dimanche par défaut) et les boutons OK et Annuler. Cliquer un jour ne change que la date retenue : `SelectedDate` ne bouge, avec
 * `OnChange` s'il a changé, qu'à OK (relevé). Annuler, Échap ou un clic ailleurs ferment sans rien changer.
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
  const root = useRef<HTMLDivElement>(null);
  const visible = open && !inert;

  useEffect(() => {
    if (!visible) return;
    const away = (e: MouseEvent) => !root.current?.contains(e.target as Node) && setOpen(false);
    document.addEventListener('mousedown', away);
    return () => document.removeEventListener('mousedown', away);
  }, [visible]);

  const show = () => {
    const start = selected ?? new Date();
    setPending(start);
    setShown(start);
    setOpen(true);
  };
  const commit = () => {
    setOpen(false);
    const next = toIso(pending);
    if (next === remote) return;
    client.input(cell('SelectedDate'), next);
    client.change(id);
  };

  const first = WEEK_START[word(read('StartOfWeek')) ?? 'Sunday'] ?? 0;
  const startYear = num(read('StartYear')) ?? 1970;
  const endYear = num(read('EndYear')) ?? 2050;
  const month = new Date(shown.getFullYear(), shown.getMonth(), 1);
  const move = (by: number) => {
    const next = new Date(month.getFullYear(), month.getMonth() + by, 1);
    if (next.getFullYear() >= startYear && next.getFullYear() <= endYear) setShown(next);
  };
  const lead = (month.getDay() - first + 7) % 7;
  const count = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  const cells = [...Array<null>(lead).fill(null), ...Array.from({ length: count }, (_, i) => new Date(month.getFullYear(), month.getMonth(), i + 1))];
  const weekdays = Array.from({ length: 7 }, (_, i) => nameOf({ weekday: 'short' }, new Date(2001, 0, 7 + ((first + i) % 7))).replace(/\.$/, ''));

  const accent = cssColor(read('IconBackground'));
  const onAccent = cssColor(read('IconFill'));
  const height = typeof box.height === 'number' ? box.height : 0;
  const text = selected ? nameOf(FIELD, selected) : '';
  const label = `${selected ? formatDate(selected, 'Short') : ''}. Ouvrir le calendrier pour sélectionner une date`;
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
      <input type="text" readOnly disabled={disabled} tabIndex={-1} value={text} aria-hidden="true" style={{ flex: 1, minWidth: 0, border: 0, outline: 0, background: 'transparent', color: 'inherit', font: 'inherit', cursor: 'inherit', padding: 0 }} />
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: height, display: 'flex', alignItems: 'center', justifyContent: 'center', background: tone(read, 'IconBackground', 'DisabledBorderColor') }}>
        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke={tone(read, 'IconFill', 'DisabledFill')} strokeWidth="2">
          <rect x="3" y="5" width="18" height="16" rx="1" />
          <path d="M3 10h18M8 3v4M16 3v4" />
        </svg>
      </span>
      {visible && (
        <div
          role="dialog"
          aria-label="Calendrier"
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
            <button type="button" style={flat} aria-label="Mois précédent" onClick={() => move(-1)}>‹</button>
            <span>{nameOf({ month: 'long', year: 'numeric' }, month)}</span>
            <button type="button" style={flat} aria-label="Mois suivant" onClick={() => move(1)}>›</button>
          </div>
          <table style={{ width: '100%', textAlign: 'center', borderCollapse: 'collapse' }}>
            <thead>
              <tr>{weekdays.map((d) => <th key={d} scope="col" style={{ fontWeight: 'normal', padding: 4 }}>{d}</th>)}</tr>
            </thead>
            <tbody>
              {Array.from({ length: Math.ceil(cells.length / 7) }, (_, w) => (
                <tr key={w}>
                  {Array.from({ length: 7 }, (_, d) => {
                    const day = cells[w * 7 + d];
                    const on = !!day && sameDay(day, pending);
                    return (
                      <td key={d} style={{ padding: 0 }}>
                        {day && (
                          <button type="button" aria-pressed={on} style={{ ...flat, width: '100%', background: on ? accent : 'transparent', color: on ? onAccent : 'inherit' }} onClick={() => setPending(day)}>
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
            <button type="button" style={{ ...flat, padding: '4px 16px' }} onClick={() => setOpen(false)}>Annuler</button>
          </div>
        </div>
      )}
    </div>
  );
}
