/**
 * Envoi de la saisie d'un champ : à chaque frappe (`delay` à 0), après une pause (`DelayOutput`
 * classique 0,5 s, `TriggerOutput.Delayed` moderne ~1 s), ou seulement à la sortie du champ
 * (`FocusOut`). Le différé se vide avant un `change` : la valeur doit être chez le moteur quand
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
    /** FocusOut : la valeur est gardée en attente, rien n'est envoyé tant que `flush` n'est pas appelé. */
    hold(value: string): void {
      pending = value;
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

/**
 * Règle de saisie d'un champ moderne d'après `TriggerOutput` (enum publiée par le moteur).
 * Retourne le délai en ms pour `keystrokes.type`, ou `null` si le mode est `FocusOut` (utiliser
 * `keystrokes.hold` + `flush`).
 */
export function triggerDelay(triggerOutput: string | undefined): number | null {
  switch (triggerOutput) {
    case 'Delayed': return 1000;
    case 'FocusOut': return null;
    case 'Keypress': return 0;
    default: return 0; // défaut du catalogue
  }
}
