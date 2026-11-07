import { describe, expect, it } from 'vitest';
import { cellKey, parseCellKey, rowsSuffix, targetKey, targetOfCellKey } from './keys';

describe('clés de cellule', () => {
  it('contrôle simple', () => {
    expect(parseCellKey('lblTitre.Text')).toEqual({
      instance: null,
      control: 'lblTitre',
      property: 'Text',
      rows: [],
    });
  });

  it('contrôle d un composant', () => {
    expect(parseCellKey('cmpA/lblValeur.Text')).toMatchObject({ instance: 'cmpA', control: 'lblValeur' });
  });

  it('galeries imbriquées : les lignes de l externe à l interne', () => {
    expect(parseCellKey('txtSous.Text#@1#@7')).toMatchObject({ property: 'Text', rows: ['@1', '@7'] });
  });

  it('identité par clé primaire', () => {
    expect(parseCellKey('lblProjet.Text#pptst_ppprojetid=6f1c9b2e-1')).toMatchObject({
      rows: ['pptst_ppprojetid=6f1c9b2e-1'],
    });
  });

  it('aller-retour formatage / lecture', () => {
    for (const key of ['lblNom.Text', 'cmpA/lblValeur.Text', 'txtSous.Text#@1#@7', 'galItems.Height#@3']) {
      const parsed = parseCellKey(key);
      expect(parsed && cellKey({ ...parsed })).toBe(key);
    }
  });

  it('cible d un événement : la clé sans propriété', () => {
    expect(targetOfCellKey('cmpLigne/lblValeur.Text#@2')).toBe('cmpLigne/lblValeur#@2');
    expect(targetKey({ instance: null, control: 'btnOk', rows: ['@3'] })).toBe('btnOk#@3');
    expect(rowsSuffix([])).toBe('');
  });

  it('clés qui ne sont pas des cellules', () => {
    // `App.Theme` en est une : `App` est un élément du protocole.
    for (const key of ['galSous#@1', 'ddStatut', 'Point', '']) expect(parseCellKey(key)).toBeNull();
  });
});
