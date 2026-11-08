/**
 * Envoi de la saisie d'un champ : à chaque frappe (`delay` à 0), ou après une pause (règle
 * `DelayOutput` du protocole, 0,5 s en classique). Le délai est passé à chaque frappe : s'il change,
 * rien n'est perdu. Le différé se vide avant un `change` : la valeur doit être chez le moteur quand
 * `OnChange` part.
 */
export function keystrokes(send: (value: string) => void) {
  let pending: string | null = null;
  let timer: ReturnType<typeof setTimeout> | undefined;

  const clear = () => {
    if (timer !== undefined) clearTimeout(timer);
    timer = undefined;
  };

  const flush = () => {
    clear();
    if (pending === null) return;
    const value = pending;
    pending = null;
    send(value);
  };

  return {
    type(value: string, delay: number): void {
      pending = value;
      clear();
      if (delay) timer = setTimeout(flush, delay);
      else flush();
    },
    flush,
    /** Une valeur attend la fin de la pause. */
    pending: () => pending !== null,
    stop(): void {
      clear();
      pending = null;
    },
  };
}
