/**
 * Envoi de la saisie d'un champ : à chaque frappe, ou après une pause (règle `DelayOutput` du
 * protocole, 0,5 s en classique). Le différé se vide avant un `change` : la valeur doit être chez
 * le moteur quand `OnChange` part.
 */
export function keystrokes(delay: number, send: (value: string) => void) {
  let pending: string | null = null;
  let timer: ReturnType<typeof setTimeout> | undefined;

  const flush = () => {
    if (timer !== undefined) clearTimeout(timer);
    timer = undefined;
    if (pending === null) return;
    const value = pending;
    pending = null;
    send(value);
  };

  return {
    type(value: string): void {
      pending = value;
      if (timer !== undefined) clearTimeout(timer);
      if (delay) timer = setTimeout(flush, delay);
      else flush();
    },
    flush,
    stop(): void {
      if (timer !== undefined) clearTimeout(timer);
      timer = undefined;
      pending = null;
    },
  };
}
