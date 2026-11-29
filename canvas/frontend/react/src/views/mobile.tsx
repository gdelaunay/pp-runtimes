// Famille Mobile du catalogue : des contrôles qui ne marchent que dans l'app mobile. Dans le navigateur, le comportement
// du player web relevé ; ceux qui ont un équivalent navigateur sont dans la fiche des remisés.
import { useState } from 'react';
import { AppOverlay, overlayButton, useOverlaySize } from '../overlay';
import type { ViewProps } from './view';
import { textOf } from './view';
import { nameProps } from '../a11y';
import { tr } from '../i18n';
import type { Value } from '../protocol';
import { useRuntime } from '../runtime';
import { cssColor, displayMode, num } from '../style';
import { PenSurface } from './classic/pen';
import { PdfPages } from './classic/pdf';

/**
 * DataWedgeScanner : rien d'affiché — emprise transparente, un div vide `aria-hidden`, rien au clic (relevé au player web :
 * `appmagic-datawedgescanner-headless`). Pas d'`OnSelect` au catalogue : aucun événement à câbler.
 */
export function DataWedgeScannerView({ id, read, box }: ViewProps) {
  return <div id={id} style={box} aria-hidden="true" {...nameProps(read)} />;
}

// Couleur CSS du composant de code (« #RRGGBB ») → couleur du protocole (« #rrggbbaa »), lue par la vue du stylet
const hex = (v: Value | undefined, fallback: string) => {
  const t = textOf(v);
  return /^#[0-9a-f]{6}$/i.test(t) ? `${t}ff` : /^#[0-9a-f]{8}$/i.test(t) ? t : fallback;
};

/**
 * Calque de capture (écart assumé : le player web ne capture pas) : au centre du plein écran, la surface et la barre de
 * `PenInput`, fond `BackgroundColor`, trait `StrokeColor`, `StrokeWidth` ; « Valider » (après un trait) rend le dessin,
 * « Annuler » rien.
 */
function Capture({ read, done }: { read: ViewProps['read']; done: (url: string | null) => void }) {
  const [url, setUrl] = useState<string | null>(null);
  const initial = useOverlaySize();
  const [size] = useState(initial);
  const pen: Record<string, Value> = {
    Width: size.width, Height: size.height, Fill: hex(read('BackgroundColor'), '#ffffffff'), Color: hex(read('StrokeColor'), '#000000ff'),
    Size: num(read('StrokeWidth')) ?? 2, BorderThickness: 0, ShowControls: true, Mode: 'Draw', DisplayMode: 'Edit',
  };
  return (
    <AppOverlay label={tr`Capturer le dessin`}>
      <PenSurface id="native-pen-capture" read={(p) => pen[p]} box={{ position: 'relative', flex: 'none', ...size }} onImage={setUrl} />
      <div style={{ display: 'flex', gap: 12 }}>
        <button type="button" onClick={() => done(null)} style={overlayButton}>{tr`Annuler`}</button>
        <button type="button" disabled={url === null} onClick={() => done(url)} style={{ ...overlayButton, background: 'rgb(0, 120, 212)', color: '#fff', cursor: url === null ? 'default' : 'pointer' }}>
          {tr`Valider`}
        </button>
      </div>
    </AppOverlay>
  );
}

/**
 * Entrée au stylet native (relevé au player web) : un bouton `ButtonText` (« Capturer le dessin ») à la taille du contrôle, fond
 * rgb(0, 120, 212), texte blanc 14 px graisse 600, rayon 4, padding 10 20 ; Disabled : fond rgb(200, 198, 196), désactivé ;
 * View comme Edit. Au clic, le calque de capture (écart assumé) : validé, le dessin part au moteur (`files` → `Result`,
 * `Status` « ok ») ; annulé, aucun fichier (`Status` « cancelled »).
 */
export function NativePenInputView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const [open, setOpen] = useState(false);
  const disabled = displayMode(read) === 'Disabled';
  return (
    <div id={id} style={box} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      <button
        type="button" disabled={disabled} aria-label={textOf(read('AccessibleLabel')) || undefined} onClick={() => setOpen(true)}
        style={{
          width: '100%', height: '100%', boxSizing: 'border-box', padding: '10px 20px', border: 'none', borderRadius: 4, fontFamily: 'inherit',
          fontSize: 14, fontWeight: 600, color: '#fff', background: disabled ? 'rgb(200, 198, 196)' : 'rgb(0, 120, 212)', cursor: disabled ? 'default' : 'pointer',
        }}
      >
        {textOf(read('ButtonText'))}
      </button>
      {open && (
        <Capture read={read} done={(url) => {
          setOpen(false);
          client.files(id, url === null ? [] : [{ name: '', value: url }]);
        }} />
      )}
    </div>
  );
}

/**
 * Calque de lecture (écart assumé : le player web n'ouvre rien) : au centre du plein écran, les pages de `PDFViewer` sur son
 * fond gris, titre `DocumentTitle` ; « Fermer » rend le nombre de pages lu, ou null si le document n'a pas pu s'ouvrir.
 */
function Reader({ url, title, done }: { url: string; title: string; done: (pages: number | null) => void }) {
  const initial = useOverlaySize();
  const [size] = useState(initial);
  const [pages, setPages] = useState<number | null>(0);
  return (
    <AppOverlay label={title || tr`Visionneuse PDF`}>
      {title && <span style={{ color: '#fff', fontFamily: "'Segoe UI', sans-serif", fontSize: 18, fontWeight: 600 }}>{title}</span>}
      <div style={{ flex: 'none', ...size, background: 'rgba(0, 0, 0, 0.5)' }}>
        <PdfPages
          url={url}
          width={size.width}
          height={size.height}
          showControls={false}
          pageProp={undefined}
          zoomProp={undefined}
          findText=""
          findNext={false}
          password=""
          onState={(state) => setPages(state.pages)}
          onFail={() => setPages(null)}
        />
      </div>
      <button type="button" onClick={() => done(pages)} style={{ ...overlayButton, background: 'rgb(0, 120, 212)', color: '#fff' }}>{tr`Fermer`}</button>
    </AppOverlay>
  );
}

/**
 * Visionneuse PDF native (relevé au player web) : un bouton `ButtonLabel` (« Ouvrir le PDF ») à la taille du contrôle (200 × 44),
 * fond `ButtonColor`, mêmes styles que `NativePenInput` ; Disabled : désactivé, fond inchangé (relevé) ; View comme Edit. Au clic,
 * le calque de lecture de `PdfUrl` (écart assumé) ; à la fermeture, ce qu'il a lu part au moteur (`pdf` → `PageCount`, `Status`,
 * `ErrorCode`, `LastAction`). `PdfUrl` vide : pas de calque, échec « NoUrl ». Codes d'échec supposés ; `EnableCache`,
 * `MaxFileSize`, partage et impression non rendus.
 */
export function NativePdfViewerView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const [open, setOpen] = useState(false);
  const disabled = displayMode(read) === 'Disabled';
  const url = textOf(read('PdfUrl'));
  return (
    <div id={id} style={box} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      <button
        type="button" disabled={disabled} aria-label={textOf(read('AccessibleLabel')) || undefined}
        onClick={() => (url ? setOpen(true) : client.pdf(id, 0, 'NoUrl'))}
        style={{
          width: '100%', height: '100%', boxSizing: 'border-box', padding: '10px 20px', border: 'none', borderRadius: 4, fontFamily: 'inherit',
          fontSize: 14, fontWeight: 600, color: '#fff', background: cssColor(read('ButtonColor')) ?? 'rgb(0, 120, 212)', cursor: disabled ? 'default' : 'pointer',
        }}
      >
        {textOf(read('ButtonLabel'))}
      </button>
      {open && (
        <Reader url={url} title={textOf(read('DocumentTitle'))} done={(pages) => {
          setOpen(false);
          client.pdf(id, pages ?? 0, pages === null ? 'LoadFailed' : undefined);
        }} />
      )}
    </div>
  );
}
