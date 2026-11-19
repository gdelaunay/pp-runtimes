import { locale as pageLocale } from './i18n';

/**
 * Dates des sélecteurs de date, à la locale de la page (i18n) par défaut.
 * Relevé fr-FR (docs/fr/support.md) : saisie jj/mm/aaaa ou aaaa-mm-jj, séparateurs `/ . -` ou espace, mois en
 * toutes lettres, année sur 2 chiffres en 20xx ; jours et mois qui débordent reportés (`31/02` → 3 mars),
 * comme un `Date` JS.
 */

type Part = 'day' | 'month' | 'year';

/** Ordre jour/mois/année de la locale. */
function order(locale: string): Part[] {
  return new Intl.DateTimeFormat(locale)
    .formatToParts(new Date(2001, 11, 31))
    .map((p) => p.type)
    .filter((t): t is Part => t === 'day' || t === 'month' || t === 'year');
}

const fold = (s: string) => s.toLocaleLowerCase().normalize('NFD').replace(/\p{Diacritic}/gu, '').replace(/\.$/, '');

function names(locale: string, options: Intl.DateTimeFormatOptions, count: number, at: (i: number) => Date): string[] {
  const format = new Intl.DateTimeFormat(locale, options);
  return Array.from({ length: count }, (_, i) => format.format(at(i)));
}

const monthAt = (i: number) => new Date(2001, i, 1);
const dayAt = (i: number) => new Date(2001, 0, 7 + i); // 7 janvier 2001 : un dimanche

/** Noms des mois et des jours de la locale, pour le calendrier et l'analyse. */
export function calendarNames(locale = pageLocale()) {
  return {
    months: names(locale, { month: 'long' }, 12, monthAt),
    shortMonths: names(locale, { month: 'short' }, 12, monthAt),
    days: names(locale, { weekday: 'long' }, 7, dayAt),
    shortDays: names(locale, { weekday: 'narrow' }, 7, dayAt),
  };
}

function build(year: number, month: number, day: number): Date {
  const date = new Date(2000, 0, 1);
  date.setFullYear(year < 100 ? 2000 + year : year, month - 1, day);
  return date;
}

/** Texte tapé → date, ou `null` si refusé. */
export function parseDate(text: string, locale = pageLocale()): Date | null {
  const iso = /^\s*(\d{4})-(\d{1,2})-(\d{1,2})\s*$/.exec(text);
  if (iso) return build(Number(iso[1]), Number(iso[2]), Number(iso[3]));

  const { months, shortMonths, days, shortDays } = calendarNames(locale);
  const monthNames = [...months, ...shortMonths].map(fold);
  const dayNames = new Set([...days, ...shortDays].map(fold));
  const tokens = text.split(/[\s/.,-]+/).filter((t) => t && !dayNames.has(fold(t)));
  if (tokens.length !== 3) return null;

  let month: number | undefined;
  const numbers: number[] = [];
  for (const token of tokens) {
    if (/^\d+$/.test(token)) numbers.push(Number(token));
    else {
      const i = monthNames.indexOf(fold(token));
      if (i < 0 || month !== undefined) return null;
      month = (i % 12) + 1;
    }
  }

  const parts = order(locale);
  if (month !== undefined) {
    const [first, second] = parts.filter((p) => p !== 'month');
    const value = { [first!]: numbers[0], [second!]: numbers[1] } as Record<Part, number>;
    return build(value.year, month, value.day);
  }
  const value = Object.fromEntries(parts.map((p, i) => [p, numbers[i]])) as Record<Part, number>;
  return build(value.year, value.month, value.day);
}

const FORMATS: Record<string, Intl.DateTimeFormatOptions> = {
  // Relevés fr-FR : « samedi 15 mars 2025 », « 15 mars 2025 » (le mois en lettres), « mars 2025 »
  LongAbbreviated: { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' },
  Short: { day: 'numeric', month: 'long', year: 'numeric' },
  YearMonth: { month: 'long', year: 'numeric' },
  // Date courte en chiffres (nom du bouton du DatePicker classique), hors enum
  Numeric: { day: '2-digit', month: '2-digit', year: 'numeric' },
};

/** Date → texte du champ d'après `Format` (enum `DatePickerFormat`). */
export function formatDate(date: Date, format: string | undefined, locale = pageLocale()): string {
  return new Intl.DateTimeFormat(locale, FORMATS[format ?? ''] ?? FORMATS.LongAbbreviated).format(date);
}

/** Date publiée par le moteur (`yyyy-MM-dd`, ou ISO complet) → date locale. */
export function fromIso(text: string): Date | undefined {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(text);
  return m ? build(Number(m[1]), Number(m[2]), Number(m[3])) : undefined;
}

/** Date locale → `yyyy-MM-dd` pour le moteur. */
export function toIso(date: Date): string {
  const pad = (n: number, w = 2) => String(n).padStart(w, '0');
  return `${pad(date.getFullYear(), 4)}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
