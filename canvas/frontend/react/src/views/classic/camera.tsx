import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties, type RefObject } from 'react';
import { Mic24Filled } from '@fluentui/react-icons/svg/mic';
import { MicOff24Filled } from '@fluentui/react-icons/svg/mic-off';
import { Stop24Filled } from '@fluentui/react-icons/svg/stop';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { AppOverlay, overlayButton, useOverlaySize } from '../../overlay';
import { useRuntime } from '../../runtime';
import { bool, cssColor, displayMode, num, word, WEIGHTS } from '../../style';
import { textOf, type ViewProps } from '../view';
import { MEDIA_FILL, MEDIA_POSITION } from './playback';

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

// Code lu : valeur, format, et sa position dans l'image (coins ou boîte), pour le cadre de détection
type Detected = { rawValue: string; format: string; cornerPoints?: { x: number; y: number }[]; boundingBox?: { x: number; y: number; width: number; height: number } };
type Detector = { detect(source: HTMLVideoElement): Promise<Detected[]> };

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
 * premier code vu) : au centre du plein écran (celui de la capture du stylet natif), la caméra arrière (`PreferFrontCamera` : avant) à ses proportions, « Annuler » ; caméra refusée ou absente :
 * le message, et « Annuler ».
 */
function Scanner({ formats, front, done }: { formats: string[]; front: boolean; done: (codes: { value: string; type: string }[]) => void }) {
  const video = useRef<HTMLVideoElement>(null);
  const [error, setError] = useState<string | null>(null);
  // Plafond de la vidéo : elle garde ses proportions, sans bandes
  const max = useOverlaySize();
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
  return (
    <AppOverlay label={tr`Lecture de code-barres`}>
      {error ? <div style={{ maxWidth: max.width, color: '#fff', fontSize: 16, padding: 24, textAlign: 'center', background: '#000' }}>{error}</div>
        : <video ref={video} muted playsInline style={{ display: 'block', maxWidth: max.width, maxHeight: max.height }} />}
      <button type="button" onClick={() => done([])} style={overlayButton}>
        {tr`Annuler`}
      </button>
    </AppOverlay>
  );
}

// Flux de la caméra n° `index` (ordre des entrées vidéo du navigateur ; absente : celle par défaut) ; arrêté au démontage
function useCamera(active: boolean, index: number): { video: RefObject<HTMLVideoElement | null>; ready: boolean } {
  const video = useRef<HTMLVideoElement>(null);
  const [ready, setReady] = useState(false);
  useEffect(() => {
    if (!active) return;
    let stream: MediaStream | null = null;
    let stopped = false;
    void (async () => {
      try {
        const cameras = (await navigator.mediaDevices.enumerateDevices()).filter((d) => d.kind === 'videoinput');
        const id = cameras[index]?.deviceId;
        stream = await navigator.mediaDevices.getUserMedia({ video: id ? { deviceId: { exact: id } } : true });
        if (stopped || !video.current) return;
        video.current.srcObject = stream;
        await video.current.play();
        setReady(true);
      } catch (e) {
        console.error('[Barcode] caméra', e);
      }
    })();
    return () => {
      stopped = true;
      setReady(false);
      stream?.getTracks().forEach((t) => t.stop());
    };
  }, [active, index]);
  return { video, ready };
}

// Message du player quand la caméra est arrêtée (relevé, Camera 4.4 et Barcode 10.7)
const NO_CAMERA = () => tr`Votre caméra n’est pas configurée correctement, est en cours d’utilisation ou est mal configurée par le créateur de l’application.`;

/**
 * Scanneur de codes-barres legacy (`Barcode`, relevé du player) : le flux de la caméra `Camera` dans la boîte (`object-fit:
 * contain`), bordure `BorderThickness` en `BorderColor`, nommé « Scanneur de codes-barres » ; statut pour les lecteurs
 * d'écran. Edit : analysé `ScanRate` fois par seconde pour `BarcodeType` (écart assumé : le player web ne scanne pas), un
 * code nouveau part au moteur (`scan` → `Text`). Disabled ou View : flux arrêté, voile à 10 % et le message noir du player.
 * Caméra refusée en Edit : rien (comme `Camera`). `ShowLiveBarcodeDetection` (rectangle sur le code) non rendu : non relevé.
 */
export function BarcodeView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const active = displayMode(read) === 'Edit';
  const { video, ready } = useCamera(active, num(read('Camera')) ?? 0);
  const canvas = useRef<HTMLCanvasElement>(null);
  const live = bool(read('ShowLiveBarcodeDetection')) !== false;
  // Cadre de détection (relevé) : contour jaune de 2 px sur le code, dans un canvas à la taille du contrôle ; il n'est pas
  // effacé quand le code disparaît, seule une nouvelle détection le redessine
  const frame = (points: { x: number; y: number }[]) => {
    const c = canvas.current;
    const v = video.current;
    if (!c || !v || v.videoWidth === 0 || box.width === undefined || box.height === undefined) return;
    const context = c.getContext('2d');
    if (!context) return;
    const kx = Number(box.width) / v.videoWidth;
    const ky = Number(box.height) / v.videoHeight;
    context.clearRect(0, 0, c.width, c.height);
    context.strokeStyle = '#FFFF00';
    context.lineWidth = 2;
    context.beginPath();
    points.forEach((point, i) => (i === 0 ? context.moveTo(point.x * kx, point.y * ky) : context.lineTo(point.x * kx, point.y * ky)));
    context.closePath();
    context.stroke();
  };
  const rate = Math.max(1, num(read('ScanRate')) ?? 20);
  const barcodeType = word(read('BarcodeType')) ?? 'Upc';
  const formats = useMemo(() => formatsOf(barcodeType), [barcodeType]);
  useEffect(() => {
    if (!ready) return;
    let stopped = false;
    let last: string | null = null;
    void (async () => {
      let reader: Detector;
      try {
        reader = await detector(formats);
      } catch (e) {
        console.error('[Barcode] détecteur', e);
        return;
      }
      // Une analyse ratée (image pas encore là, flux qui change) n'arrête pas le scan
      while (!stopped && video.current) {
        try {
          const first = video.current.readyState >= 2 ? (await reader.detect(video.current))[0] : undefined;
          const points = first?.cornerPoints ?? (first?.boundingBox ? [
            { x: first.boundingBox.x, y: first.boundingBox.y },
            { x: first.boundingBox.x + first.boundingBox.width, y: first.boundingBox.y },
            { x: first.boundingBox.x + first.boundingBox.width, y: first.boundingBox.y + first.boundingBox.height },
            { x: first.boundingBox.x, y: first.boundingBox.y + first.boundingBox.height },
          ] : undefined);
          if (first && live && points) frame(points);
          if (first && first.rawValue !== last) {
            last = first.rawValue;
            client.scan(id, [{ value: first.rawValue, type: TYPES[first.format] ?? first.format }]);
          }
        } catch (e) {
          console.warn('[Barcode] analyse', e);
        }
        await new Promise((r) => setTimeout(r, 1000 / rate));
      }
    })();
    return () => {
      stopped = true;
    };
    // `frame` ne lit que des refs et la boîte du contrôle
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [video, ready, formats, rate, client, id, live]);
  const thickness = num(read('BorderThickness')) ?? 0;
  const style: CSSProperties = {
    ...box, boxSizing: 'border-box', overflow: 'hidden',
    border: thickness > 0 ? `${thickness}px ${(word(read('BorderStyle')) ?? 'solid').toLowerCase()} ${cssColor(read('BorderColor'))}` : undefined,
  };
  return (
    <div id={id} role="img" aria-label={textOf(read('AccessibleLabel')) || tr`Scanneur de codes-barres`} title={textOf(read('Tooltip')) || undefined} style={style} {...nameProps(read)}>
      <div aria-live="polite" style={{ position: 'absolute', width: 1, height: 1, overflow: 'hidden' }}>
        {active
          ? tr`Le lecteur de codes-barres est actif. Votre appareil photo recherche en continu des codes-barres. Le lecteur reste actif jusqu'à ce que vous quittiez cette page.`
          : tr`Le lecteur de code-barres n'est pas actif.`}
      </div>
      {active ? (
        <>
          <video ref={video} muted playsInline style={{ width: '100%', height: '100%', objectFit: 'contain' }} />
          {live && <canvas ref={canvas} aria-hidden="true" width={Number(box.width) || 0} height={Number(box.height) || 0} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', pointerEvents: 'none' }} />}
        </>
      ) : <CameraOff />}
    </div>
  );
}

// Caméra arrêtée (Disabled, View ; relevé Camera 4.4, 4.7 et Barcode 10.7) : voile à 10 % et fond noir au message centré
function CameraOff() {
  return (
    <>
      <div style={{ position: 'absolute', inset: 0, background: 'rgba(0, 0, 0, 0.1)' }} />
      <div style={{ position: 'absolute', inset: 0, background: '#000', color: '#fff', fontSize: 16, display: 'flex', alignItems: 'center', justifyContent: 'center', textAlign: 'center' }}>
        {NO_CAMERA()}
      </div>
    </>
  );
}

// Durée d'enregistrement affichée par le micro (relevé : « 00:00:07 »)
const clock = (seconds: number) => [seconds / 3600, (seconds % 3600) / 60, seconds % 60].map((n) => String(Math.floor(n)).padStart(2, '0')).join(':');

/**
 * Microphone (relevé du player) : fond `Fill`, bordure `BorderThickness` en `BorderColor` (survol : `HoverFill`,
 * `HoverBorderColor` ; appui : `Pressed*` ; focus : `FocusedBorderThickness`, qui déborde de moitié) ; un bouton
 * « Démarrer l'enregistrement » en `Color` : icône de 35 à mi-hauteur, libellé 13,33 dessous (« Démarrer », la durée
 * pendant l'enregistrement), barre de 5 en bas, grise (#454545), rouge (#ED1C24) pendant l'enregistrement. Disabled :
 * `Disabled*`, micro barré, « Indisponible » ; View : couleurs d'Edit, mais désactivé, micro barré, « Indisponible ».
 * Icônes : Fluent (Mic, Stop, MicOff), à la place des fichiers du player. Enregistrement : micro n° `Mic` du navigateur
 * (`MediaRecorder`, WebM comme au player web) ; démarrer et arrêter partent au moteur (`record` : OnStart ; Audio, OnStop).
 * `Image`, `ImagePosition`, `Reset` non rendus : non relevés.
 */
export function MicrophoneView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const editable = displayMode(read) === 'Edit';
  const disabled = displayMode(read) === 'Disabled';
  const [state, setState] = useState<'rest' | 'hover' | 'pressed'>('rest');
  const [focused, setFocused] = useState(false);
  const [elapsed, setElapsed] = useState<number | null>(null);
  const recorder = useRef<MediaRecorder | null>(null);
  const index = num(read('Mic')) ?? 0;

  useEffect(() => () => recorder.current?.stream.getTracks().forEach((t) => t.stop()), []);
  useEffect(() => {
    if (elapsed === null) return;
    const t = setTimeout(() => setElapsed((s) => (s === null ? null : s + 1)), 1000);
    return () => clearTimeout(t);
  }, [elapsed]);

  const start = async () => {
    try {
      const mics = (await navigator.mediaDevices.enumerateDevices()).filter((d) => d.kind === 'audioinput');
      const deviceId = mics[index]?.deviceId;
      const stream = await navigator.mediaDevices.getUserMedia({ audio: deviceId ? { deviceId: { exact: deviceId } } : true });
      const chunks: Blob[] = [];
      const rec = new MediaRecorder(stream);
      rec.ondataavailable = (e) => chunks.push(e.data);
      rec.onstop = () => {
        stream.getTracks().forEach((t) => t.stop());
        const reader = new FileReader();
        reader.onload = () => client.record(id, String(reader.result));
        reader.readAsDataURL(new Blob(chunks, { type: rec.mimeType }));
      };
      rec.start();
      recorder.current = rec;
      setElapsed(0);
      client.record(id, null);
    } catch (e) {
      console.error('[Microphone] micro', e);
    }
  };
  const stop = () => {
    recorder.current?.stop();
    recorder.current = null;
    setElapsed(null);
  };

  const recording = elapsed !== null;
  const look = disabled ? 'Disabled' : state === 'hover' ? 'Hover' : state === 'pressed' ? 'Pressed' : '';
  const fill = cssColor(read(look ? `${look}Fill` : 'Fill'));
  const color = cssColor(read(look ? `${look}Color` : 'Color'));
  const borderColor = cssColor(read(look ? `${look}BorderColor` : focused ? 'FocusedBorderColor' : 'BorderColor'));
  const thickness = focused ? num(read('FocusedBorderThickness')) ?? 4 : num(read('BorderThickness')) ?? 0;
  // `Image` en fond du bouton, tout le contrôle (relevé) : mêmes correspondances que l'`Audio`
  const image = textOf(read('Image'));
  const position = MEDIA_POSITION[word(read('ImagePosition')) ?? ''] ?? MEDIA_FILL;
  const style: CSSProperties = {
    ...box, background: fill,
    ...(image ? { backgroundImage: `url("${image}")`, backgroundSize: position.size, backgroundRepeat: position.repeat, backgroundPosition: position.position } : {}),
    ...(thickness > 0 ? { outline: `${thickness}px ${(word(read('BorderStyle')) ?? 'solid').toLowerCase()} ${borderColor}`, outlineOffset: -thickness / 2 } : {}),
  };
  const Icon = !editable ? MicOff24Filled : recording ? Stop24Filled : Mic24Filled;
  const label = !editable ? tr`Indisponible` : recording ? clock(elapsed) : tr`Démarrer`;
  return (
    <div id={id} style={style} {...nameProps(read)}>
      <button
        type="button"
        disabled={!editable}
        aria-label={textOf(read('AccessibleLabel')) || (recording ? tr`Arrêter l'enregistrement` : tr`Démarrer l'enregistrement`)}
        title={textOf(read('Tooltip')) || undefined}
        onClick={() => (recording ? stop() : void start())}
        onMouseEnter={() => setState('hover')}
        onMouseLeave={() => setState('rest')}
        onMouseDown={() => setState('pressed')}
        onMouseUp={() => setState('hover')}
        onFocus={() => setFocused(true)}
        onBlur={() => setFocused(false)}
        style={{ position: 'relative', width: '100%', height: '100%', padding: 0, border: 'none', background: 'transparent', color, cursor: editable ? 'pointer' : 'default', outline: 'none', overflow: 'hidden', fontFamily: 'inherit' }}
      >
        <Icon style={{ position: 'absolute', left: 'calc(50% - 17.5px)', top: 'calc(50% - 35px)', width: 35, height: 35, color: !editable ? '#D13438' : undefined }} />
        <span style={{ position: 'absolute', left: -5, right: -5, top: 'calc(50% + 25px)', height: 30, lineHeight: '30px', padding: '0 5px', fontSize: 13.33, textAlign: 'center' }}>{label}</span>
        <span style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 5, background: recording ? 'rgb(237, 28, 36)' : 'rgb(69, 69, 69)' }} />
      </button>
    </div>
  );
}

/**
 * Caméra (relevé du player) : un bouton « Prendre une photo » de la taille du contrôle, bordure `BorderThickness` en
 * `BorderColor`, au focus `FocusedBorderThickness` (4) en `FocusedBorderColor`. Edit : le flux de la caméra `Camera` en
 * `object-fit: contain`, sans miroir ; caméra pas encore autorisée ou refusée : rien. Un clic prend la photo à la taille du
 * flux (PNG, data URI) et l'envoie au moteur (`files` → `Photo`, `OnSelect`) ; sans flux, une photo vide. Disabled et View :
 * flux arrêté, bouton désactivé nommé par le message noir du player. `Stream`, `StreamRate`, `OnStream`, `AvailableDevices`
 * non rendus : non relevés.
 */
export function CameraView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const active = displayMode(read) === 'Edit';
  const { video, ready } = useCamera(active, num(read('Camera')) ?? 0);
  const [focused, setFocused] = useState(false);
  const rate = num(read('StreamRate')) ?? 0;
  // Flux (relevé) : une image PNG par `StreamRate` ms, à la taille de la vidéo, dès le chargement ; une cadence sous 100 ms
  // (50, 0) coupe le flux au lieu d'être ramenée au minimum ; la liste des caméras part avec la première image. Une image
  // attend son acquittement : moteur en retard, la suivante est sautée plutôt que mise en file
  useEffect(() => {
    if (!active || !ready || rate < 100) return undefined;
    let stopped = false;
    let devices: { name: string; id: string }[] | undefined;
    let pending = 0;
    void (async () => {
      try {
        devices = (await navigator.mediaDevices.enumerateDevices())
          .filter((d) => d.kind === 'videoinput')
          .map((d, i) => ({ name: d.label || 'Unknown camera', id: String(i) }));
      } catch (e) {
        console.warn('[Camera] périphériques', e);
      }
      while (!stopped && video.current) {
        const v = video.current;
        if (v.videoWidth > 0 && store.getStatus().ack >= pending) {
          const canvas = document.createElement('canvas');
          canvas.width = v.videoWidth;
          canvas.height = v.videoHeight;
          canvas.getContext('2d')?.drawImage(v, 0, 0);
          pending = client.stream(id, canvas.toDataURL('image/png'), devices);
          devices = undefined;
        }
        await new Promise((resolve) => setTimeout(resolve, rate));
      }
    })();
    return () => {
      stopped = true;
    };
  }, [active, ready, rate, store, client, id, video]);
  const shoot = () => {
    const v = video.current;
    let photo = '';
    if (ready && v && v.videoWidth > 0) {
      const canvas = document.createElement('canvas');
      canvas.width = v.videoWidth;
      canvas.height = v.videoHeight;
      canvas.getContext('2d')?.drawImage(v, 0, 0);
      photo = canvas.toDataURL('image/png');
    }
    client.files(id, photo ? [{ name: '', value: photo }] : []);
  };
  const thickness = focused ? num(read('FocusedBorderThickness')) ?? 4 : num(read('BorderThickness')) ?? 0;
  const color = cssColor(read(focused ? 'FocusedBorderColor' : 'BorderColor'));
  // Bordure de focus débordante (relevé : 4 px qui dépassent de 2 px), centrée sur le bord du contrôle
  const border: CSSProperties = thickness > 0
    ? { outline: `${thickness}px ${(word(read('BorderStyle')) ?? 'solid').toLowerCase()} ${color}`, outlineOffset: -thickness / 2 }
    : {};
  return (
    <div id={id} style={{ ...box, ...border }} {...nameProps(read)}>
      <button
        type="button"
        aria-label={active ? textOf(read('AccessibleLabel')) || tr`Prendre une photo` : NO_CAMERA()}
        title={textOf(read('Tooltip')) || undefined}
        disabled={!active}
        onClick={shoot}
        onFocus={() => setFocused(true)}
        onBlur={() => setFocused(false)}
        style={{ position: 'relative', width: '100%', height: '100%', padding: 0, border: 'none', background: 'transparent', cursor: active ? 'pointer' : 'default', outline: 'none', overflow: 'hidden', display: 'block' }}
      >
        {active ? <video ref={video} muted playsInline style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', objectFit: 'contain', transform: 'none' }} /> : <CameraOff />}
      </button>
    </div>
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
