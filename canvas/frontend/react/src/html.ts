import DOMPurify from 'dompurify';

/**
 * HTML d'un `HtmlViewer`, nettoyé avant d'être injecté : scripts, gestionnaires `on*` et URL `javascript:` retirés ; `style`
 * en ligne, images et liens gardés (relevé au player). La balise `<style>` est refusée : sa feuille s'appliquerait à toute la
 * page, pas au seul contrôle. Sans DOM (rendu serveur), rien n'est injecté plutôt que du HTML non nettoyé.
 */
export function sanitizeHtml(html: string): string {
  return DOMPurify.isSupported ? DOMPurify.sanitize(html, { FORBID_TAGS: ['style'] }) : '';
}
