import type { CSSProperties, ReactNode } from 'react';
import { isError, type Value } from '../protocol';
import type { Target } from '../runtime';

/**
 * Ce que reçoit une vue : la cible du contrôle (son `id` DOM et sa cible d'événements), son nom, sa
 * boîte, ses enfants rendus — et les accesseurs bornés à cette cible, que `ControlNode` tient de son
 * `useTarget(id)`.
 *
 * Ni `instance` ni `rows` : une vue n'a pas de quoi fabriquer la clé d'un autre contrôle, la lecture
 * hors de sa cible est structurellement impossible (règle dans `docs/fr/frontend/state.md`).
 */
export interface ViewProps extends Target {
  /** Cible du contrôle (`[instance/]nom[#ligne…]`) : identifiant DOM et cible des événements. */
  id: string;
  /** Nom Power Apps du contrôle. */
  name: string;
  box: CSSProperties;
  children?: ReactNode;
  /** Galerie : le contenu d'une ligne (ses contrôles, avec l'identité de la ligne dans leurs cibles). */
  template?: (row: string) => ReactNode;
  /** Variante du YAML : galerie (`VariableHeight`, `BrowseLayout_Flexible_*` : hauteur flexible), colonne de grille (`Button`, `Boolean`…). */
  variant?: string | null;
  /** `MetadataKey` du YAML (cartes générées : `FieldName`, `FieldValue`, `ErrorMessage`, `FieldRequired`). */
  metadataKey?: string | null;
}

/** Texte affiché d'une valeur publiée ; une formule en échec se voit, ne se tait pas. */
export function textOf(v: Value | undefined): string {
  if (isError(v)) return `⚠ ${v.error}`;
  if (v === undefined || v === null) return '';
  return typeof v === 'string' ? v : String(v);
}

/**
 * Position d'une identité de ligne dans la liste publiée : une map construite une fois par rendu, pas une
 * recherche par sélection (`indexOf`), qui serait imbriquée pour une liste à choix multiple.
 */
export function rowIndexOf(ids: string[]): (id: string) => number {
  const map = new Map(ids.map((id, i) => [id, i]));
  return (id) => map.get(id) ?? -1;
}

/**
 * Libellé d'une ligne de `Items` sans `ItemDisplayText` (`Breadcrumb`) : la colonne `Value`, sinon la première
 * colonne scalaire.
 */
export function itemText(row: unknown): string {
  if (row === null || row === undefined || typeof row !== 'object') return String(row ?? '');
  const rec = row as Record<string, unknown>;
  if ('Value' in rec && (typeof rec.Value === 'string' || typeof rec.Value === 'number')) return String(rec.Value);
  const first = Object.values(rec).find((v) => typeof v === 'string' || typeof v === 'number' || typeof v === 'boolean');
  return first !== undefined ? String(first) : '';
}

/**
 * Texte d'une option de liste moderne : l'`ItemDisplayText` que le moteur publie par ligne (canal `texts`). Pas de
 * repli sur une colonne : un libellé blank ou en erreur s'affiche vide, comme au player.
 */
export function optionText(texts: string[] | undefined, i: number): string {
  return texts?.[i] ?? '';
}
