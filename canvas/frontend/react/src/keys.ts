// Clés du protocole (docs/fr/protocol.md).
// cellule : [instance/]élément.Propriété[#ligne…]  ·  galerie/liste : [instance/]élément[#ligne…]
// Une identité de ligne est opaque : `@n` ou `clé=valeur`. Elle ne contient jamais de `#`.

export interface CellKey {
  instance: string | null;
  control: string;
  property: string;
  rows: string[];
}

export interface TargetKey {
  instance: string | null;
  control: string;
  rows: string[];
}

export function rowsSuffix(rows: string[]): string {
  return rows.length ? rows.map((r) => `#${r}`).join('') : '';
}

export function cellKey(k: TargetKey & { property: string }): string {
  return `${k.instance ? `${k.instance}/` : ''}${k.control}.${k.property}${rowsSuffix(k.rows)}`;
}

export function targetKey(k: TargetKey): string {
  return `${k.instance ? `${k.instance}/` : ''}${k.control}${rowsSuffix(k.rows)}`;
}

export function parseCellKey(key: string): CellKey | null {
  const hash = key.indexOf('#');
  const head = hash < 0 ? key : key.slice(0, hash);
  const rows = hash < 0 ? [] : key.slice(hash + 1).split('#');
  const dot = head.lastIndexOf('.');
  if (dot <= 0 || dot === head.length - 1) return null;
  const path = head.slice(0, dot);
  const slash = path.indexOf('/');
  return {
    instance: slash < 0 ? null : path.slice(0, slash),
    control: slash < 0 ? path : path.slice(slash + 1),
    property: head.slice(dot + 1),
    rows,
  };
}

/** Cible d'un événement `change` / `select` à partir d'une clé de cellule. */
export function targetOfCellKey(key: string): string | null {
  const parsed = parseCellKey(key);
  return parsed ? targetKey(parsed) : null;
}

/**
 * Clé de cellule d'une propriété de la cible : `txtNom` + `Text` → `txtNom.Text`,
 * `cmpA/txt#@1#@7` + `Value` → `cmpA/txt.Value#@1#@7`. L'inverse de `targetOfCellKey`, pour qu'un
 * composant construise ses clés depuis la cible à laquelle il est abonné sans connaître ses
 * morceaux (instance, lignes).
 */
export function cellOfTarget(target: string, property: string): string {
  const hash = target.indexOf('#'); // une identité de ligne ne porte jamais de `#`
  if (hash < 0) return `${target}.${property}`;
  return `${target.slice(0, hash)}.${property}${target.slice(hash)}`;
}
