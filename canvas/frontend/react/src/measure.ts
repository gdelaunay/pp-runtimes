import { useLayoutEffect, useRef, type RefObject } from 'react';
import { useRuntime } from './runtime';
import { num, type Read } from './style';

/**
 * Hauteur automatique (`AutoHeight` vrai) : le contrôle se rend à la hauteur de son contenu, que le moteur ne sait pas
 * mesurer. Sa hauteur rendue lui est rapportée, en px de l'app (taille de mise en page, hors mise à l'échelle), quand elle
 * diffère de `Height` publiée : elle devient `Height` en formule, arrondie comme au player.
 */
export function useAutoHeight<T extends HTMLElement>(id: string, read: Read, auto: boolean): RefObject<T | null> {
  const { client } = useRuntime();
  const ref = useRef<T>(null);
  const published = num(read('Height'));
  useLayoutEffect(() => {
    const node = ref.current;
    if (!auto || !node || typeof ResizeObserver === 'undefined') return;
    let sent: number | undefined;
    const observer = new ResizeObserver(([entry]) => {
      const height = entry?.borderBoxSize?.[0]?.blockSize ?? node.offsetHeight;
      const rounded = Math.round(height);
      if (rounded === published || rounded === sent) return;
      sent = rounded;
      client.height(id, height);
    });
    observer.observe(node);
    return () => observer.disconnect();
  }, [client, id, auto, published]);
  return ref;
}
