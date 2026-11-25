import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties } from 'react';
import { createPortal } from 'react-dom';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, cssColor, displayMode, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';

// Formats du BarcodeDetector → nom du type Power Apps (énumération BarcodeReader.BarcodeType) ; Type publié dans Barcodes.
// Correspondance supposée : le Type d'un scan n'a pas été relevé (le player web ne scanne pas).
const TYPES: Record<string, string> = {
  aztec: 'Aztec', codabar: 'Codabar', code_128: 'Code128', code_39: 'Code39', code_93: 'Code93', data_matrix: 'DataMatrix',
  ean_8: 'Ean', ean_13: 'Ean', itf: 'I2of5', pdf417: 'Pdf417', qr_code: 'QRCode', micro_qr_code: 'MicroQRCode',
  databar: 'Rss14', databar_expanded: 'RssExpanded', upc_a: 'Upc', upc_e: 'Upc',
};

// BarcodeType (« Auto », ou plusieurs noms concaténés) → formats à chercher ; Auto : tous
function formatsOf(barcodeType: string): string[] {
  const wanted = Object.entries(TYPES).filter(([, name]) => barcodeType.includes(name)).map(([format]) => format);
  return wanted.length > 0 && !barcodeType.includes('Auto') ? wanted : Object.keys(TYPES);
}

type Detector = { detect(source: HTMLVideoElement): Promise<{ rawValue: string; format: string }[]> };

// Détecteur : polyfill barcode-detector (zxing-wasm, MIT), chargé au premier scan ; le WASM est servi par le front, pas par
// le CDN que zxing-wasm vise par défaut
async function detector(formats: string[]): Promise<Detector> {
  const [{ BarcodeDetector, setZXingModuleOverrides }, { default: wasm }] = await Promise.all([
    import('barcode-detector/ponyfill'),
    import('zxing-wasm/reader/zxing_reader.wasm?url'),
  ]);
  setZXingModuleOverrides({ locateFile: (path: string, prefix: string) => (path.endsWith('.wasm') ? wasm : prefix + path) });
  return new BarcodeDetector({ formats: formats as never[] }) as Detector;
}

// Bip court (BeepOnScan), vibration (VibrateOnScan) : retours du scan, quand l'appareil les permet
function feedback(beep: boolean, vibrate: boolean) {
  if (vibrate) navigator.vibrate?.(200);
  if (!beep) return;
  const audio = new AudioContext();
  const tone = audio.createOscillator();
  tone.frequency.value = 1000;
  tone.connect(audio.destination);
  tone.start();
  tone.stop(audio.currentTime + 0.12);
  tone.onended = () => void audio.close();
}

/**
 * Calque de scan (écart assumé : le player web ne scanne pas ; comme le player Windows d'après la doc, lecture automatique du
 * premier code vu) : caméra arrière (`PreferFrontCamera` : avant) en plein écran, « Annuler » ; caméra refusée ou absente :
 * le message, et « Annuler ».
 */
function Scanner({ formats, front, done }: { formats: string[]; front: boolean; done: (codes: { value: string; type: string }[]) => void }) {
  const video = useRef<HTMLVideoElement>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    let stream: MediaStream | null = null;
    let stopped = false;
    void (async () => {
      try {
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: front ? 'user' : 'environment' } });
        if (stopped || !video.current) return;
        video.current.srcObject = stream;
        await video.current.play();
      } catch (e) {
        console.error('[BarcodeReader] caméra', e);
        if (!stopped) setError(tr`Caméra indisponible : autorisez l'accès à la caméra, ou branchez-en une.`);
        return;
      }
      try {
        const reader = await detector(formats);
        while (!stopped) {
          const found = video.current.readyState >= 2 ? await reader.detect(video.current) : [];
          const first = found[0];
          if (first) {
            done([{ value: first.rawValue, type: TYPES[first.format] ?? first.format }]);
            return;
          }
          await new Promise((r) => setTimeout(r, 150));
        }
      } catch (e) {
        console.error('[BarcodeReader] détecteur', e);
        if (!stopped) setError(tr`Lecture des codes-barres impossible dans ce navigateur.`);
      }
    })();
    return () => {
      stopped = true;
      stream?.getTracks().forEach((t) => t.stop());
    };
  }, [formats, front, done]);
  return createPortal(
    <div role="dialog" aria-label={tr`Lecture de code-barres`} style={{ position: 'fixed', inset: 0, zIndex: 1000, background: '#000', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center' }}>
      {error ? <div style={{ color: '#fff', fontSize: 16, padding: 24, textAlign: 'center' }}>{error}</div>
        : <video ref={video} muted playsInline style={{ maxWidth: '100%', maxHeight: '100%', objectFit: 'contain' }} />}
      <button type="button" onClick={() => done([])} style={{ position: 'absolute', bottom: 24, padding: '10px 24px', fontSize: 16, borderRadius: 4, border: 'none', cursor: 'pointer' }}>
        {tr`Annuler`}
      </button>
    </div>,
    document.body,
  );
}

/**
 * Lecteur de codes-barres (relevé du player) : un bouton — fond `FillColor`, bordure `BorderThickness` en `BorderFillColor`,
 * rayon `BorderRadius`, padding 5, texte `Text` en `TextColor`, `Font`, `FontSize` en points, graisse `FontWeight`, centré ;
 * survol et appui en `Hover*`/`Pressed*`. Disabled : `Disabled*`, curseur interdit ; View comme Edit. Un clic ouvre le
 * calque de scan ; les codes lus partent au moteur (`scan` : Barcodes, OnScan, OnChange), « Annuler » aussi (OnCancel).
 */
export function BarcodeReaderView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const [state, setState] = useState<'rest' | 'hover' | 'pressed'>('rest');
  const [scanning, setScanning] = useState(false);
  const disabled = displayMode(read) === 'Disabled';
  const look = disabled ? 'Disabled' : state === 'hover' ? 'Hover' : state === 'pressed' ? 'Pressed' : '';
  const fill = cssColor(read(look ? `${look}FillColor` : 'FillColor'));
  const border = cssColor(read(look ? `${look}BorderColor` : 'BorderFillColor'));
  const color = cssColor(read(look ? `${look}ContentColor` : 'TextColor'));
  const thickness = num(read('BorderThickness')) ?? 2;
  const radius = num(read('BorderRadius')) ?? 10;
  const barcodeType = word(read('BarcodeType')) ?? 'Auto';
  const formats = useMemo(() => formatsOf(barcodeType), [barcodeType]);
  const front = bool(read('PreferFrontCamera')) === true;
  const beep = bool(read('BeepOnScan')) !== false;
  const vibrate = bool(read('VibrateOnScan')) !== false;
  const done = useCallback((codes: { value: string; type: string }[]) => {
    setScanning(false);
    if (codes.length > 0) feedback(beep, vibrate);
    client.scan(id, codes);
  }, [client, id, beep, vibrate]);
  const style: CSSProperties = {
    ...box, boxSizing: 'border-box', background: fill, border: `${thickness}px ${(word(read('BorderStyle')) ?? 'solid').toLowerCase()} ${border}`,
    borderRadius: radius, overflow: 'hidden',
  };
  const size = num(read('FontSize'));
  return (
    <div id={id} style={style} {...nameProps(read)}>
      <button
        type="button"
        aria-label={textOf(read('Text'))}
        title={textOf(read('Tooltip')) || undefined}
        disabled={disabled}
        onMouseEnter={() => setState('hover')}
        onMouseLeave={() => setState('rest')}
        onMouseDown={() => setState('pressed')}
        onMouseUp={() => setState('hover')}
        onClick={() => setScanning(true)}
        style={{
          width: '100%', height: '100%', boxSizing: 'border-box', border: 'none', background: 'transparent', color,
          padding: `${num(read('PaddingTop')) ?? 5}px ${num(read('PaddingRight')) ?? 5}px ${num(read('PaddingBottom')) ?? 5}px ${num(read('PaddingLeft')) ?? 5}px`,
          fontFamily: textOf(read('Font')) || undefined, fontSize: size !== undefined ? `${size}pt` : undefined,
          fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''] ?? 600, fontStyle: bool(read('Italic')) ? 'italic' : undefined,
          textAlign: (word(read('TextAlignment')) ?? 'center').toLowerCase() as CSSProperties['textAlign'],
          cursor: disabled ? 'not-allowed' : 'pointer',
        }}
      >
        {textOf(read('Text'))}
      </button>
      {scanning && <Scanner formats={formats} front={front} done={done} />}
    </div>
  );
}
