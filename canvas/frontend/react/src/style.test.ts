import { describe, expect, it } from 'vitest';
import { buttonCursor, chromeStyle, cssColor, fieldCursor, hoverStyle, num, textStyle, word } from './style';

describe('couleurs publiées', () => {
  it('#rrggbbaa → CSS', () => {
    expect(cssColor('#ffffffff')).toBe('rgb(255,255,255)');
    expect(cssColor('#0f6cbdff')).toBe('rgb(15,108,189)');
    expect(cssColor('#00000000')).toBe('rgba(0,0,0,0)');
    expect(cssColor('#ff000080')).toBe('rgba(255,0,0,0.5019607843137255)');
  });

  it('une valeur qui n est pas une couleur ne rend rien', () => {
    for (const v of ['#fff', 'rouge', null, undefined, 3, { error: 'x' }, true]) {
      expect(cssColor(v as never)).toBeUndefined();
    }
  });
});

describe('styles venus des propriétés publiées', () => {
  const read = (values: Record<string, unknown>) => (property: string) => values[property] as never;

  it('texte', () => {
    const style = textStyle(
      read({ Color: '#000000ff', Font: 'Segoe UI', Size: 21, FontWeight: 'Semibold', Align: 'Center', Italic: true }),
    );
    expect(style).toMatchObject({
      color: 'rgb(0,0,0)',
      fontFamily: 'Segoe UI',
      fontSize: '21pt',
      fontWeight: '600',
      textAlign: 'center',
      fontStyle: 'italic',
    });
  });

  it('poids inconnu et texte sans taille', () => {
    expect(textStyle(read({ FontWeight: 'ExtraBold' })).fontWeight).toBe('400');
    expect(textStyle(read({})).fontSize).toBeUndefined();
  });

  it('Size et FontWeight effacés (blank) : 10pt et Regular, comme au player', () => {
    const style = textStyle(read({ Size: null, FontWeight: null }));
    expect(style.fontSize).toBe('10pt');
    expect(style.fontWeight).toBe('400');
  });

  it('bordure et fond, selon DisplayMode', () => {
    const edit = chromeStyle(read({ Fill: '#0f6cbdff', Color: '#ffffffff', BorderColor: '#000000ff', BorderThickness: 2 }));
    expect(edit.background).toBe('rgb(15,108,189)');
    expect(edit.borderStyle).toBe('solid');
    expect(edit.borderWidth).toBe(2);

    const disabled = chromeStyle(
      read({ Fill: '#0f6cbdff', DisabledFill: '#f4f4f4ff', Color: '#ffffffff', DisabledColor: '#a6a6a6ff', DisplayMode: 'Disabled' }),
    );
    expect(disabled.background).toBe('rgb(244,244,244)');
    expect(disabled.color).toBe('rgb(166,166,166)');

    // View (relevé) : couleurs normales, pas d'atténuation, bordure non dessinée
    const view = chromeStyle(read({ Fill: '#0f6cbdff', Color: '#ffffffff', BorderColor: '#000000ff', BorderThickness: 2, DisplayMode: 'View' }));
    expect(view.borderStyle).toBe('hidden');
    expect(view.background).toBe('rgb(15,108,189)');
    expect(view.color).toBe('rgb(255,255,255)');
    expect(view.opacity).toBeUndefined();

    expect(chromeStyle(read({ BorderThickness: 0 })).borderStyle).toBe('hidden');
    expect(chromeStyle(read({ BorderStyle: 'None', BorderThickness: 3 })).borderStyle).toBe('hidden');
    expect(chromeStyle(read({ BorderStyle: 'Dashed', BorderThickness: 3 })).borderStyle).toBe('dashed');
    expect(chromeStyle(read({ BorderStyle: 'Dotted', BorderThickness: 3 })).borderStyle).toBe('dotted');
  });

  it('curseurs des classiques (relevé dans le player)', () => {
    // Le bouton garde `pointer` dans les trois modes, son `<button>` natif `disabled` compris ; le champ n'a `text` qu'en
    // `Edit`. `not-allowed` n'existe que sur les modernes en `Disabled` (non rendus)
    expect(buttonCursor.cursor).toBe('pointer');
    expect(fieldCursor(read({})).cursor).toBe('text');
    expect(fieldCursor(read({ DisplayMode: 'View' })).cursor).toBe('default');
    expect(fieldCursor(read({ DisplayMode: 'Disabled' })).cursor).toBe('default');
    expect(chromeStyle(read({ DisplayMode: 'Disabled' })).cursor).toBeUndefined();
  });

  it('bornes et enums', () => {
    expect(num(21)).toBe(21);
    expect(num(Number.NaN)).toBeUndefined();
    expect(num('21')).toBeUndefined();
    expect(word('Edit')).toBe('Edit');
    expect(word({ error: 'x' })).toBeUndefined();
  });
});

describe('survol et appui', () => {
  const read = (values: Record<string, unknown>) => (property: string) => values[property] as never;
  const props = { Fill: '#0f6cbdff', HoverFill: '#6a5917ff', PressedFill: '#3d3413ff', PressedBorderColor: '#3d3413ff', Color: '#ffffffff' };

  it('Hover* et Pressed* en variables, l état normal en repli', () => {
    const style = chromeStyle(read(props));
    expect(hoverStyle(read(props), style)).toEqual({
      '--pp-n-bg': 'rgb(15,108,189)',
      '--pp-n-color': 'rgb(255,255,255)',
      '--pp-h-bg': 'rgb(106,89,23)',
      '--pp-p-bg': 'rgb(61,52,19)',
      '--pp-p-border': 'rgb(61,52,19)',
    });
  });

  it('rien ne change en View ni en Disabled', () => {
    for (const DisplayMode of ['View', 'Disabled']) {
      const r = read({ ...props, DisplayMode });
      expect(Object.keys(hoverStyle(r, chromeStyle(r))).every((k) => k.startsWith('--pp-n-'))).toBe(true);
    }
    expect(Object.keys(hoverStyle(read(props), {}, true))).toEqual([]);
  });
});
