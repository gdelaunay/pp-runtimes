// Le bandeau d'erreur, partout le même : le refus du moteur à l'accueil, l'erreur du runtime dans le bandeau de
// l'app. `intent="error"` ne suffit pas — Fluent y met son losange (`DiamondDismissFilled`) ; l'icône retenue est le
// cercle rouge barré, celui des messages d'erreur de Power Apps.
import { Button, MessageBar, MessageBarActions, MessageBarBody } from '@fluentui/react-components';
import { Dismiss20Regular } from '@fluentui/react-icons/svg/dismiss';
import { ErrorCircle20Filled } from '@fluentui/react-icons/svg/error-circle';
import { useState } from 'react';
import { tr } from './i18n';

/** `singleLine` : une ligne avec ellipse, le texte complet au survol (le bandeau de l'app est étroit). */
export function ErrorBar({ message, singleLine = false }: { message: string; singleLine?: boolean }) {
  // Dismissible ; il revient quand le message change : l'appelant remonte le bandeau par une clé sur le
  // message (App.tsx) — un message identique qui revient après un autre repart visible lui aussi
  // (la notice de l'hôte, effacée d'elle-même après 8 s, repart d'ailleurs d'un montage neuf à chaque erreur)
  const [hidden, setHidden] = useState(false);
  if (hidden) return null;
  return (
    <MessageBar intent="error" icon={<ErrorCircle20Filled />} className="errorbar">
      <MessageBarBody className={singleLine ? 'error' : undefined} title={message}>
        {message}
      </MessageBarBody>
      <MessageBarActions>
        <Button size="small" appearance="transparent" icon={<Dismiss20Regular />} aria-label={tr`Fermer le message`} onClick={() => setHidden(true)} />
      </MessageBarActions>
    </MessageBar>
  );
}
