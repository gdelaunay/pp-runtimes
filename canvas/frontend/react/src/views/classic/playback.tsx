import { useEffect, useRef, useState, type CSSProperties, type ReactNode, type RefObject } from 'react';
import { nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, num, word, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

// Lecteurs `Audio` et `Video` du player (relevé) : l'élément natif sans `controls`, `preload` metadata, volume 0.5 au
// chargement ; la barre est dessinée en HTML, texte blanc sur le `Fill` du contrôle. Volume et plein écran : boutons
// affichés, comportement non relevé (inertes).

type Media = HTMLAudioElement | HTMLVideoElement;

interface Playback {
  playing: boolean;
  time: number;
  duration: number;
  toggle: () => void;
  seek: (t: number) => void;
}

// Événement natif → événement Power Apps. La pause qui précède `ended` n'en est pas un : à la fin, OnEnd seul et `Paused`
// reste faux (relevé)
const EVENTS: Record<string, 'Start' | 'Pause' | 'End' | undefined> = { play: 'Start', pause: 'Pause', ended: 'End' };

// Pilotage, par JS comme au player (les attributs natifs `autoplay` et `loop` restent faux) : `StartTime` place la tête aux
// métadonnées ; `AutoStart` lance la lecture ensuite ; `Loop` repart de 0 à la fin (OnEnd puis OnStart, pas d'OnPause) ;
// `Start` lance la lecture en passant à vrai (depuis 0 si le média est fini) et la met en pause en passant à faux.
// Lecture automatique bloquée par le navigateur : aucun message, le bouton affiche « Interrompre », `Paused` vaut faux sans
// OnStart ; un clic sur le bouton du lecteur la lance (relevé).
function usePlayback(id: string, read: Read, ref: RefObject<Media | null>): Playback {
  const { client } = useRuntime();
  const [playing, setPlaying] = useState(false);
  const [blocked, setBlocked] = useState(false);
  const [time, setTime] = useState(0);
  const [duration, setDuration] = useState(0);
  const startTime = num(read('StartTime')) ?? 0;
  const autoStart = bool(read('AutoStart')) === true;
  const loop = bool(read('Loop')) === true;
  // Lus par les écouteurs natifs, posés une fois : la dernière valeur publiée
  const settings = useRef({ startTime, autoStart, loop });
  useEffect(() => { settings.current = { startTime, autoStart, loop }; }, [startTime, autoStart, loop]);
  useEffect(() => {
    const m = ref.current;
    if (!m) return;
    m.volume = 0.5;
    const length = () => (Number.isFinite(m.duration) ? m.duration : 0);
    const sync = (e?: Event) => {
      setPlaying(!m.paused);
      setTime(m.currentTime);
      setDuration(length());
      if (!e || (e.type === 'pause' && m.ended)) return;
      if (e.type === 'play') setBlocked(false);
      client.playback(id, { time: m.currentTime, duration: length(), paused: m.paused && !m.ended }, EVENTS[e.type]);
    };
    const loaded = () => {
      const { startTime, autoStart } = settings.current;
      if (startTime > 0) m.currentTime = startTime;
      if (!autoStart) return;
      m.play().catch(() => {
        setBlocked(true);
        client.playback(id, { time: m.currentTime, duration: length(), paused: false });
      });
    };
    const ended = () => {
      if (!settings.current.loop) return;
      m.currentTime = 0;
      void m.play().catch(() => {});
    };
    const events = ['play', 'pause', 'ended', 'timeupdate', 'loadedmetadata', 'seeked'];
    for (const e of events) m.addEventListener(e, sync);
    m.addEventListener('loadedmetadata', loaded);
    m.addEventListener('ended', ended);
    sync();
    if (m.readyState >= HTMLMediaElement.HAVE_METADATA) loaded(); // métadonnées arrivées avant les écouteurs
    return () => {
      for (const e of events) m.removeEventListener(e, sync);
      m.removeEventListener('loadedmetadata', loaded);
      m.removeEventListener('ended', ended);
    };
  }, [id, ref, client]);
  // Start : ses passages seulement, pas sa valeur au chargement
  const start = bool(read('Start')) === true;
  const previous = useRef(start);
  useEffect(() => {
    const m = ref.current;
    if (!m || previous.current === start) return;
    previous.current = start;
    if (start) void m.play().catch(() => {});
    else m.pause();
  }, [start, ref]);
  return {
    playing: playing || blocked,
    time,
    duration,
    toggle: () => {
      const m = ref.current;
      if (!m) return;
      if (m.paused) void m.play().catch(() => {});
      else m.pause();
    },
    seek: (t) => { if (ref.current) ref.current.currentTime = t; },
  };
}

// « 00:00:12 » : heures, minutes, secondes entières
export function clock(seconds: number): string {
  const s = Math.max(0, Math.floor(seconds));
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${pad(Math.floor(s / 3600))}:${pad(Math.floor(s / 60) % 60)}:${pad(s % 60)}`;
}

const WHITE = '#ffffff';
const hidden: CSSProperties = { position: 'absolute', width: 1, height: 1, overflow: 'hidden', clipPath: 'inset(50%)' };
const iconButton: CSSProperties = { flex: 'none', padding: 0, border: 'none', background: 'transparent', color: WHITE, cursor: 'pointer', display: 'flex', alignItems: 'center', justifyContent: 'center' };

const PlayIcon = ({ size }: { size: number }) => (
  <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true"><path d="M8 5.5v13l10.5-6.5z" fill="currentColor" /></svg>
);
const PauseIcon = ({ size }: { size: number }) => (
  <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true"><path d="M7 5h3.5v14H7zM13.5 5H17v14h-3.5z" fill="currentColor" /></svg>
);
const VolumeIcon = () => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    <path d="M4 9h4l5-4v14l-5-4H4z" fill="currentColor" />
    <path d="M16 8.5a5 5 0 0 1 0 7M18.5 6a8.5 8.5 0 0 1 0 12" stroke="currentColor" strokeWidth="1.6" fill="none" strokeLinecap="round" />
  </svg>
);
const FullscreenIcon = () => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    <path d="M4 9V4h5M15 4h5v5M20 15v5h-5M9 20H4v-5" stroke="currentColor" strokeWidth="1.8" fill="none" />
  </svg>
);

const CaptionsIcon = () => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    <rect x="3" y="6" width="18" height="12" rx="2" stroke="currentColor" strokeWidth="1.6" fill="none" />
    <path d="M7 11h4M13 11h4M7 14h6" stroke="currentColor" strokeWidth="1.6" />
  </svg>
);

// Temps affiché, avec son libellé masqué (« Temps écoulé », « Heure totale »)
function Clock({ label, seconds }: { label: string; seconds: number }) {
  return (
    <div style={{ flex: 'none', position: 'relative', font: '12px "Segoe UI", sans-serif', color: WHITE }}>
      <span style={hidden}>{label}</span>
      {clock(seconds)}
    </div>
  );
}

// Barre de progression : piste 2 px, remplissage, pouce 20×20, et un `input` range transparent par-dessus
function Progress({ p, style }: { p: Playback; style?: CSSProperties }) {
  const ratio = p.duration > 0 ? Math.min(1, p.time / p.duration) : 0;
  return (
    <div style={{ position: 'relative', height: 20, display: 'flex', alignItems: 'center', ...style }}>
      <div style={{ position: 'absolute', left: 0, right: 0, height: 2, background: 'rgba(255, 255, 255, 0.4)' }} />
      <div style={{ position: 'absolute', left: 0, width: `${ratio * 100}%`, height: 2, background: 'rgba(255, 255, 255, 0.5)' }} />
      <div style={{ position: 'absolute', left: `calc(${ratio * 100}% - ${ratio * 20}px)`, width: 20, height: 20, borderRadius: '50%', background: WHITE }} />
      <input
        type="range"
        min={0}
        max={p.duration || 0}
        step="any"
        value={p.time}
        onChange={(e) => p.seek(Number(e.target.value))}
        onClick={(e) => e.stopPropagation()}
        style={{ position: 'absolute', inset: 0, width: '100%', margin: 0, opacity: 0, cursor: 'pointer' }}
      />
    </div>
  );
}

function VolumeButton({ size }: { size: number }) {
  return (
    <button type="button" style={{ ...iconButton, width: size, height: size }} aria-label={tr`Activer/désactiver le contrôle du volume`} title={tr`Activer/désactiver le contrôle du volume`}>
      <VolumeIcon />
    </button>
  );
}

const playLabel = (playing: boolean) => (playing ? tr`Interrompre` : tr`Lire`);

const source = (read: Read) => textOf(read('Media')) || undefined;

function frame(read: Read, box: CSSProperties): CSSProperties {
  return { ...box, ...boxStyle(read), background: cssColor(read('Fill')), overflow: 'hidden', boxSizing: 'border-box' };
}

export function AudioView({ id, read, box }: ViewProps) {
  const ref = useRef<HTMLAudioElement>(null);
  const p = usePlayback(id, read, ref);
  const label = playLabel(p.playing);
  return (
    <div id={id} className="appmagic-audio-playback" style={{ ...frame(read, box), display: 'flex', alignItems: 'center' }} {...nameProps(read)}>
      <audio ref={ref} src={source(read)} preload="metadata" style={{ display: 'none' }} />
      {bool(read('ShowControls')) !== false && (
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, width: '100%', padding: '0 10px', boxSizing: 'border-box' }}>
          <button
            type="button"
            style={{ ...iconButton, width: 35, height: 35, borderRadius: '50%', border: `2px solid ${WHITE}`, boxSizing: 'border-box' }}
            aria-label={label}
            title={label}
            onClick={p.toggle}
          >
            {p.playing ? <PauseIcon size={18} /> : <PlayIcon size={18} />}
          </button>
          <Clock label={tr`Temps écoulé`} seconds={p.time} />
          <Progress p={p} style={{ flex: 1, minWidth: 0 }} />
          <Clock label={tr`Heure totale`} seconds={p.duration} />
          <VolumeButton size={35} />
        </div>
      )}
    </div>
  );
}

// Affiche (`Image`) : l'attribut `poster` et le fond du conteneur à la fois ; `ImagePosition` règle la taille du fond, Fill
// `cover`, Fit `contain` (relevé) ; les autres positions ne sont pas relevées : pas de fond, l'affiche seule
const POSTER_SIZE: Record<string, string | undefined> = { Fill: 'cover', Fit: 'contain' };

// Sous-titres (`ClosedCaptionsUrl`) : un `<track kind="captions">` toujours présent, `crossorigin` et bouton sous-titres
// seulement avec une URL ; bouton inerte, l'activation n'est pas relevée (piste désactivée au player)
export function VideoView({ id, read, box }: ViewProps) {
  const ref = useRef<HTMLVideoElement>(null);
  const p = usePlayback(id, read, ref);
  const label = playLabel(p.playing);
  const captions = textOf(read('ClosedCaptionsUrl'));
  const poster = textOf(read('Image'));
  const size = POSTER_SIZE[word(read('ImagePosition')) ?? 'Fill'];
  const controls: ReactNode = bool(read('ShowControls')) !== false && (
    <div style={{ position: 'absolute', inset: 0, display: 'flex', flexDirection: 'column', ...(p.playing && { opacity: 0 }) }}>
      <button type="button" style={{ ...iconButton, flex: 1, width: '100%', minHeight: 0 }} aria-label={label} title={label} onClick={p.toggle}>
        {p.playing ? <PauseIcon size={100} /> : <PlayIcon size={100} />}
      </button>
      <div style={{ flex: 'none', height: 50, padding: '0 24px', boxSizing: 'border-box', background: 'rgba(0, 0, 0, 0.5)', display: 'flex', flexDirection: 'column', justifyContent: 'flex-end' }}>
        <Progress p={p} style={{ height: 8 }} />
        <div style={{ height: 42, display: 'flex', alignItems: 'center', gap: 6 }}>
          <Clock label={tr`Temps écoulé`} seconds={p.time} />
          <Clock label={tr`Heure totale`} seconds={p.duration} />
          <div style={{ flex: 1 }} />
          {captions && (
            <button type="button" style={{ ...iconButton, width: 36, height: 36 }} aria-pressed={false} aria-label={tr`Légendes du bouton bascule`} title={tr`Légendes du bouton bascule`}>
              <CaptionsIcon />
            </button>
          )}
          <VolumeButton size={36} />
          <button type="button" style={{ ...iconButton, width: 36, height: 36 }} aria-label={tr`Plein écran`} title={tr`Plein écran`}>
            <FullscreenIcon />
          </button>
        </div>
      </div>
    </div>
  );
  return (
    <div
      id={id}
      className="appmagic-video-playback"
      style={{ ...frame(read, box), ...(poster && size && { backgroundImage: `url("${poster}")`, backgroundSize: size, backgroundRepeat: 'no-repeat', backgroundPosition: 'center center' }) }}
      {...nameProps(read)}
    >
      <video
        ref={ref}
        src={source(read)}
        poster={poster || undefined}
        preload="metadata"
        playsInline
        crossOrigin={captions ? 'anonymous' : undefined}
        style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', objectFit: 'contain' }}
      >
        <track kind="captions" src={captions || undefined} />
      </video>
      {controls}
    </div>
  );
}
