import { Button, Dialog, DialogActions, DialogBody, DialogContent, DialogSurface, DialogTitle, Text } from '@fluentui/react-components';
import { tr } from './i18n';
import { useRuntime, useStatus } from './runtime';

/**
 * Boîte de `Confirm` : titre, sous-titre et message de la question ; Confirmer (primaire) rend vrai, Annuler, Échap ou un
 * clic hors de la boîte rendent faux. Le moteur attend la réponse : l'action reprend avec elle.
 */
export function ConfirmDialog() {
  const { client } = useRuntime();
  const question = useStatus((s) => s.confirm);
  if (!question) return null;
  const answer = (value: boolean) => client.answer(question.id, value);
  return (
    <Dialog open modalType="modal" onOpenChange={(_, data) => !data.open && answer(false)}>
      <DialogSurface>
        <DialogBody>
          {question.title && <DialogTitle>{question.title}</DialogTitle>}
          <DialogContent>
            {question.subtitle && <Text as="p" weight="semibold">{question.subtitle}</Text>}
            <Text as="p">{question.message}</Text>
          </DialogContent>
          <DialogActions>
            <Button appearance="primary" onClick={() => answer(true)}>{question.confirmButton || tr`Confirmer`}</Button>
            <Button onClick={() => answer(false)}>{question.cancelButton || tr`Annuler`}</Button>
          </DialogActions>
        </DialogBody>
      </DialogSurface>
    </Dialog>
  );
}
