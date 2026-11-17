import { tr } from './i18n';
import type { Effect } from './protocol';

/**
 * Joue un effet d'une action sur le navigateur (doc Microsoft : Launch, Copy, Download, Print) : `launch` ouvre l'adresse dans
 * un nouvel onglet, ou à la place de la page (`LaunchTarget.Replace`) ; `copy` écrit le presse-papiers ; `download` passe par
 * un lien `download` (le navigateur télécharge, ou ouvre une adresse d'une autre origine) ; `print` ouvre l'impression, réduite
 * à l'écran de l'app par la feuille d'impression (`index.css`).
 */
export function playEffect(effect: Effect, win: Window = window): void {
  const value = effect.value ?? '';
  switch (effect.kind) {
    case 'launch':
      if (effect.replace) win.location.assign(value);
      else win.open(value, '_blank', 'noopener');
      return;
    case 'copy':
      void win.navigator.clipboard?.writeText(value).catch((err: unknown) => console.warn(tr`Copy : presse-papiers refusé`, err));
      return;
    case 'download': {
      const link = win.document.createElement('a');
      link.href = value;
      link.download = '';
      link.target = '_blank';
      link.rel = 'noopener';
      link.click();
      return;
    }
    case 'print':
      win.print();
      return;
  }
}
