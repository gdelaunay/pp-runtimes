import { describe, expect, it } from 'vitest';
import { formatDate, fromIso, parseDate, toIso } from './date';

// Saisies relevées au player, locale fr-FR (docs/fr/support.md, ModernDatePicker)
const parse = (text: string) => {
  const date = parseDate(text, 'fr-FR');
  return date ? toIso(date) : null;
};

describe('ModernDatePicker : saisie clavier', () => {
  it('formats acceptés', () => {
    expect(parse('15/03/2025')).toBe('2025-03-15');
    expect(parse('2025-04-20')).toBe('2025-04-20');
    expect(parse('16.03.2025')).toBe('2025-03-16');
    expect(parse('17-03-2025')).toBe('2025-03-17');
    expect(parse('5/3/25')).toBe('2025-03-05');
    expect(parse('18 mars 2025')).toBe('2025-03-18');
    expect(parse('samedi 15 mars 2025')).toBe('2025-03-15');
  });

  it('jours et mois qui débordent sont reportés', () => {
    expect(parse('03/15/2025')).toBe('2026-03-03');
    expect(parse('31/02/2025')).toBe('2025-03-03');
  });

  it('refusés', () => {
    expect(parse('abc')).toBeNull();
    expect(parse('15032025')).toBeNull();
  });

  it('affichage au Format, LongAbbreviated par défaut', () => {
    const date = fromIso('2025-03-15')!;
    expect(formatDate(date, undefined, 'fr-FR')).toBe('samedi 15 mars 2025');
    expect(formatDate(date, 'LongAbbreviated', 'fr-FR')).toBe('samedi 15 mars 2025');
    // Relevés : Short garde le mois en lettres, YearMonth sans jour
    expect(formatDate(date, 'Short', 'fr-FR')).toBe('15 mars 2025');
    expect(formatDate(date, 'YearMonth', 'fr-FR')).toBe('mars 2025');
  });
});
