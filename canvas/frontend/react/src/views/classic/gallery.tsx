import { memo, useLayoutEffect, useMemo, useRef, useState, type CSSProperties, type KeyboardEvent, type MouseEvent, type ReactNode } from 'react';
import { useRuntime, useStatus, useTarget } from '../../runtime';
import { bool, boxStyle, cssColor, num, word } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

/**
 * Galerie classique, comme au player (relevé RELEVES-DOM « Gallery ») : seules les lignes visibles sont dans le DOM, à un pas
 * de `TemplateHeight` (ou `TemplateWidth`) + `TemplatePadding`, la première à `TemplatePadding` du bord ; barre de défilement
 * native. Le défilement part au moteur (`viewport`, d'où `VisibleIndex` et les valeurs des lignes entrées) ; un
 * `VisibleIndex` publié qui diffère, une fois le dernier défilement traité, fait défiler la galerie (ligne de `Default` au
 * chargement, retour en haut d'une galerie rechargée). Accessibilité : `list` nommée « Galerie », lignes `listitem`
 * (« Élément N », « . Sélectionné. » sur la ligne choisie), sans arrêt de tabulation ; aucun style de sélection.
 */
export function GalleryView({ id, read, rowsOf, selectedOf, box, template }: ViewProps) {
  const { client } = useRuntime();
  const ack = useStatus((s) => s.ack);
  const horizontal = word(read('Layout')) === 'Horizontal';
  const pad = num(read('TemplatePadding')) ?? 0;
  const width = num(read('TemplateWidth')) ?? 0;
  const height = num(read('TemplateHeight')) ?? 0;
  const step = (horizontal ? width : height) + pad;
  const rows = rowsOf() ?? NO_ROWS;
  const selected = selectedOf()?.[0];
  const visibleIndex = num(read('VisibleIndex')) ?? 1;

  const list = useRef<HTMLDivElement>(null);
  // Défilement et taille visible dans le sens du défilement ; avant la première mesure, la boîte publiée
  const [scroll, setScroll] = useState({ start: 0, length: 0 });
  const length = scroll.length || num(horizontal ? box.width : box.height) || 0;
  const { first, last } = visibleRows(scroll.start, length, pad, step, rows.length);
  // Dernière fenêtre envoyée au moteur, et le numéro de son message
  const sent = useRef<{ seq: number; from: number; count: number } | null>(null);
  // Défilement posé d'après le moteur pendant ce rendu : la fenêtre de ce rendu est périmée
  const placed = useRef(false);

  const measure = () => {
    const el = list.current;
    if (el) setScroll({ start: horizontal ? el.scrollLeft : el.scrollTop, length: horizontal ? el.clientWidth : el.clientHeight });
  };

  const report = (window: { first: number; last: number }) => {
    const count = window.last - window.first + 1;
    if (step <= 0 || rows.length === 0 || (sent.current?.from === window.first && sent.current.count === count)) return;
    sent.current = { seq: client.viewport(id, window.first, count), from: window.first, count };
  };

  // VisibleIndex du moteur, une fois le dernier défilement traité : la galerie s'y place (la ligne en haut, sans marge) et
  // renvoie sa fenêtre
  useLayoutEffect(() => {
    const el = list.current;
    if (!el || step <= 0 || ack < (sent.current?.seq ?? 0) || visibleIndex - 1 === first) return;
    if (horizontal) el.scrollLeft = (visibleIndex - 1) * step;
    else el.scrollTop = (visibleIndex - 1) * step;
    placed.current = true;
    report(visibleRows(horizontal ? el.scrollLeft : el.scrollTop, length, pad, step, rows.length));
    measure();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `first` suit le défilement : seule une nouvelle valeur du moteur repositionne
  }, [visibleIndex, ack, step, horizontal]);

  // Taille visible : mesurée au montage et à chaque changement de la boîte
  useLayoutEffect(measure, [horizontal, box.width, box.height]);

  // Fenêtre changée par le défilement : au moteur
  useLayoutEffect(() => {
    if (!placed.current) report({ first, last });
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `report` lit l'état de ce rendu
  }, [client, id, first, last, step, rows.length]);
  useLayoutEffect(() => {
    placed.current = false;
  });

  const along = horizontal ? 'width' : 'height';
  const across = horizontal ? 'height' : 'width';
  const label = textOf(read('AccessibleLabel')) || 'Galerie';
  // Une ligne de plus de chaque côté, comme le player (3 lignes dans le DOM pour 2 visibles, relevé)
  const from = Math.max(0, first - 1);
  const visible = rows.slice(from, last + 2);

  return (
    <div id={id} style={{ ...box, ...boxStyle(read), overflow: 'hidden' }}>
      <div
        ref={list}
        role="list"
        aria-label={label}
        onScroll={measure}
        style={{
          position: 'absolute',
          inset: 0,
          overflowX: horizontal ? 'auto' : 'hidden',
          overflowY: horizontal ? 'hidden' : 'auto',
          scrollbarWidth: bool(read('ShowScrollbar')) === false ? 'none' : undefined,
        }}
      >
        <div style={{ position: 'relative', [along]: rows.length * step + pad, [across]: '100%' }}>
          {visible.map((row, i) => {
            const index = from + i;
            const offset = pad + index * step;
            return (
              <GalleryRow
                key={row}
                gallery={id}
                row={row}
                index={index}
                count={rows.length}
                selected={row === selected}
                template={template}
                style={{ left: horizontal ? offset : pad, top: horizontal ? pad : offset, width, height }}
              />
            );
          })}
        </div>
      </div>
    </div>
  );
}

/** Lignes au moins en partie visibles (index de la première et de la dernière) ; aucune : `last` < `first`. */
export function visibleRows(start: number, length: number, pad: number, step: number, count: number): { first: number; last: number } {
  if (step <= 0 || count === 0) return { first: 0, last: -1 };
  const size = step - pad;
  // Ligne i : de pad + i·step à pad + i·step + size
  const first = Math.min(count - 1, Math.max(0, Math.floor((start - pad - size) / step) + 1));
  const last = Math.min(count - 1, Math.max(first, Math.ceil((start + length - pad) / step) - 1));
  return { first, last };
}

interface RowProps {
  gallery: string;
  row: string;
  index: number;
  count: number;
  selected: boolean;
  template?: (row: string) => ReactNode;
  style: CSSProperties;
}

// Une ligne : son contenu (le modèle), `TemplateFill` de la ligne. Clic dans la ligne : le contrôle cliqué (qui sélectionne
// sa ligne puis joue son `OnSelect`, relevé : un libellé sans `OnSelect` ne fait que sélectionner), sinon la ligne (sélection
// puis `OnSelect` de la galerie). Un bouton joue son propre clic. Entrée sur un bouton de ligne ne le joue pas (relevé).
const GalleryRow = memo(function GalleryRow({ gallery, row, index, count, selected, template, style }: RowProps) {
  const { client } = useRuntime();
  const target = `${gallery}#${row}`;
  const { read } = useTarget(target);
  const content = useMemo(() => template?.(row), [template, row]);

  const onClick = (e: MouseEvent<HTMLDivElement>) => {
    e.stopPropagation();
    client.select(controlOf(e.target as Element, e.currentTarget) ?? target);
  };
  const onKeyDown = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === 'Enter' && e.target instanceof HTMLButtonElement) e.preventDefault();
  };

  return (
    <div
      role="listitem"
      aria-posinset={index + 1}
      aria-setsize={count}
      aria-label={`Élément ${index + 1}${selected ? '. Sélectionné.' : ''}`}
      onClick={onClick}
      onKeyDown={onKeyDown}
      style={{ ...style, position: 'absolute', overflow: 'hidden', background: cssColor(read('TemplateFill')) }}
    >
      {content}
    </div>
  );
});

/** Contrôle de la ligne qui contient l'élément cliqué : le plus proche porteur d'un `id` (sa cible). */
function controlOf(element: Element, row: Element): string | null {
  for (let el: Element | null = element; el && el !== row; el = el.parentElement) if (el.id) return el.id;
  return null;
}
