// Famille Mobile du catalogue : des contrôles qui ne marchent que dans l'app mobile. Dans le navigateur, le comportement
// du player web relevé (RAPPORT-PLAYER-WEB.md) ; ceux qui ont un équivalent navigateur sont dans la fiche des remisés.
import type { ViewProps } from './view';
import { nameProps } from '../a11y';

/**
 * DataWedgeScanner : rien d'affiché — emprise transparente, un div vide `aria-hidden`, rien au clic (relevé au player web :
 * `appmagic-datawedgescanner-headless`). Pas d'`OnSelect` au catalogue : aucun événement à câbler.
 */
export function DataWedgeScannerView({ id, read, box }: ViewProps) {
  return <div id={id} style={box} aria-hidden="true" {...nameProps(read)} />;
}