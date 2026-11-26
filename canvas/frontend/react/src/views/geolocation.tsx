import { useCallback, useEffect, useRef, useState, type CSSProperties } from 'react';
import { nameProps } from '../a11y';
import { tr } from '../i18n';
import type { Value } from '../protocol';
import { useRuntime } from '../runtime';
import { bool, displayMode, num } from '../style';
import { textOf, type ViewProps } from './view';

// Pas d'état « Vérification… » (relevé au chargement du player web : attente de son pont natif, sans objet ici)
type Status = 'stopped' | 'tracking' | 'error';

// Codes d'erreur de l'API de géolocalisation → errorCode (forme relevée : « STATUS_UNAVAILABLE » ; valeurs supposées)
const ERRORS: Record<number, string> = { 1: 'PERMISSION_DENIED', 2: 'POSITION_UNAVAILABLE', 3: 'TIMEOUT' };

// Pastille de chaque état : erreur relevée ; les autres supposées (le player web ne fait qu'échouer)
const DOT: Record<Status, string> = { stopped: 'rgb(138, 136, 134)', tracking: 'rgb(16, 124, 16)', error: 'rgb(164, 38, 44)' };

// Distance en mètres entre deux positions (haversine)
function meters(a: GeolocationCoordinates, b: GeolocationCoordinates): number {
  const r = (d: number) => (d * Math.PI) / 180;
  const h = Math.sin(r(b.latitude - a.latitude) / 2) ** 2
    + Math.cos(r(a.latitude)) * Math.cos(r(b.latitude)) * Math.sin(r(b.longitude - a.longitude) / 2) ** 2;
  return 2 * 6371000 * Math.asin(Math.sqrt(h));
}

/**
 * Géolocalisation (aperçu, relevé du player web : bouton 200 × 64, fond `backgroundColor`, bordure 1 px #8A8886, rayon 4,
 * padding 4 10 ; une ligne d'état — pastille ronde de 10 et libellé en gras 14,08 — puis une consigne en 10 à 75 %). Écart
 * assumé : le player web échoue (« Erreur de suivi » / « Appuyez pour réessayer. », pastille #A4262C, relevés), le
 * runtime suit la position du navigateur. Un clic démarre ou arrête le suivi, comme `startTracking` / `stopTracking` à vrai ;
 * une position part au moteur (`locate`) au plus tous les `intervalMs`, ou dès un déplacement de `distanceFilterMeters`.
 * États « arrêté » et « en cours », leurs textes et pastilles, `trackingStatus` (« stopped », « tracking ») : supposés.
 * Disabled et View (relevé) : bouton désactivé, opacité 0,72, curseur d'attente.
 */
export function GeolocationView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const [status, setStatus] = useState<Status>('stopped');
  const watch = useRef<number | null>(null);
  const last = useRef<{ coords: GeolocationCoordinates; at: number } | null>(null);
  const interval = num(read('intervalMs')) ?? 30000;
  const distance = num(read('distanceFilterMeters')) ?? 10;
  const editable = displayMode(read) === 'Edit';
  const send = useCallback((values: Record<string, Value>) => client.locate(id, values), [client, id]);

  const stop = useCallback(() => {
    if (watch.current !== null) navigator.geolocation.clearWatch(watch.current);
    watch.current = null;
    setStatus('stopped');
    send({ isTracking: false, trackingStatus: 'stopped' });
  }, [send]);

  const start = useCallback(() => {
    if (watch.current !== null) return;
    if (!('geolocation' in navigator)) {
      setStatus('error');
      send({ isTracking: false, trackingStatus: 'error', errorCode: 'POSITION_UNAVAILABLE', errorMessage: tr`Géolocalisation indisponible dans ce navigateur.` });
      return;
    }
    setStatus('tracking');
    send({ isTracking: true, trackingStatus: 'tracking', errorCode: '', errorMessage: '' });
    watch.current = navigator.geolocation.watchPosition(
      ({ coords, timestamp }) => {
        const previous = last.current;
        if (previous && timestamp - previous.at < interval && meters(previous.coords, coords) < distance) return;
        last.current = { coords, at: timestamp };
        send({
          latitude: coords.latitude, longitude: coords.longitude, accuracy: coords.accuracy, altitude: coords.altitude ?? 0,
          heading: coords.heading ?? 0, speed: coords.speed ?? 0, timestampMs: String(timestamp), foregroundPermission: true,
        });
      },
      (error) => {
        if (watch.current !== null) navigator.geolocation.clearWatch(watch.current);
        watch.current = null;
        setStatus('error');
        send({
          isTracking: false, trackingStatus: 'error', errorCode: ERRORS[error.code] ?? 'POSITION_UNAVAILABLE', errorMessage: error.message,
          ...(error.code === 1 ? { foregroundPermission: false } : {}),
        });
      },
      { enableHighAccuracy: true, maximumAge: interval },
    );
  }, [send, interval, distance]);

  // Suivi coupé au démontage
  useEffect(() => () => {
    if (watch.current !== null) navigator.geolocation.clearWatch(watch.current);
  }, []);

  // startTracking / stopTracking passés à vrai : après le rendu
  const startTracking = bool(read('startTracking')) === true;
  const stopTracking = bool(read('stopTracking')) === true;
  useEffect(() => {
    if (!startTracking) return;
    const t = setTimeout(start);
    return () => clearTimeout(t);
  }, [startTracking, start]);
  useEffect(() => {
    if (!stopTracking) return;
    const t = setTimeout(stop);
    return () => clearTimeout(t);
  }, [stopTracking, stop]);

  const label = { stopped: tr`Suivi arrêté`, tracking: tr`Suivi en cours`, error: tr`Erreur de suivi` }[status];
  const hint = { stopped: tr`Appuyez pour démarrer.`, tracking: tr`Appuyez pour arrêter.`, error: tr`Appuyez pour réessayer.` }[status];
  const action = {
    stopped: tr`Démarrer le suivi de la localisation en arrière-plan`,
    tracking: tr`Arrêter le suivi de la localisation en arrière-plan`,
    error: tr`Réessayer le suivi de la localisation en arrière-plan`,
  }[status];
  const disabled = !editable;
  const button: CSSProperties = {
    width: '100%', height: '100%', boxSizing: 'border-box', padding: '4px 10px', border: '1px solid rgb(138, 136, 134)', borderRadius: 4,
    background: textOf(read('backgroundColor')) || '#FFFFFF', display: 'flex', flexDirection: 'column', justifyContent: 'center', alignItems: 'flex-start',
    gap: 2, cursor: disabled ? 'wait' : 'pointer', opacity: disabled ? 0.72 : undefined, fontFamily: 'inherit', textAlign: 'left', color: '#323130',
  };
  return (
    <div id={id} className="geolocation-control" style={box} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      <button
        type="button"
        disabled={disabled}
        aria-label={textOf(read('AccessibleLabel')) || action}
        aria-pressed={status === 'tracking'}
        onClick={() => (status === 'tracking' ? stop() : start())}
        style={button}
      >
        <span style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
          <span style={{ width: 10, height: 10, borderRadius: '50%', background: DOT[status], flex: 'none' }} />
          <span style={{ fontSize: 14.08, fontWeight: 700 }}>{label}</span>
        </span>
        <span style={{ fontSize: 10, opacity: 0.75 }}>{hint}</span>
      </button>
    </div>
  );
}
