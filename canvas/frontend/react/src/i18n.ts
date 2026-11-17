// Une locale pour toute la page, décidée par le navigateur : fr-FR si sa première langue est le français, en-US sinon.
// Le moteur applique la même règle à la même liste (Accept-Language) : textes, dates et nombres des deux côtés concordent.
// Textes du front en français (langue de référence, écrits dans le code) ou en anglais (en.json).
// tr`texte ${a}` : la clé est le texte français, valeurs remplacées par {0}, {1}… ; texte absent de en.json : français.
// Les textes des contrôles relevés sur le player (« Aucun élément à afficher »…) n'en font pas partie : ils suivent l'app.
import en from './en.json';

const catalog: Record<string, string> = en;

export const french = (): boolean => /^fr\b/i.test(globalThis.navigator?.language ?? 'fr');

/** Locale des dates et des nombres affichés : jamais celle de l'interface du navigateur (`Intl` sans locale). */
export const locale = (): 'fr-FR' | 'en-US' => (french() ? 'fr-FR' : 'en-US');

export function tr(strings: TemplateStringsArray, ...values: unknown[]): string {
  const text = french() ? undefined : catalog[strings.reduce((key, s, i) => key + `{${i - 1}}` + s)];
  return text
    ? text.replace(/\{(\d+)\}/g, (_, i: string) => String(values[Number(i)]))
    : strings.reduce((out, s, i) => out + String(values[i - 1]) + s);
}
