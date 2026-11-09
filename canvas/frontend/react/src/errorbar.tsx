// Le bandeau d'erreur, partout le même : le refus du moteur à l'accueil, l'erreur du runtime dans le bandeau de
// l'app. `intent="error"` ne suffit pas — Fluent y met son losange (`DiamondDismissFilled`) ; l'icône retenue est le
// cercle rouge barré, celui des messages d'erreur de Power Apps.
import { MessageBar, MessageBarBody } from '@fluentui/react-components';
import { ErrorCircle20Filled } from '@fluentui/react-icons';

/** `singleLine` : une ligne avec ellipse, le texte complet au survol (le bandeau de l'app est étroit). */
export function ErrorBar({ message, singleLine = false }: { message: string; singleLine?: boolean }) {
  return (
    <MessageBar intent="error" icon={<ErrorCircle20Filled />}>
      <MessageBarBody className={singleLine ? 'error' : undefined} title={message}>
        {message}
      </MessageBarBody>
    </MessageBar>
  );
}
