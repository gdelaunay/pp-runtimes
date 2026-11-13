import { useEffect, useRef } from 'react';

/** Référence à poser sur la boîte d'un contrôle à volet : tant que `active`, un clic hors de cette boîte appelle `close`. */
export function useDismiss<T extends HTMLElement>(active: boolean, close: () => void) {
  const root = useRef<T>(null);
  useEffect(() => {
    if (!active) return;
    const away = (e: MouseEvent) => !root.current?.contains(e.target as Node) && close();
    document.addEventListener('mousedown', away);
    return () => document.removeEventListener('mousedown', away);
  }, [active, close]);
  return root;
}
