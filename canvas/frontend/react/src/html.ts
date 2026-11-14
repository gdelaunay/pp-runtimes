import DOMPurify from 'dompurify';

// Balises retirées par le player (le contenu d'un `form` reste, notamment son `input`)
const FORBIDDEN = ['script', 'iframe', 'object', 'embed', 'svg', 'style', 'link', 'form'];

/**
 * HTML d'un `HtmlViewer`, nettoyé avant d'être injecté : balises dangereuses, gestionnaires `on*` et URL `javascript:`
 * retirés ; `style` en ligne, images, liens, `input` et `button` gardés (relevé au player). Sans DOM (rendu serveur), rien
 * n'est injecté plutôt que du HTML non nettoyé.
 */
export function sanitizeHtml(html: string): string {
  return DOMPurify.isSupported ? DOMPurify.sanitize(html, { FORBID_TAGS: FORBIDDEN }) : '';
}
