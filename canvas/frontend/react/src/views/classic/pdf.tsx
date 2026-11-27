import { useEffect, useLayoutEffect, useRef, useState, type CSSProperties } from 'react';
import type { PDFDocumentProxy } from 'pdfjs-dist';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { boxStyle, isDisabled, num } from '../../style';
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

/**
 * Pages d'un document (URL ou data URI) sur fond transparent, zoom à la largeur, défilement vertical. `url` vide : le
 * document précédent reste affiché (relevé). `size` : largeur du cadre, pour relire la place à son changement. `onRead` reçoit le nombre de pages d'un document ouvert, null en cas d'échec ; un échec affiche le
 * calque « Impossible d'ouvrir le fichier PDF », les sorties gardent leurs valeurs.
 */
export function PdfPages({ url, size, onRead }: { url: string; size: number; onRead?: (pages: number | null) => void }) {
  const host = useRef<HTMLDivElement>(null);
  const [doc, setDoc] = useState<PDFDocumentProxy | null>(null);
  const [failed, setFailed] = useState<string | null>(null);
  const [width, setWidth] = useState(0);
  const read = useRef(onRead);
  useEffect(() => { read.current = onRead; }, [onRead]);

  useEffect(() => {
    if (!url) return;
    let live = true;
    void pdfjs()
      .then((lib) => lib.getDocument({ url }).promise)
      .then((d) => {
        if (!live) return void d.loadingTask.destroy();
        setFailed(null);
        setDoc(d);
        read.current?.(d.numPages);
      })
      .catch(() => {
        if (!live) return;
        setFailed(url);
        read.current?.(null);
      });
    return () => { live = false; };
  }, [url]);
  // Le document affiché est libéré quand un autre le remplace, ou au démontage
  useEffect(() => () => void doc?.loadingTask.destroy(), [doc]);

  // Largeur utile relue quand la taille change (gouttière de défilement réservée : elle ne bouge pas avec les pages)
  useLayoutEffect(() => setWidth(host.current?.clientWidth ?? 0), [size]);

  const pageWidth = Math.max(0, width - 2 * MARGIN - 2 * BORDER);
  return (
    <div style={{ position: 'relative', width: '100%', height: '100%' }}>
      <div ref={host} data-pdf-pages="" style={{ width: '100%', height: '100%', overflowY: 'auto', overflowX: 'hidden', scrollbarGutter: 'stable', boxSizing: 'border-box', padding: `${GAP}px 0` }}>
        {doc && pageWidth > 0 && Array.from({ length: doc.numPages }, (_, i) => <PdfPage key={`${doc.fingerprints[0]}-${i}`} doc={doc} index={i + 1} width={pageWidth} />)}
      </div>
      {failed && (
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

// Une page blanche bordée, dessinée à la largeur donnée (densité de l'écran comprise)
function PdfPage({ doc, index, width }: { doc: PDFDocumentProxy; index: number; width: number }) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const [height, setHeight] = useState(width);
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
      const render = page.render({ canvas: el, viewport });
      task = render;
      render.promise.catch(() => {});
    });
    return () => { live = false; task?.cancel(); };
  }, [doc, index, width]);
  const style: CSSProperties = {
    display: 'block', width, height, margin: `0 0 ${GAP}px ${MARGIN}px`, background: '#fff', border: `${BORDER}px solid rgba(0, 0, 0, 0.15)`,
  };
  return <canvas ref={canvas} data-pdf-page={index} style={style} />;
}

/**
 * Visionneuse PDF (relevé du player, rapport 2 §3) : cadre `Border*` sur fond `Fill` (gris à 0,5), pages blanches à la largeur
 * du contrôle, sans barre (`ShowControls` faux). `PageCount` rapporté au moteur ; `CurrentPage` 0, `CurrentFindText` vide.
 * Disabled : bordure `DisabledBorderColor`, un calque prend les clics, rendu identique ; View = Edit. `ShowControls`, `Page`,
 * `Zoom`, `FindText`, `Password` et le texte sélectionnable non rendus : non relevés.
 */
export function PDFViewerView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read);
  return (
    <div id={id} {...nameProps(read)} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box', overflow: 'hidden' }}>
      <PdfPages url={textOf(read('Document'))} size={num(read('Width')) ?? 0} onRead={(count) => count !== null && client.pdf(id, count)} />
      {disabled && <div data-pdf-disabled="" style={{ position: 'absolute', inset: 0, background: 'rgba(255, 255, 255, 0.01)' }} />}
    </div>
  );
}
