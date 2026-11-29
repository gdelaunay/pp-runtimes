import { useCallback, useEffect, useRef, useState, type CSSProperties, type RefObject } from 'react';
import { focusRing, nameProps } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, isDisabled, num, word, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

// Lecteurs `Audio` et `Video` du player (relevé) : l'élément natif sans `controls`, `preload` metadata, volume 0.5 au
// chargement ; la barre est dessinée en HTML, texte blanc sur le `Fill` du contrôle. Relevés : la barre est un calque qui
// s'efface après 3 s sans mouvement de souris pendant la lecture et revient au premier mouvement, à l'arrêt et à la fin ;
// le volume ouvre un curseur (36 → 111 de large, 50 au départ, muet à 0) ; le plein écran couvre la sous-fenêtre de l'app ;
// les sous-titres d'une piste `captions` s'activent au bouton.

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
  const start = bool(read('Start')) === true;
  // Lus par les écouteurs natifs, posés une fois : la dernière valeur publiée
  const settings = useRef({ startTime, autoStart, loop, start });
  useEffect(() => { settings.current = { startTime, autoStart, loop, start }; }, [startTime, autoStart, loop, start]);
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
      const { startTime, autoStart, start: started } = settings.current;
      if (startTime > 0) m.currentTime = startTime;
      // `Start` vrai au chargement tente la lecture comme `AutoStart` (relevé : elle est bloquée par le navigateur, le
      // contrôle affiche alors l'état de lecture sans `OnStart`)
      if (!autoStart && !started) return;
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
  // Start : ses passages seulement, sa valeur au chargement étant déjà traitée par les métadonnées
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
const VolumeIcon = ({ muted }: { muted: boolean }) => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    <path d="M4 9h4l5-4v14l-5-4H4z" fill="currentColor" />
    {muted
      ? <path d="M16 9.5l5 5m0-5l-5 5" stroke="currentColor" strokeWidth="1.8" fill="none" strokeLinecap="round" />
      : <path d="M16 8.5a5 5 0 0 1 0 7M18.5 6a8.5 8.5 0 0 1 0 12" stroke="currentColor" strokeWidth="1.6" fill="none" strokeLinecap="round" />}
  </svg>
);
const FullscreenIcon = ({ exit }: { exit: boolean }) => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    {exit
      ? <path d="M9 4v5H4M15 4v5h5M20 15h-5v5M4 15h5v5" stroke="currentColor" strokeWidth="1.8" fill="none" />
      : <path d="M4 9V4h5M15 4h5v5M20 15v5h-5M9 20H4v-5" stroke="currentColor" strokeWidth="1.8" fill="none" />}
  </svg>
);

const CaptionsIcon = () => (
  <svg width={18} height={18} viewBox="0 0 24 24" aria-hidden="true">
    <rect x="3" y="6" width="18" height="12" rx="2" stroke="currentColor" strokeWidth="1.6" fill="none" />
    <path d="M7 11h4M13 11h4M7 14h6" stroke="currentColor" strokeWidth="1.6" />
  </svg>
);

// Temps affiché, avec son libellé masqué (« Temps écoulé », « Heure totale »)
function Clock({ label, seconds, width }: { label: string; seconds: number; width?: number }) {
  return (
    <div style={{ flex: 'none', position: 'relative', width, font: '12px "Segoe UI", sans-serif', color: WHITE }}>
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
        aria-label={tr`Barre de progression`}
        onChange={(e) => p.seek(Number(e.target.value))}
        onClick={(e) => e.stopPropagation()}
        style={{ position: 'absolute', inset: 0, width: '100%', margin: 0, opacity: 0, cursor: 'pointer' }}
      />
    </div>
  );
}

// Boutons de droite : volume (avec son curseur), sous-titres, plein écran (relevé : 36 × 36, le volume s'ouvre en 36 → 111)
function RightControls({ volume, onVolume, muted, captions, captionsOn, onCaptions, fullscreen, onFullscreen, dead, size }: {
  volume: number;
  onVolume: (v: number) => void;
  muted: boolean;
  captions: boolean;
  captionsOn: boolean;
  onCaptions: () => void;
  fullscreen: boolean;
  onFullscreen: () => void;
  dead: boolean;
  size: number;
}) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <div style={{ flex: 'none', display: 'flex', alignItems: 'center', width: open ? size * 3 + 3 : size, overflow: 'hidden', transition: 'width 0.2s' }}>
        <button
          type="button"
          style={{ ...iconButton, width: size, height: size }}
          aria-label={tr`Activer/désactiver le contrôle du volume`}
          title={tr`Activer/désactiver le contrôle du volume`}
          aria-expanded={open}
          disabled={dead}
          onClick={() => setOpen((o) => !o)}
        >
          <VolumeIcon muted={muted} />
        </button>
        <input
          type="range"
          min={0}
          max={100}
          value={volume}
          aria-label={tr`Niveau du volume`}
          disabled={dead}
          onChange={(e) => onVolume(Number(e.target.value))}
          style={{ width: size * 2 - 7, height: size, margin: 0, flex: 'none', opacity: open ? 1 : 0, visibility: open ? 'visible' : 'hidden', transition: 'visibility 0.2s, opacity 0.2s cubic-bezier(0, 1, 0.3, 1)' }}
        />
      </div>
      {captions && (
        <button
          type="button"
          style={{ ...iconButton, width: size, height: size }}
          aria-pressed={captionsOn}
          aria-label={tr`Légendes du bouton bascule`}
          title={tr`Légendes du bouton bascule`}
          onClick={onCaptions}
        >
          <CaptionsIcon />
        </button>
      )}
      <button
        type="button"
        style={{ ...iconButton, width: size, height: size }}
        aria-label={fullscreen ? tr`Quitter le plein écran` : tr`Plein écran`}
        title={fullscreen ? tr`Quitter le plein écran` : tr`Plein écran`}
        disabled={dead}
        onClick={onFullscreen}
      >
        <FullscreenIcon exit={fullscreen} />
      </button>
    </>
  );
}

const playLabel = (playing: boolean) => (playing ? tr`Interrompre` : tr`Lire`);

const source = (read: Read) => textOf(read('Media')) || undefined;

function frame(read: Read, box: CSSProperties): CSSProperties {
  return { ...box, ...boxStyle(read), ...focusRing(read), background: cssColor(read('Fill')), overflow: 'hidden', boxSizing: 'border-box', position: 'relative' };
}

// Calque de la barre : caché 3 s après le début de la lecture ou le dernier mouvement de souris, revenu au mouvement suivant,
// à l'arrêt et à la fin (relevé) ; fondu de 0,25 s
function useOverlay(playing: boolean) {
  const [shown, setShown] = useState(true);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const live = useRef(playing);
  useEffect(() => { live.current = playing; }, [playing]);
  const touch = useCallback(() => {
    setShown(true);
    if (timer.current) clearTimeout(timer.current);
    if (live.current) timer.current = setTimeout(() => setShown(false), 3000);
  }, []);
  // Départ, arrêt et fin de lecture : la barre revient, puis s'efface 3 s après le départ si la lecture continue
  useEffect(() => {
    if (timer.current) clearTimeout(timer.current);
    if (!playing) return undefined;
    timer.current = setTimeout(() => setShown(false), 3000);
    return () => { if (timer.current) clearTimeout(timer.current); };
  }, [playing]);
  return { shown, touch };
}

export function AudioView({ id, read, box }: ViewProps) {
  const ref = useRef<HTMLAudioElement>(null);
  const p = usePlayback(id, read, ref);
  const label = playLabel(p.playing);
  const disabled = isDisabled(read);
  const [volume, setVolume] = useState(50);
  const poster = textOf(read('Image'));
  const size = position(read);
  useEffect(() => {
    const m = ref.current;
    if (!m) return;
    m.volume = volume / 100;
    m.muted = volume === 0;
  }, [volume]);
  return (
    <div
      id={id}
      className="appmagic-audio-playback"
      style={{
        ...frame(read, box), display: 'flex', alignItems: 'center',
        ...(poster ? { backgroundImage: `url("${poster}")`, backgroundSize: size.size, backgroundRepeat: size.repeat, backgroundPosition: size.position } : {}),
      }}
      {...nameProps(read)}
    >
      <audio ref={ref} src={source(read)} preload="metadata" style={{ display: 'none' }} />
      {bool(read('ShowControls')) !== false && (
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, width: '100%', padding: '0 10px', boxSizing: 'border-box' }}>
          <button
            type="button"
            style={{ ...iconButton, width: 35, height: 35, borderRadius: '50%', border: `2px solid ${WHITE}`, boxSizing: 'border-box' }}
            aria-label={label}
            title={label}
            disabled={disabled}
            onClick={p.toggle}
          >
            {p.playing ? <PauseIcon size={18} /> : <PlayIcon size={18} />}
          </button>
          <Clock label={tr`Temps écoulé`} seconds={p.time} />
          <Progress p={p} style={{ flex: 1, minWidth: 0 }} />
          <Clock label={tr`Heure totale`} seconds={p.duration} />
          <RightControls volume={volume} onVolume={setVolume} muted={volume === 0} captions={false} captionsOn={false} onCaptions={() => {}} fullscreen={false} onFullscreen={() => {}} dead={disabled} size={35} />
        </div>
      )}
    </div>
  );
}

// `Image` d'un lecteur en fond : Centre sans échelle, Étirer en 100 % 100 %, Mosaïque répétée depuis le coin, Remplir en
// `cover` (relevé : mêmes correspondances pour l'`Audio` et la caméra)
export type BgPosition = { size: string; repeat: string; position: string };
export const MEDIA_FILL: BgPosition = { size: 'cover', repeat: 'no-repeat', position: '50% 50%' };
export const MEDIA_POSITION: Record<string, BgPosition> = {
  Fill: MEDIA_FILL,
  Fit: { size: 'contain', repeat: 'no-repeat', position: '50% 50%' },
  Center: { size: 'auto', repeat: 'no-repeat', position: '50% 50%' },
  Stretch: { size: '100% 100%', repeat: 'no-repeat', position: '50% 50%' },
  Tile: { size: 'auto', repeat: 'repeat', position: '0% 0%' },
};

// `ImagePosition` du lecteur, `Fill` par défaut
const position = (read: Read): BgPosition => MEDIA_POSITION[word(read('ImagePosition')) ?? ''] ?? MEDIA_FILL;

// Sous-titres (`ClosedCaptionsUrl`) : une piste `captions` du média, activée au bouton (relevé : bouton présent dès que
// l'URL est posée, `aria-pressed` faux, piste au mode « disabled », `crossorigin` anonyme)
export function VideoView({ id, read, box }: ViewProps) {
  const ref = useRef<HTMLVideoElement>(null);
  const track = useRef<HTMLTrackElement>(null);
  const p = usePlayback(id, read, ref);
  const disabled = isDisabled(read);
  const [volume, setVolume] = useState(50);
  const [fullscreen, setFullscreen] = useState(false);
  const [captionsOn, setCaptionsOn] = useState(false);
  const { shown, touch } = useOverlay(p.playing);
  const label = playLabel(p.playing);
  const captions = textOf(read('ClosedCaptionsUrl'));
  const poster = textOf(read('Image'));
  const size = position(read);

  useEffect(() => {
    const m = ref.current;
    if (!m) return;
    m.volume = volume / 100;
    m.muted = volume === 0;
  }, [volume]);
  // Mode de la piste, comme au player : « disabled » au départ, « showing » une fois le bouton pressé
  useEffect(() => {
    if (track.current?.track) track.current.track.mode = captionsOn ? 'showing' : 'disabled';
  }, [captionsOn, captions]);
  useEffect(() => {
    if (!fullscreen) return;
    const escape = (e: KeyboardEvent) => { if (e.key === 'Escape') setFullscreen(false); };
    globalThis.addEventListener('keydown', escape);
    return () => globalThis.removeEventListener('keydown', escape);
  }, [fullscreen]);

  const controls = bool(read('ShowControls')) !== false && (
    <div
      className={shown ? 'appmagic-video-playback-controls-container show-overlay' : 'appmagic-video-playback-controls-container'}
      style={{ position: 'absolute', inset: 0, display: disabled ? 'none' : 'flex', flexDirection: 'column', opacity: shown ? 1 : 0, transition: 'opacity 0.25s' }}
    >
      <button type="button" style={{ ...iconButton, flex: 1, width: '100%', minHeight: 0 }} aria-label={`${label} `} title={label} aria-hidden={!shown} tabIndex={shown ? undefined : -1} onClick={p.toggle}>
        {p.playing ? <PauseIcon size={100} /> : <PlayIcon size={100} />}
      </button>
      <div style={{ flex: 'none', height: 50, padding: '0 24px', boxSizing: 'border-box', background: 'rgba(0, 0, 0, 0.5)', display: 'flex', flexDirection: 'column', justifyContent: 'flex-end' }}>
        <Progress p={p} style={{ height: 8 }} />
        <div style={{ height: 42, display: 'flex', alignItems: 'center', gap: 6 }}>
          <Clock label={tr`Temps écoulé`} seconds={p.time} width={48} />
          <span style={{ flex: 'none', font: '12px "Segoe UI", sans-serif', color: WHITE }}>/</span>
          <Clock label={tr`Heure totale`} seconds={p.duration} width={48} />
          <div style={{ flex: 1 }} />
          <RightControls
            volume={volume} onVolume={setVolume} muted={volume === 0}
            captions={!!captions} captionsOn={captionsOn} onCaptions={() => setCaptionsOn((on) => !on)}
            fullscreen={fullscreen} onFullscreen={() => setFullscreen((f) => !f)}
            dead={disabled} size={36}
          />
        </div>
      </div>
    </div>
  );

  // Plein écran dans la sous-fenêtre de l'app (relevé : le plein écran du navigateur n'est pas demandé), sur le `Fill`
  const outer: CSSProperties = fullscreen
    ? { position: 'fixed', inset: 0, zIndex: 3001, background: cssColor(read('Fill')) ?? '#0f6cbd', display: 'flex' }
    : {
        ...frame(read, box),
        ...(poster ? { backgroundImage: `url("${poster}")`, backgroundSize: size.size, backgroundRepeat: size.repeat, backgroundPosition: size.position } : {}),
      };
  return (
    <div id={id} className="appmagic-video-playback" style={outer} {...nameProps(read)} onMouseMove={touch} onFocus={touch}>
      <video
        ref={ref}
        src={source(read)}
        poster={poster || undefined}
        preload="metadata"
        playsInline
        crossOrigin={captions ? 'anonymous' : undefined}
        style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', objectFit: 'contain' }}
      >
        <track ref={track} kind="captions" src={captions || undefined} />
      </video>
      {controls}
    </div>
  );
}
