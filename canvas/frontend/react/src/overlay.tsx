import { createContext, useContext, type ReactNode, type RefObject } from 'react';
import { createPortal } from 'react-dom';

/**
 * Calque plein écran de la sous-fenêtre de l'app (frame.tsx) : toute la boîte, hors du défilement du canvas. Une ref, lue
 * à l'ouverture d'un plein écran (après le montage du cadre) : pas de rendu de plus au montage.
 */
export const OverlayContext = createContext<RefObject<HTMLElement | null> | null>(null);

const useLayer = () => useContext(OverlayContext)?.current ?? null;

/**
 * Plein écran d'un contrôle (scan, capture du stylet natif) : un voile gris sur tout le calque de la sous-fenêtre, le
 * contenu empilé au centre ; sans cadre (tests), sur la page.
 */
export function AppOverlay({ label, children }: { label: string; children: ReactNode }) {
  const layer = useLayer();
  return createPortal(
    <div
      role="dialog" aria-label={label}
      style={{
        position: layer ? 'absolute' : 'fixed', inset: 0, zIndex: 1, pointerEvents: 'auto', background: 'rgba(0, 0, 0, 0.6)',
        display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 16,
      }}
    >
      {children}
    </div>,
    layer ?? document.body,
  );
}

/** Taille maximale du contenu d'un plein écran : celle du calque (à défaut la fenêtre) moins les marges et la rangée de boutons, 960 × 640 au plus. */
export function useOverlaySize(): { width: number; height: number } {
  const layer = useLayer();
  const [width, height] = layer ? [layer.clientWidth, layer.clientHeight] : [window.innerWidth, window.innerHeight];
  return { width: Math.max(120, Math.min(width - 48, 960)), height: Math.max(120, Math.min(height - 120, 640)) };
}

/** Bouton d'un plein écran (Annuler, Valider) */
export const overlayButton: React.CSSProperties = {
  padding: '10px 24px', fontFamily: "'Segoe UI', sans-serif", fontSize: 16, borderRadius: 4, border: 'none', cursor: 'pointer',
};
