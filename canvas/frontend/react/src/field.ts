import { useEffect, useMemo, useRef, useState } from 'react';
import { keystrokes } from './input';
import type { Value } from './protocol';
import { useRuntime, useStatus } from './runtime';

export interface FieldOptions {
  /** Clé de cellule saisissable (`txtNom.Text`, `cmpA/txtSaisie.Text#@3`) : cible de `input`. */
  cell: string;
  /** Cible du contrôle, sans propriété : cible de `change`. */
  target: string;
  /** Valeur publiée par le moteur, déjà lue en texte : ce que voit le champ sans brouillon. */
  remote: string;
  /** Texte de la frappe → valeur du message `input` ; défaut : le texte tel quel. */
  toValue?: (text: string) => Value;
}

export interface Field {
  /** Valeur à afficher : le brouillon tant que nos événements ne sont pas couverts par une réponse, sinon la valeur publiée. */
  value: string;
  /** Frappe : pose le brouillon et envoie au rythme — `delay` ms de pause, 0 à chaque frappe, `null` pour `FocusOut` (rien n'est envoyé avant `commit`). */
  type: (next: string, delay: number | null) => void;
  /** Sortie du champ (et Entrée du classique) : la valeur en attente part d'abord, puis `OnChange`. */
  commit: () => void;
}

/**
 * Saisie d'un champ : le seul endroit du front où l'état n'appartient pas au moteur, la règle du
 * protocole « champ qui a le focus » (docs/fr/protocol.md).
 *
 * Le brouillon se pose à la frappe et tombe quand l'`ack` reçue atteint le dernier `seq` envoyé par le
 * champ et qu'aucune valeur n'attend la fin d'une pause — y compris après le `change`, et y compris si
 * l'app change l'entrée (`Default`). D'ici là la valeur publiée est ignorée, sinon le texte saute
 * pendant la frappe. Reconnexion ou nouvel écran : le moteur n'attend plus de réponse, brouillon et
 * valeur en attente sont abandonnés.
 */
export function useField({ cell, target, remote, toValue }: FieldOptions): Field {
  const { client } = useRuntime();
  const sent = useRef(0);
  const ack = useStatus((s) => s.ack);
  const screen = useStatus((s) => s.screen);
  // Le brouillon porte l'écran qui l'a vu naître : un nouveau lot d'écran (nouvel écran, reconnexion) l'abandonne,
  // sans état à remettre à zéro
  const [draft, setDraft] = useState<{ screen: typeof screen; text: string } | null>(null);

  const keys = useMemo(
    () =>
      // Le callback ne tourne qu'à la frappe ou à la pause écoulée (événement, timer), jamais pendant le rendu
      // eslint-disable-next-line react-hooks/refs
      keystrokes((text) => {
        sent.current = client.input(cell, toValue ? toValue(text) : text);
      }),
    [cell, client, toValue],
  );

  useEffect(() => () => keys.stop(), [keys]);
  useEffect(() => {
    if (ack >= sent.current && !keys.pending()) setDraft(null);
  }, [ack, keys]);
  // Nouvel écran : le moteur n'attend plus de réponse, la frappe en cours est coupée
  useEffect(() => {
    keys.stop();
    sent.current = 0;
  }, [screen, keys]);

  return {
    value: draft && draft.screen === screen ? draft.text : remote,
    type: (next, delay) => {
      setDraft({ screen, text: next });
      if (delay === null) keys.hold(next);
      else keys.type(next, delay);
    },
    commit: () => {
      keys.flush();
      sent.current = client.change(target);
    },
  };
}
