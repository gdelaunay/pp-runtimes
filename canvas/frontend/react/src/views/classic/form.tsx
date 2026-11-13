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
 * Formulaire classique (relevés RELEVES-DOM « Form / DataCard ») : conteneur `display: block`, cartes en position absolue
 * (pas de grille CSS), sans rôle ni nom accessible. Sans `Item` hors mode New : « Aucun élément à afficher », les cartes ne
 * sont pas rendues (leur géométrie publiée est blank).
 */
export function FormView({ id, read, box, children }: ViewProps) {
  const mode = word(read('DisplayMode')) ?? 'Edit';
  const empty = read('Item') == null && word(read('Mode')) !== 'New';
  const style: CSSProperties = { ...box, ...boxStyle(read), overflow: 'hidden' };
  return (
    <div id={id} style={style}>
      {empty ? (
        // Look du libellé non relevé (le relevé porte le texte) : gris, centré, dans la boîte du formulaire
        <div style={{ padding: 10, color: '#666666', fontFamily: 'sans-serif', fontSize: 14 }}>Aucun élément à afficher</div>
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
