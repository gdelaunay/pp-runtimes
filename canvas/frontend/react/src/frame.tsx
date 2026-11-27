import { Badge, Button, Divider, Label, Input, Text, ToggleButton } from '@fluentui/react-components';
import { Add20Regular } from '@fluentui/react-icons/svg/add';
import { AppGeneric20Regular } from '@fluentui/react-icons/svg/app-generic';
import { Desktop20Regular } from '@fluentui/react-icons/svg/desktop';
import { Phone20Regular } from '@fluentui/react-icons/svg/phone';
import { Subtract20Regular } from '@fluentui/react-icons/svg/subtract';
import { Tablet20Regular } from '@fluentui/react-icons/svg/tablet';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { tr } from './i18n';
import type { Layout } from './protocol';
import { useRuntime } from './runtime';
import { OverlayContext } from './overlay';
import { center, clamp, fit, type Size } from './scale';

/** Taille du cadre vide (aucune app) : sa base de référence, comme la conception pour une app. */
const BLANK: Size = { width: 1280, height: 800 };

const devices = (): { label: string; size: Size; icon: typeof Phone20Regular }[] => [
  { label: tr`Téléphone`, size: { width: 375, height: 667 }, icon: Phone20Regular },
  { label: tr`Tablette`, size: { width: 1024, height: 768 }, icon: Tablet20Regular },
  { label: tr`Bureau`, size: { width: 1280, height: 800 }, icon: Desktop20Regular },
];

/**
 * Sous-fenêtre de l'app : redimensionnable à la souris (poignées natives) ou en px, avec des presets d'appareils.
 * Fixe : le canvas de conception est mis à l'échelle dedans. Réactif : le canvas prend la taille de la sous-fenêtre,
 * qui est envoyée au moteur (`resize`) — c'est lui qui tient `App.Width/Height`, dont `Screen.Width/Height` dérivent.
 * La taille part de celle de conception : à monter avec une clé sur ces dimensions. Sans conception (aucune app
 * branchée), la boîte existe quand même, vide et réglable — la barre d'outils est la seule, toujours active.
 */
export function AppFrame({ layout: design, explorer, dropping, children }: { layout?: Layout | null; explorer?: ReactNode; dropping?: boolean; children: ReactNode }) {
  const responsive = design?.mode === 'Responsive';
  const { client } = useRuntime();
  const [frame, setFrame] = useState<Size>(() => design ?? BLANK);
  const box = useRef<HTMLDivElement>(null);
  const wrap = useRef<HTMLDivElement>(null);
  const seen = useRef<Size>({ width: 0, height: 0 });

  // Les poignées natives écrivent dans le DOM sans passer par React : on remet la taille observée dans l'état
  useEffect(() => {
    const element = box.current;
    if (!element || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(([entry]) => {
      if (!entry) return;
      const size = { width: clamp(entry.contentRect.width), height: clamp(entry.contentRect.height) };
      if (size.width === seen.current.width && size.height === seen.current.height) return;
      seen.current = size;
      setFrame(capRef.current(size));
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // Espace disponible de la scène : la sous-fenêtre ne peut ni déborder ni faire scroller la page, à l'étirement
  // des poignées comme aux inputs. Observé après celui du cadre : les tests posent la poignée sur la première
  // instance, qui doit rester l'observateur de la boîte.
  const [avail, setAvail] = useState<Size | null>(null);
  useEffect(() => {
    const element = wrap.current;
    if (!element || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(([entry]) => {
      if (!entry) return;
      setAvail({ width: Math.floor(entry.contentRect.width), height: Math.floor(entry.contentRect.height) });
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // Écran plus grand que la sous-fenêtre (sous `MinScreenWidth`/`MinScreenHeight`) : le canvas défile, sans mise à
  // l'échelle, et `App.Width/Height` perdent l'épaisseur des barres (relevé player : 1385 = 1400 − 15). Leur épaisseur
  // se lit sur le canvas, que l'apparition d'une barre redimensionne.
  const canvas = useRef<HTMLDivElement>(null);
  const overlay = useRef<HTMLDivElement>(null);
  const [bars, setBars] = useState<Size>({ width: 0, height: 0 });
  useEffect(() => {
    const element = canvas.current;
    if (!element || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(() => {
      const width = element.offsetWidth - element.clientWidth;
      const height = element.offsetHeight - element.clientHeight;
      setBars((current) => (current.width === width && current.height === height ? current : { width, height }));
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // En Réactif, la taille de la sous-fenêtre est l'affaire du moteur : rapportée à chaque changement — le player suit
  // `App.Width` en continu pendant le geste (relevé), et `ResizeObserver` ne tire déjà qu'une fois par image.
  // Un nouveau layout (runtime relancé) part de la taille de conception : la taille est renvoyée.
  useEffect(() => {
    if (!responsive) return;
    client.resize(frame.width - bars.width, frame.height - bars.height);
  }, [design, responsive, frame.width, frame.height, bars.width, bars.height, client]);

  const logical = responsive || !design ? frame : { width: design.width, height: design.height };
  const scale = responsive || !design ? { x: 1, y: 1 } : fit(frame, design, design.maintainAspectRatio);
  const drawn = { width: logical.width * scale.x, height: logical.height * scale.y };
  const offset = center(frame, drawn);
  const scaled = scale.x !== 1 || scale.y !== 1;

  // Ratio d'affichage : zoom visuel pur, comme une planche Figma. Inputs et poignées portent la taille VIRTUELLE
  // de l'app — celle que le moteur voit (`resize` en Réactif, breakpoints compris) ; le ratio ne la change jamais.
  // La boîte affichée = virtuel × ratio : à 50 %, une app de 1000 rend 1000 et occupe 500 px à l'écran. Les ±
  // accrochent les multiples de 5 (61 → + → 65, 61 → − → 60) ; la valeur s'écrit aussi directement.
  const [zoomPct, setZoomPct] = useState(100);
  // Brouillon de la saisie directe : « 5 » en cours de frappe ne se fait pas clumper sous les yeux ; à la sortie
  // du champ (ou au ±), l'affichage reprend la valeur normalisée
  const [zoomDraft, setZoomDraft] = useState<string | null>(null);
  // Ratio max : celui où la boîte remplit la scène ; au-delà, le zoom se bloque plutôt que de réduire l'app
  const maxZoom = avail
    ? Math.max(10, Math.min(400, Math.floor(Math.min(avail.width / frame.width, avail.height / frame.height) * 100)))
    : 400;
  const stepZoom = (up: boolean): void =>
    setZoomPct(Math.min(maxZoom, Math.max(10, (up ? Math.floor(zoomPct / 5) + 1 : Math.ceil(zoomPct / 5) - 1) * 5)));
  const view = zoomPct / 100;
  const phys = { width: Math.round(frame.width * view), height: Math.round(frame.height * view) };

  // Plafond de taille virtuelle : l'empreinte physique ne dépasse jamais la scène disponible — pas de débordement,
  // pas de scroll, on réduit la boîte. Les poignées s'y arrêtent d'elles-mêmes (max CSS) ; inputs, presets et
  // tailles observées passent par `cap`. `capRef` : les observateurs montés une fois voient le plafond du moment.
  const maxVirtual = avail
    ? { width: Math.max(120, Math.floor(avail.width / view)), height: Math.max(120, Math.floor(avail.height / view)) }
    : null;
  const cap = (size: Size): Size =>
    maxVirtual ? { width: Math.min(size.width, maxVirtual.width), height: Math.min(size.height, maxVirtual.height) } : size;
  const capRef = useRef(cap);
  // « latest ref » : les observateurs montés une fois lisent le plafond du moment dans leurs callbacks et
  // effets, jamais pendant le rendu ; l'écriture au rendu est le motif voulu, la règle compiler le refuse
  // eslint-disable-next-line react-hooks/immutability, react-hooks/refs
  capRef.current = cap;

  // L'espace rétrécit : une boîte trop grande est réduite sur-le-champ (le ratio, borné par `maxZoom`, ne la réduit jamais)
  useEffect(() => {
    if (!maxVirtual) return;
    setFrame((current) => (current.width > maxVirtual.width || current.height > maxVirtual.height ? capRef.current(current) : current));
    // deps voulues : les valeurs de l'espace, pas l'objet `maxVirtual` recréé à chaque rendu
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [avail?.width, avail?.height]);

  const presets = [
    ...(design ? [{ label: tr`Conception`, size: { width: design.width, height: design.height }, icon: AppGeneric20Regular }] : []),
    ...devices(),
  ];

  return (
    <div className="frame">
      {/* Panneau de réglages flottant en haut à droite : presets, largeur/hauteur, puis ratio. Il ne bouge pas
          quand le sélecteur d'app prend la place de la sous-fenêtre. */}
      <div className="devpanel" role="group" aria-label={tr`Réglages de la sous-fenêtre`}>
        <div className="presets">
          {design && <Badge appearance="tint" color="informative">{responsive ? tr`Réactif` : tr`Fixe`}</Badge>}
          {presets.map((preset) => {
            const Icon = preset.icon;
            return (
              <ToggleButton
                key={preset.label}
                size="small"
                appearance="subtle"
                icon={<Icon />}
                aria-label={preset.label}
                title={preset.label}
                checked={frame.width === preset.size.width && frame.height === preset.size.height}
                onClick={() => setFrame(cap(preset.size))}
              />
            );
          })}
        </div>
        <Divider />
        <div className="sizes">
          <span className="pair">
            <Label size="small">{tr`Largeur`}</Label>
            <Input size="small" type="number" min={120} value={String(frame.width)} style={{ width: 60 }} onChange={(_, data) => setFrame(cap({ ...frame, width: clamp(Number(data.value)) }))} />
          </span>
          <span className="pair">
            <Label size="small">{tr`Hauteur`}</Label>
            <Input size="small" type="number" min={120} value={String(frame.height)} style={{ width: 60 }} onChange={(_, data) => setFrame(cap({ ...frame, height: clamp(Number(data.value)) }))} />
          </span>
        </div>
        <Divider />
        <div className="zoom">
          <Button size="small" appearance="subtle" icon={<Subtract20Regular />} aria-label={tr`Diminuer le ratio`} title={tr`Diminuer le ratio (multiple de 5 inférieur)`} disabled={zoomPct <= 10} onClick={() => stepZoom(false)} />
          <span className="zoom-field">
            <Input
              size="small"
              type="text"
              inputMode="numeric"
              aria-label={tr`Ratio d'affichage`}
              value={zoomDraft ?? String(zoomPct)}
              style={{ width: 56, paddingRight: 16 }}
              onChange={(_, data) => {
                setZoomDraft(data.value);
                const n = Math.round(Number(data.value));
                if (data.value.trim() !== '' && Number.isFinite(n)) setZoomPct(Math.min(maxZoom, Math.max(10, n)));
              }}
              onBlur={() => setZoomDraft(null)}
            />
            <Text weight="semibold" className="zoom-suffix">%</Text>
          </span>
          <Button size="small" appearance="subtle" icon={<Add20Regular />} aria-label={tr`Augmenter le ratio`} title={tr`Augmenter le ratio (multiple de 5 supérieur)`} disabled={zoomPct >= maxZoom} onClick={() => stepZoom(true)} />
        </div>
      </div>
      {/* Panneau d'exploration à gauche, du même style que les réglages à droite : il se pose sur la scène, le
          cadre reste visible et vivant dessous */}
      {explorer && <div className="explorerpanel">{explorer}</div>}
      {/* Le dépôt voilé la scène et pose sa carte au centre, au style des autres panneaux : lâcher ici poste les
          octets au moteur (host.tsx) */}
      {dropping && (
        <>
          <div className="dropscrim" />
          <div className="droppanel" role="presentation">
            <Text weight="semibold" size={400}>{tr`Déposez pour ouvrir`}</Text>
            <Text size={200} className="hint">{tr`Déposer le fichier d’export de Studio : .msapp ou .zip.`}</Text>
          </div>
        </>
      )}
      <div className="boxwrap" ref={wrap}>
        {/* Empreinte à l'écran = taille physique ; la boîte garde sa taille virtuelle et est descendue au ratio */}
        <div className="phys" style={{ width: phys.width, height: phys.height }}>
        <div
          ref={box}
          className="box"
          style={{
            width: frame.width,
            height: frame.height,
            maxWidth: maxVirtual?.width,
            maxHeight: maxVirtual?.height,
            transform: view !== 1 ? `scale(${view})` : undefined,
          }}>
          {/* À vide aussi le canvas suit le ratio : le message est dessiné à l'échelle, pas le cadre */}
          <div
            ref={canvas}
            className={design ? 'canvas' : 'canvas blank'}
            style={{
              left: offset.x,
              top: offset.y,
              width: logical.width,
              height: logical.height,
              transform: scaled ? `scale(${scale.x},${scale.y})` : undefined,
            }}
          >
            <OverlayContext.Provider value={overlay}>{children}</OverlayContext.Provider>
          </div>
          {/* Calque plein écran (scan, capture) : toute la sous-fenêtre, hors du défilement et de l'échelle du canvas */}
          <div ref={overlay} className="app-overlay" />
        </div>
        </div>
      </div>
    </div>
  );
}


