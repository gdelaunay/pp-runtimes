import { useCallback, useEffect, useRef, useState, type CSSProperties } from 'react';
import type { PDFDocumentProxy } from 'pdfjs-dist';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { boxStyle, isDisabled, num, word } from '../../style';
import { textOf, type ViewProps } from '../view';

// PDF.js (Apache-2.0), comme au player, chargé au premier document ; le worker est servi par le front
async function pdfjs() {
  const [lib, { default: worker }] = await Promise.all([import('pdfjs-dist'), import('pdfjs-dist/build/pdf.worker.min.mjs?url')]);
  lib.GlobalWorkerOptions.workerSrc = worker;
  return lib;
}

// Marges relevées : pages à 18 du bord gauche, 8 en haut et entre elles, bordure 2px
const MARGIN = 18;
const GAP = 8;
const BORDER = 2;
// Barre du haut (relevé, `ShowControls` vrai) : 60 de haut, noire, boutons de 50 × 60
const TOOLBAR = 60;
const WHITE = 'rgb(255, 255, 255)';

// Échec d'ouverture : le player réessaie, puis montre le calque ≈ 10,2 s après le changement de document (relevé, 4 échecs)
const RETRIES = 4;
const RETRY_DELAY = 2500;

type Item = { str: string; transform: number[]; width: number; height: number };

/**
 * Pages d'un document (URL ou data URI) sur fond transparent, défilement vertical, barre en haut quand `ShowControls` est
 * vrai (relevé : recherche, page précédente et suivante, champ de page, « / n », zoom arrière et avant, sans nom
 * accessible). `url` vide : le document précédent reste affiché. `Page` impose une page (saut immédiat), `Zoom` règle
 * l'échelle (à la largeur par défaut, `FitBoth` et `FitHeight` à la hauteur), `FindText` surligne la première occurrence,
 * `FindNext` la suivante, et la recherche de la barre fait de même (elle prime sur `FindText` tant qu'elle est remplie).
 * L'UI rapporte ce qu'elle lit (`onState` : pages, page courante, zoom réel) ; un échec affiche le calque « Impossible
 * d'ouvrir le fichier PDF » et les sorties gardent leurs valeurs.
 */
export function PdfPages({ url, width, height, showControls, pageProp, zoomProp, findText, findNext, password, onState, onFail }: {
  url: string;
  width: number;
  height: number;
  showControls: boolean;
  pageProp: number | undefined;
  zoomProp: string | number | undefined;
  findText: string;
  findNext: boolean;
  password: string;
  onState: (state: { pages: number; page?: number; zoom?: number }) => void;
  /** Document illisible après les tentatives : rien n'est rapporté (les sorties gardent leurs valeurs) */
  onFail?: () => void;
}) {
  const host = useRef<HTMLDivElement>(null);
  const pages = useRef<HTMLDivElement>(null);
  const [doc, setDoc] = useState<PDFDocumentProxy | null>(null);
  const [count, setCount] = useState(0);
  // Échec par URL : le calque ne s'affiche que pour le document qui a échoué, un nouveau document repart sans lui
  const [failed, setFailed] = useState<string | null>(null);
  const [zoom, setZoomState] = useState(0);
  // Dernière échelle posée, tenue à jour hors render : deux clics de zoom dans la même tick comptent chacun
  const zoomNow = useRef(0);
  const setZoom = (value: number) => {
    zoomNow.current = value;
    setZoomState(value);
  };
  const [current, setCurrent] = useState(1);
  const [askPassword, setAskPassword] = useState(false);
  // Saisie de l'invite de mot de passe, celle de la recherche de la barre (elle prime sur `FindText`)
  const [secret, setSecret] = useState('');
  const [search, setSearch] = useState('');
  // Mot de passe essayé dans l'invite (relance le chargement) ; `Password` n'y entre pas (relevé)
  const [trial, setTrial] = useState('');
  const [findOpen, setFindOpen] = useState(false);
  const [match, setMatch] = useState<{ page: number; index: number } | null>(null);
  const [texts, setTexts] = useState<Record<number, Item[]>>({});
  const query = search || findText;

  // Ce que le moteur a déjà vu : une valeur posée au chargement n'est pas appliquée (relevé, zoom seulement), sa
  // modification ensuite l'est
  const seen = useRef({ page: pageProp, zoom: zoomProp, find: query, next: findNext });
  const arrived = useRef({ page: pageProp, zoom: zoomProp });
  // Largeur utile au moment du chargement, lue sans relancer la lecture du document
  const usableRef = useRef(0);
  const widthRef = useRef(0);

  useEffect(() => {
    if (!url) return undefined;
    let live = true;
    let attempt = 0;
    const load = () => {
      if (!live) return;
      attempt += 1;
      void pdfjs()
        .then((lib) => {
          const task = lib.getDocument({ url, password: trial || password || undefined });
          task.onPassword = () => { if (live) setAskPassword(true); };
          return task.promise;
        })
        .then(async (d) => {
          if (!live) return void d.loadingTask.destroy();
          // Échelle à la largeur au chargement : la valeur de `Zoom` posée dès le chargement ne s'applique pas (relevé)
          const first = await d.getPage(1);
          const base = first.getViewport({ scale: 1 });
          const scale = widthRef.current > 0 ? usableRef.current / base.width : 1;
          if (!live) return;
          setZoom(scale * 100);
          setCount(d.numPages);
          setDoc(d);
          // Deux `OnStateChange` au chargement, `CurrentPage` restant 0 (relevé)
          onState({ pages: d.numPages, zoom: scale * 100 });
          onState({ pages: d.numPages, zoom: scale * 100 });
        })
        .catch(() => {
          if (!live) return;
          // L'invite de mot de passe vient de PDF.js : `Password` ne la remplace pas (relevé)
          if (attempt <= RETRIES) setTimeout(load, RETRY_DELAY);
          else {
            setFailed(url);
            onFail?.();
          }
        });
    };
    load();
    return () => { live = false; };
    // `password` ne déclenche pas de rechargement par lui-même : le player ne le prend pas en compte (relevé) ; le champ
    // de l'invite relance la lecture avec le mot de passe saisi
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [url, trial]);
  useEffect(() => () => void doc?.loadingTask.destroy(), [doc]);

  // Boîte du contrôle publiée par le moteur : largeur utile des pages et hauteur de la vue
  const usable = Math.max(0, width - 2 * MARGIN - 2 * BORDER);
  const visible = Math.max(0, height - (showControls ? TOOLBAR : 0));
  useEffect(() => {
    widthRef.current = width;
    usableRef.current = usable;
  }, [width, usable]);

  // Échelle : à la largeur par défaut, à la hauteur pour FitBoth et FitHeight, nombre = pourcentage (relevé : 219,375 pour
  // FitWidth sur le document d'exemple, 195 pour FitBoth et FitHeight, 150 pour 150)
  const scaleFor = useCallback((dims: { width: number; height: number }, mode: string | number | undefined): number => {
    const fitWidth = dims.width > 0 ? usable / dims.width : 1;
    const fitHeight = dims.height > 0 ? visible / dims.height : 1;
    if (typeof mode === 'number' && Number.isFinite(mode)) return mode / 100;
    switch (mode) {
      case 'FitBoth':
      case 'FitHeight': return Math.min(fitWidth, fitHeight);
      default: return fitWidth;
    }
  }, [usable, visible]);

  // `Zoom` modifié en cours de session (relevé : pas appliqué quand il est posé dès le chargement)
  useEffect(() => {
    if (!doc || zoom <= 0 || seen.current.zoom === zoomProp) return;
    seen.current.zoom = zoomProp;
    if (arrived.current.zoom === zoomProp) return;
    void doc.getPage(1).then((page) => {
      const base = page.getViewport({ scale: 1 });
      const next = scaleFor({ width: base.width, height: base.height }, zoomProp) * 100;
      setZoom(next);
      onState({ pages: doc.numPages, zoom: next });
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [zoomProp, doc]);

  // Défilement : la page dont le haut passe le milieu de la vue (relevé : page 2 à scrollTop 340 pour une vue de 540)
  const onScroll = () => {
    const scroller = host.current;
    const list = pages.current;
    if (!scroller || !list) return;
    const middle = scroller.scrollTop + scroller.clientHeight / 2;
    let page = 1;
    for (const node of Array.from(list.children)) {
      const el = node as HTMLElement;
      if (el.offsetTop <= middle) page = Number(el.dataset.pdfPage ?? page);
    }
    if (page === current) return;
    setCurrent(page);
    onState({ pages: count, page });
  };

  // `Page` imposée : saut immédiat au haut de la page (relevé : sans défilement animé), un `OnStateChange`
  useEffect(() => {
    if (!doc || seen.current.page === pageProp) return;
    seen.current.page = pageProp;
    if (pageProp === undefined || arrived.current.page === pageProp) return;
    const target = pages.current?.children[pageProp - 1] as HTMLElement | undefined;
    const scroller = host.current;
    if (!target || !scroller) return;
    scroller.scrollTop = target.offsetTop - GAP;
    setCurrent(pageProp);
    onState({ pages: count, page: pageProp });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pageProp, doc]);

  // Recherche : textes de la page courante et suivantes, lus à la demande
  useEffect(() => {
    if (!doc || !query) return undefined;
    let live = true;
    void doc.getPage(current).then(async (page) => {
      if (!live || texts[current]) return;
      const content = await page.getTextContent();
      if (!live) return;
      setTexts((t) => ({ ...t, [current]: content.items.filter((i) => 'str' in i && i.str.trim() !== '') as unknown as Item[] }));
    });
    return () => { live = false; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [doc, current, query]);

  // Surlignage : la première occurrence à partir de la page courante, `FindNext` la suivante (relevé : une seule à la fois)
  useEffect(() => {
    if (!query || !doc) return;
    const items = texts[current] ?? [];
    const lower = query.toLocaleLowerCase();
    const start = seen.current.find !== query || !match ? 0 : match.index + 1;
    const index = items.findIndex((item, i) => i >= start && item.str.toLocaleLowerCase().includes(lower));
    if (index >= 0) {
      setMatch({ page: current, index });
      seen.current.find = query;
      return;
    }
    // Page suivante qui contient le mot ; la vue la rejoint
    const next = current + 1;
    if (next > count) return;
    void doc.getPage(next).then(async (p) => {
      const content = await p.getTextContent();
      const found = content.items.filter((i) => 'str' in i && i.str.trim() !== '') as unknown as Item[];
      setTexts((t) => ({ ...t, [next]: found }));
      const at = found.findIndex((item) => item.str.toLocaleLowerCase().includes(lower));
      if (at >= 0) {
        setCurrent(next);
        setMatch({ page: next, index: at });
        onState({ pages: count, page: next });
      }
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [query, findNext, texts]);

  const step = (by: number) => {
    const scroller = host.current;
    if (!scroller) return;
    const next = Math.min(Math.max(1, current + by), count || 1);
    const target = pages.current?.children[next - 1] as HTMLElement | undefined;
    if (target) scroller.scrollTop = target.offsetTop - GAP;
  };
  // Zoom des boutons de la barre : l'échelle et ce que rapporte l'UI
  const zoomBy = (factor: number) => {
    const next = zoomNow.current * factor;
    setZoom(next);
    onState({ pages: count, zoom: next });
  };

  const pageWidth = Math.max(0, usable * (zoom / 100 || 1));
  const pageNodes = doc && pageWidth > 0 && Array.from({ length: doc.numPages }, (_, i) => (
    <PdfPage key={`${doc.fingerprints[0]}-${i}`} doc={doc} index={i + 1} width={pageWidth} texts={query ? texts[i + 1] : undefined} match={match?.page === i + 1 ? match.index : -1} />
  ));
  const button: CSSProperties = { width: 50, height: TOOLBAR, padding: 0, border: 'none', background: 'transparent', color: WHITE, cursor: 'pointer', display: 'flex', alignItems: 'center', justifyContent: 'center' };
  return (
    <div style={{ position: 'relative', width: '100%', height: '100%' }}>
      {showControls && (
        <div style={{ height: TOOLBAR, background: 'rgb(0, 0, 0)', display: 'flex', alignItems: 'center', padding: '0 10px', gap: 0, boxSizing: 'border-box' }}>
          <button type="button" data-l10n-id="findbar" style={button} onClick={() => setFindOpen((o) => !o)}>
            <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2"><circle cx="11" cy="11" r="6" /><path d="M16 16l5 5" /></svg>
          </button>
          {findOpen && (
            <input
              type="text"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              style={{ width: 140, height: 28, marginRight: 6, boxSizing: 'border-box', background: 'rgba(255, 255, 255, 0.15)', border: '2px solid rgba(255, 255, 255, 0.15)', borderRadius: 0, color: WHITE, fontSize: 14 }}
            />
          )}
          <button type="button" data-l10n-id="previous" style={button} disabled={current <= 1} onClick={() => step(-1)}>
            <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2"><path d="M15 5l-7 7 7 7" /></svg>
          </button>
          <button type="button" data-l10n-id="next" style={button} disabled={current >= count} onClick={() => step(1)}>
            <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2"><path d="M9 5l7 7-7 7" /></svg>
          </button>
          <input
            type="text"
            inputMode="numeric"
            value={current}
            onChange={(e) => {
              const next = Number(e.target.value.replace(/[^\d]/g, ''));
              if (next >= 1 && next <= count) step(next - current);
            }}
            data-l10n-id="page"
            style={{ width: 50, height: 40, margin: '0 4px', boxSizing: 'border-box', textAlign: 'center', background: 'rgba(255, 255, 255, 0.15)', border: '2px solid rgba(255, 255, 255, 0.15)', borderRadius: 0, color: WHITE, fontSize: 18 }}
          />
          <span style={{ color: 'rgba(255, 255, 255, 0.7)', fontSize: 18, fontWeight: 600 }}>/ {count}</span>
          <div style={{ flex: 1 }} />
          <button type="button" data-l10n-id="zoom_out" style={button} onClick={() => zoomBy(0.9)}>
            <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2"><circle cx="11" cy="11" r="6" /><path d="M16 16l5 5M8 11h6" /></svg>
          </button>
          <button type="button" data-l10n-id="zoom_in" style={button} onClick={() => zoomBy(1.1)}>
            <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2"><circle cx="11" cy="11" r="6" /><path d="M16 16l5 5M8 11h6M11 8v6" /></svg>
          </button>
        </div>
      )}
      <div
        ref={host}
        data-pdf-pages=""
        onScroll={onScroll}
        style={{ width: '100%', height: showControls ? `calc(100% - ${TOOLBAR}px)` : '100%', overflowY: 'auto', overflowX: 'hidden', scrollbarGutter: 'stable', boxSizing: 'border-box', padding: `${GAP}px 0` }}
      >
        <div ref={pages}>{pageNodes}</div>
      </div>
      {askPassword && (
        <div role="dialog" aria-label={tr`Mot de passe`} style={{ position: 'absolute', left: 'calc(50% - 170px)', top: '20%', width: 340, background: '#fff', border: '3px solid #000', borderRadius: 4, padding: 8, boxSizing: 'border-box', color: '#000', fontSize: 12 }}>
          <div>{tr`Veuillez saisir le mot de passe pour ouvrir ce fichier PDF.`}</div>
          <input
            type="password"
            value={secret}
            onChange={(e) => setSecret(e.target.value)}
            style={{ width: 216, height: 26, margin: '8px 0', background: 'rgb(64, 64, 68)', color: 'rgb(250, 250, 250)', border: 'none' }}
          />
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
            <button type="button" onClick={() => setAskPassword(false)} style={{ width: 63, height: 28, border: 'none', background: 'rgb(92, 92, 97)', color: 'rgb(249, 249, 250)' }}>{tr`Annuler`}</button>
            <button type="button" onClick={() => { setAskPassword(false); setTrial(secret); }} style={{ width: 39, height: 28, border: 'none', background: 'rgb(92, 92, 97)', color: 'rgb(249, 249, 250)' }}>OK</button>
          </div>
        </div>
      )}
      {failed === url && (
        <div data-pdf-error="" style={{ position: 'absolute', inset: 0, background: 'rgb(72, 72, 72)', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 8, padding: 16, boxSizing: 'border-box', textAlign: 'center' }}>
          <span style={{ color: '#fff', fontSize: 18, fontWeight: 600 }}>{tr`Impossible d'ouvrir le fichier PDF`}</span>
          <a href={failed} target="_blank" rel="noopener noreferrer" className="pdf-open">
            {tr`Ouvrir dans mon navigateur à la place`}
          </a>
        </div>
      )}
    </div>
  );
}

// Une page blanche bordée, dessinée à la largeur donnée (densité de l'écran comprise) ; sa couche de texte (transparente)
// porte le surlignage de la recherche, une occurrence à la fois
function PdfPage({ doc, index, width, texts, match }: { doc: PDFDocumentProxy; index: number; width: number; texts?: Item[]; match: number }) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const [height, setHeight] = useState(width);
  const [font, setFont] = useState(1);
  useEffect(() => {
    let task: { cancel(): void } | null = null;
    let live = true;
    void doc.getPage(index).then((page) => {
      const el = canvas.current;
      if (!live || !el) return;
      const base = page.getViewport({ scale: 1 });
      const ratio = window.devicePixelRatio || 1;
      const viewport = page.getViewport({ scale: (width / base.width) * ratio });
      el.width = viewport.width;
      el.height = viewport.height;
      setHeight((width * base.height) / base.width);
      setFont(width / base.width);
      const render = page.render({ canvas: el, viewport });
      task = render;
      render.promise.catch(() => {});
    });
    return () => { live = false; task?.cancel(); };
  }, [doc, index, width]);
  const style: CSSProperties = {
    display: 'block', position: 'relative', width, height, margin: `0 0 ${GAP}px ${MARGIN}px`, background: '#fff', border: `${BORDER}px solid rgba(0, 0, 0, 0.15)`,
  };
  return (
    <div data-pdf-page={index} style={style}>
      <canvas ref={canvas} style={{ display: 'block', width, height }} />
      {texts?.map((item, i) => {
        const [, , c, d, e, f] = item.transform as [number, number, number, number, number, number];
        const size = Math.hypot(c, d) * font || (item.height || 10) * font;
        return (
          <span
            key={i}
            className={i === match ? 'highlight selected appended' : undefined}
            style={{
              position: 'absolute', left: e * font, top: (height - f * font) - size * 0.1, fontSize: size, lineHeight: 1,
              whiteSpace: 'pre', color: 'transparent',
              background: i === match ? 'rgb(255, 146, 0)' : undefined, pointerEvents: 'none',
            }}
          >
            {item.str}
          </span>
        );
      })}
    </div>
  );
}

/**
 * Visionneuse PDF (relevé du player) : cadre `Border*` sur fond `Fill` (gris à 0,5), pages blanches à la largeur du
 * contrôle. `ShowControls` : barre noire en haut. `PageCount` et le reste des sorties rapportés au moteur (`CurrentPage` 0
 * au chargement, `OnStateChange` deux fois puis à chaque défilement, page imposée ou zoom). Disabled : bordure
 * `DisabledBorderColor`, un calque prend les clics, rendu identique ; View = Edit.
 */
export function PDFViewerView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read);
  const report = useCallback((state: { pages: number; page?: number; zoom?: number }) => {
    client.pdf(id, state.pages, undefined, state.page !== undefined || state.zoom !== undefined ? state : undefined);
  }, [client, id]);
  return (
    <div id={id} {...nameProps(read)} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box', overflow: 'hidden' }}>
      <PdfPages
        url={textOf(read('Document'))}
        width={num(read('Width')) ?? 0}
        height={num(read('Height')) ?? 0}
        showControls={read('ShowControls') === true}
        pageProp={num(read('Page'))}
        zoomProp={typeof read('Zoom') === 'number' ? num(read('Zoom')) : word(read('Zoom'))}
        findText={textOf(read('FindText'))}
        findNext={read('FindNext') === true}
        password={textOf(read('Password'))}
        onState={report}
      />
      {disabled && <div data-pdf-disabled="" style={{ position: 'absolute', inset: 0, background: 'rgba(255, 255, 255, 0.01)' }} />}
    </div>
  );
}
