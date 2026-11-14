import { createContext, useContext, type CSSProperties } from 'react';
import { boxStyle, word } from '../../style';
import type { ViewProps } from '../view';

/**
 * Mode du formulaire englobant, pour le rendu de ses descendants. Les propriétés publiées des cartes et de leurs contrôles
 * restent celles du mode Edit (relevé : `DisplayMode` et `Visible` lus de l'extérieur ne changent pas en View) ; le rendu, lui,
 * suit le mode du formulaire — c'est le contexte que le player applique à sa couche de rendu.
 */
const FormModeContext = createContext<string | null>(null);
export const useFormMode = () => useContext(FormModeContext);

/**
 * Formulaire classique (relevé du player « Form / DataCard ») : conteneur `display: block`, cartes en position absolue
 * (pas de grille CSS), sans rôle ni nom accessible. Sans `Item` hors mode New, les cartes ne sont pas rendues (leur géométrie
 * publiée est blank) : « Aucun élément à afficher » quand le formulaire n'a pas de formule `Item` (publié en texte vide),
 * « Obtention de vos données… » quand elle est blank (chargement).
 */
export function FormView({ id, read, box, children }: ViewProps) {
  const mode = word(read('DisplayMode')) ?? 'Edit';
  const item = read('Item');
  const empty = (item == null || item === '') && word(read('Mode')) !== 'New';
  const style: CSSProperties = { ...box, ...boxStyle(read), overflow: 'hidden' };
  return (
    <div id={id} style={style}>
      {empty ? (
        // Placeholder relevé : centré, 24 px, gris, Segoe UI léger
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', color: 'rgb(115, 115, 115)', fontFamily: '"Segoe UI", sans-serif', fontSize: 24, fontWeight: 100 }}>
          {item === '' ? 'Aucun élément à afficher' : 'Obtention de vos données…'}
        </div>
      ) : (
        <FormModeContext.Provider value={mode}>{children}</FormModeContext.Provider>
      )}
    </div>
  );
}

/** Carte de formulaire (`DataCard`, `TypedDataCard`) : une boîte, ses enfants placés par le moteur (X/Y relatifs à la carte). */
export function DataCardView({ id, read, box, children }: ViewProps) {
  return <div id={id} style={{ ...box, ...boxStyle(read) }}>{children}</div>;
}
