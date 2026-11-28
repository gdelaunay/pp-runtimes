import { describe, expect, it } from 'vitest';
import { cellText, fitColumns } from './onegrid';

describe('Table OneGrid', () => {
  it('largeurs des colonnes : mesures du player', () => {
    // 800, 8 colonnes, sélection multiple : place 800 − 64 − 44
    expect(fitColumns(['s', 'n', 'n', 's', '$', 'D', 'd', 'b'], 692)).toEqual([116, 68, 68, 118, 68, 68, 118, 68]);
    expect(fitColumns(['s', 'n', 'n'], 416)).toEqual([194, 111, 111]);
    expect(fitColumns(['s', 'n', 's', 'n'], 616)).toEqual([195, 113, 195, 113]);
  });

  it('cellules par FieldType', () => {
    expect(cellText('D', '2026-11-01T00:00:00', 'fr-FR')).toBe('01/11/2026');
    expect(cellText('d', '2026-12-15T17:00:00', 'fr-FR')).toBe('15/12/2026 17:00');
    expect(cellText('$', '15000', 'fr-FR')).toBe('15 000,00 €');
    expect(cellText('s', 'abc', 'fr-FR')).toBe('abc');
    expect(cellText('$', '', 'fr-FR')).toBe('');
  });
});
