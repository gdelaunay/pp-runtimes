import { memo, useCallback, useLayoutEffect, useMemo, useRef, useState, type CSSProperties, type KeyboardEvent, type MouseEvent, type ReactNode } from 'react';
import { visuallyHidden } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime, useStatus, useTarget } from '../../runtime';
import { bool, boxStyle, cssColor, num, word } from '../../style';
import { textOf, type ViewProps } from '../view';

const NO_ROWS: string[] = [];

/**
 * Galerie classique, comme au player (relevé du player « Gallery ») : seules les lignes visibles sont dans le DOM, la
 * première à `TemplatePadding` du bord ; barre de défilement native. Pas fixe (`TemplateHeight`/`TemplateWidth` +
 * `TemplatePadding`), ou hauteur flexible (variante `VariableHeight` ou `BrowseLayout_Flexible_*`, verticale) : chaque ligne
 * à la hauteur de son contenu, mesurée par le front, `TemplatePadding` en pas — décalages cumulés, `TemplateHeight` reste
 * nominal en formule (relevé galF). Le défilement part au moteur (`viewport`, d'où `VisibleIndex` et les valeurs des lignes
 * entrées) ; un `VisibleIndex` publié qui diffère, une fois le dernier défilement traité, fait défiler la galerie (ligne de
 * `Default` au chargement, retour en haut d'une galerie rechargée). `WrapCount` : une ligne de la grille porte `WrapCount` items
 * (colonnes en vertical, remplies par ligne ; lignes en horizontal, remplies par colonne), le défilement se compte en lignes
 * de la grille. `ShowNavigation` : boutons suivants/précédents, qui calent le défilement sur la grille de `NavigationStep`
 * lignes. Une galerie flexible est toujours rendue en vertical. Accessibilité : `list` nommée « Galerie », lignes
 * `listitem` (« Élément N », « . Sélectionné. » sur la ligne choisie), sans arrêt de tabulation ; aucun style de sélection.
 */
export function GalleryView({ id, read, rowsOf, selectedOf, box, template, variant }: ViewProps) {
  const { client } = useRuntime();
  const ack = useStatus((s) => s.ack);
  const flexible = variant === 'VariableHeight' || variant?.includes('Flexible') === true;
  const horizontal = !flexible && word(read('Layout')) === 'Horizontal';
  const pad = num(read('TemplatePadding')) ?? 0;
  // Taille d'une ligne de la grille dans le sens du défilement ; une galerie flexible lit `TemplateSize` (nominal)
  const size = flexible
    ? num(read('TemplateSize')) ?? num(read('TemplateHeight')) ?? 0
    : num(read(horizontal ? 'TemplateWidth' : 'TemplateHeight')) ?? 0;
  const step = size + pad;
  const wrap = flexible ? 1 : Math.max(1, Math.floor(num(read('WrapCount')) ?? 1));
  // Largeur (ou hauteur) d'un item d'une ligne de la grille, marges comprises
  const across = Math.max(0, ((num(horizontal ? box.height : box.width) ?? 0) - (wrap + 1) * pad) / wrap);
  const rows = rowsOf() ?? NO_ROWS;
  const lineCount = Math.ceil(rows.length / wrap);
  const selected = selectedOf()?.[0];
  const visibleIndex = num(read('VisibleIndex')) ?? 1;
  const showNavigation = bool(read('ShowNavigation')) === true;
  const navigationStep = Math.max(1, num(read('NavigationStep')) ?? 1);
  // Transition.Push / Pop : élément réduit (0,97) ou agrandi (1,02) au survol, en 80 ms (relevé au player)
  const transition = word(read('Transition'));
  const effect = transition === 'Push' ? 'push' : transition === 'Pop' ? 'pop' : undefined;

  const list = useRef<HTMLDivElement>(null);
  // Défilement et taille visible dans le sens du défilement ; avant la première mesure, la boîte publiée
  const [scroll, setScroll] = useState({ start: 0, length: 0 });
  const length = scroll.length || num(horizontal ? box.width : box.height) || 0;

  // Hauteurs de contenu mesurées, par ligne ; une ligne non mesurée vaut `TemplateHeight` (nominal). Une ligne disparue ne
  // garde pas sa hauteur : la carte est filtrée à chaque rapport
  const [measured, setMeasured] = useState<ReadonlyMap<string, number>>(new Map());
  const onHeight = useCallback((row: string, value: number) => {
    setMeasured((prev) => {
      const keep = new Set(rows);
      const next = new Map([...prev].filter(([r]) => keep.has(r)));
      if (next.get(row) === value && next.size === prev.size) return prev;
      next.set(row, value);
      return next;
    });
  }, [rows]);

  // Flexible : ligne i à pad + somme des pas des précédentes ; total = somme des pas (relevé galF : 81 + 122 + 164 + 185 = 552)
  const flex = useMemo(() => {
    if (!flexible) return null;
    const sizes = rows.map((row) => measured.get(row) ?? size);
    const offsets: number[] = [];
    let offset = pad;
    let total = 0;
    for (const size of sizes) {
      offsets.push(offset);
      offset += size + pad;
      total += size + pad;
    }
    return { sizes, offsets, total };
  }, [flexible, rows, measured, size, pad]);

  const windowAt = (start: number) =>
    flex ? flexibleRows(start, length, flex.offsets, flex.sizes) : visibleRows(start, length, pad, step, lineCount);
  const { first, last } = windowAt(scroll.start);
  const total = flex ? flex.total : lineCount * step + pad;
  // Dernière fenêtre envoyée au moteur, et le numéro de son message
  const sent = useRef<{ seq: number; from: number; count: number } | null>(null);
  // Défilement posé d'après le moteur pendant ce rendu : la fenêtre de ce rendu est périmée
  const placed = useRef(false);

  const measure = () => {
    const el = list.current;
    if (el) setScroll({ start: horizontal ? el.scrollLeft : el.scrollTop, length: horizontal ? el.clientWidth : el.clientHeight });
  };

  // Fenêtre envoyée au moteur : les items des lignes de la grille visibles
  const report = (window: { first: number; last: number }) => {
    const from = window.first * wrap;
    const count = Math.min(rows.length, (window.last + 1) * wrap) - from;
    const empty = flex ? flex.total <= 0 : step <= 0;
    if (empty || rows.length === 0 || (sent.current?.from === from && sent.current.count === count)) return;
    sent.current = { seq: client.viewport(id, from, count), from, count };
  };

  // VisibleIndex du moteur, une fois le dernier défilement traité : la galerie s'y place (la ligne en haut, sans marge) et
  // renvoie sa fenêtre
  useLayoutEffect(() => {
    const el = list.current;
    if (!el || (flex ? flex.total <= 0 : step <= 0) || ack < (sent.current?.seq ?? 0) || visibleIndex - 1 === first * wrap) return;
    const to = flex ? flex.offsets[visibleIndex - 1] ?? 0 : Math.floor((visibleIndex - 1) / wrap) * step;
    if (horizontal) el.scrollLeft = to;
    else el.scrollTop = to;
    placed.current = true;
    report(windowAt(horizontal ? el.scrollLeft : el.scrollTop));
    measure();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `first` suit le défilement : seule une nouvelle valeur du moteur repositionne
  }, [visibleIndex, ack, step, wrap, horizontal, flex]);

  // Taille visible : mesurée au montage et à chaque changement de la boîte
  useLayoutEffect(measure, [horizontal, box.width, box.height]);

  // Fenêtre changée par le défilement : au moteur
  useLayoutEffect(() => {
    if (!placed.current) report({ first, last });
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `report` lit l'état de ce rendu
  }, [client, id, first, last, step, wrap, rows.length, flex]);
  useLayoutEffect(() => {
    placed.current = false;
  });

  const along = horizontal ? 'width' : 'height';
  const crossAxis = horizontal ? 'height' : 'width';
  const label = textOf(read('AccessibleLabel')) || tr`Galerie`;
  // Annonce du nombre de lignes et de celles affichées (relevé) : une fois mesurée, puis à chaque nouveau nombre de lignes,
  // pas au défilement
  const [announced, setAnnounced] = useState({ count: -1, text: '' });
  if (scroll.length > 0 && rows.length > 0 && announced.count !== rows.length) {
    const shown = Math.min(rows.length, (last + 1) * wrap);
    setAnnounced({ count: rows.length, text: tr`Nombre d’éléments dans ${label} : ${rows.length}. Éléments ${first * wrap + 1} à ${shown} affichés` });
  }
  // Une ligne de la grille de plus de chaque côté, comme le player (3 lignes dans le DOM pour 2 visibles, relevé)
  const from = Math.max(0, first - 1) * wrap;
  const visible = rows.slice(from, (last + 2) * wrap);

  // Navigation : défilement calé sur la grille (pas = taille + `TemplatePadding`), `NavigationStep` lignes à la fois
  const max = Math.max(0, total - length);
  const turn = (direction: 1 | -1) => {
    const el = list.current;
    if (!el || step <= 0) return;
    const line = Math.floor((horizontal ? el.scrollLeft : el.scrollTop) / step) + direction * navigationStep;
    const to = direction > 0 ? Math.min(max, line * step) : Math.max(0, line * step);
    if (horizontal) el.scrollLeft = to;
    else el.scrollTop = to;
    measure();
  };
  const hasPrevious = showNavigation && scroll.start > 0;
  const hasNext = showNavigation && scroll.start < max - 0.5;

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
        <div style={{ position: 'relative', [along]: total, [crossAxis]: '100%' }}>
          {visible.map((row, i) => {
            const index = from + i;
            const offset = flex ? flex.offsets[index] : pad + Math.floor(index / wrap) * step;
            const slot = pad + (index % wrap) * (across + pad);
            const length = flex ? flex.sizes[index] : size;
            return (
              <GalleryRow
                key={row}
                gallery={id}
                row={row}
                index={index}
                count={rows.length}
                selected={row === selected}
                template={template}
                flexible={flexible}
                effect={effect}
                onHeight={onHeight}
                style={
                  horizontal
                    ? { left: offset, top: slot, width: length, height: across }
                    : { left: slot, top: offset, width: across, height: length }
                }
              />
            );
          })}
        </div>
      </div>
      <span aria-live="polite" aria-atomic="true" style={visuallyHidden}>{announced.text}</span>
      {hasPrevious && <NavigationButton horizontal={horizontal} end={false} onClick={() => turn(-1)} />}
      {hasNext && <NavigationButton horizontal={horizontal} end onClick={() => turn(1)} />}
    </div>
  );
}

/** Bouton de navigation : au bord de début (précédents) ou de fin (suivants) ; absent du DOM quand il n'y a rien à atteindre. */
function NavigationButton({ horizontal, end, onClick }: { horizontal: boolean; end: boolean; onClick: () => void }) {
  const edge: CSSProperties = horizontal
    ? { top: '50%', transform: 'translateY(-50%)', [end ? 'right' : 'left']: 0 }
    : { left: '50%', transform: 'translateX(-50%)', [end ? 'bottom' : 'top']: 0 };
  const glyph = horizontal ? (end ? '›' : '‹') : end ? '⌄' : '⌃';
  return (
    <button
      type="button"
      aria-label={end ? tr`Afficher les éléments suivants` : tr`Afficher les éléments précédents`}
      onClick={onClick}
      style={{ position: 'absolute', ...edge, width: 32, height: 32, border: 0, padding: 0, cursor: 'pointer', background: 'rgba(0,0,0,.5)', color: '#fff', fontSize: 20, lineHeight: 1 }}
    >
      {glyph}
    </button>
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

/** Lignes au moins en partie visibles, à décalages cumulés (hauteur flexible) ; aucune : `last` < `first`. */
export function flexibleRows(start: number, length: number, offsets: number[], sizes: number[]): { first: number; last: number } {
  const count = offsets.length;
  if (count === 0) return { first: 0, last: -1 };
  // Première ligne dont le bas dépasse le haut de la fenêtre
  let lo = 0;
  let hi = count - 1;
  let first = count - 1;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1;
    if (offsets[mid]! + sizes[mid]! > start) { first = mid; hi = mid - 1; } else lo = mid + 1;
  }
  // Dernière ligne dont le haut précède le bas de la fenêtre
  lo = first;
  hi = count - 1;
  let last = first - 1;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1;
    if (offsets[mid]! < start + length) { last = mid; lo = mid + 1; } else hi = mid - 1;
  }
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
  flexible: boolean;
  /** `Transition` de la galerie au survol de la ligne (classe CSS `gallery-push` / `gallery-pop`). */
  effect?: 'push' | 'pop';
  onHeight: (row: string, height: number) => void;
}

// Une ligne : son contenu (le modèle), `TemplateFill` de la ligne. Clic dans la ligne : le contrôle cliqué (qui sélectionne
// sa ligne puis joue son `OnSelect`, relevé : un libellé sans `OnSelect` ne fait que sélectionner), sinon la ligne (sélection
// puis `OnSelect` de la galerie). Un bouton joue son propre clic. Entrée sur un bouton de ligne ne le joue pas (relevé).
// Flexible : le bas du contenu (max Y + Height des contrôles de la ligne) est mesuré sur le DOM rendu et rapporté à la
// galerie — les valeurs des contrôles changent sans que la ligne re-rende (un observateur par enfant, réobservé quand un
// enfant paraît ou disparaît) ; la hauteur AutoHeight d'un libellé y est déjà, rapportée au moteur puis republiée.
const GalleryRow = memo(function GalleryRow({ gallery, row, index, count, selected, template, style, flexible, effect, onHeight }: RowProps) {
  const { client } = useRuntime();
  const target = `${gallery}#${row}`;
  const { read } = useTarget(target);
  const content = useMemo(() => template?.(row), [template, row]);
  const node = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const el = node.current;
    if (!flexible || !el || typeof ResizeObserver === 'undefined') return;
    const measure = () => {
      let bottom = 0;
      for (const child of Array.from(el.children)) {
        const control = child as HTMLElement;
        bottom = Math.max(bottom, control.offsetTop + control.offsetHeight);
      }
      onHeight(row, bottom);
    };
    const observer = new ResizeObserver(measure);
    const watch = () => {
      observer.disconnect();
      for (const child of Array.from(el.children)) observer.observe(child);
      measure();
    };
    const mutations = new MutationObserver(watch);
    mutations.observe(el, { childList: true });
    watch();
    return () => {
      observer.disconnect();
      mutations.disconnect();
    };
  }, [flexible, row, content, onHeight]);

  const onClick = (e: MouseEvent<HTMLDivElement>) => {
    e.stopPropagation();
    client.select(controlOf(e.target as Element, e.currentTarget) ?? target);
  };
  const onKeyDown = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === 'Enter' && e.target instanceof HTMLButtonElement) e.preventDefault();
  };

  return (
    <div
      ref={node}
      className={effect && `gallery-${effect}`}
      role="listitem"
      aria-posinset={index + 1}
      aria-setsize={count}
      aria-label={selected ? tr`Élément ${index + 1}. Sélectionné.` : tr`Élément ${index + 1}`}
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