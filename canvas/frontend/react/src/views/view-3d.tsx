// Famille MixedReality du catalogue : l'objet 3D (`ViewIn3D`), rendu par Babylon.js comme au player (relevé : Babylon 5),
// chargé au premier modèle affiché.
import { useEffect, useRef, useState, type CSSProperties } from 'react';
import type { ArcRotateCamera } from '@babylonjs/core/Cameras/arcRotateCamera';
import { ArrowCounterclockwise20Regular } from '@fluentui/react-icons/svg/arrow-counterclockwise';
import { nameProps } from '../a11y';
import { tr } from '../i18n';
import { bool, cssColor } from '../style';
import { textOf, type ViewProps } from './view';

// Babylon.js (Apache-2.0) : les seuls modules utilisés (pas l'index, qui tire tout le moteur), aides de scène (caméra,
// lumière, environnement par défaut) et chargeurs glTF/GLB, STL, OBJ
async function babylon() {
  const [{ Engine }, { Scene }, { Color4 }, { LoadAssetContainerAsync }] = await Promise.all([
    import('@babylonjs/core/Engines/engine'),
    import('@babylonjs/core/scene'),
    import('@babylonjs/core/Maths/math.color'),
    import('@babylonjs/core/Loading/sceneLoader'),
    import('@babylonjs/core/Helpers/sceneHelpers'),
    import('@babylonjs/loaders/glTF'),
    import('@babylonjs/loaders/STL'),
    import('@babylonjs/loaders/OBJ'),
  ]);
  return { Engine, Scene, Color4, LoadAssetContainerAsync };
}

// Extension du fichier (glb, gltf, stl, obj) d'après l'URL ; une data URI ou une URL sans extension : glb
function extension(url: string): string {
  const m = /\.(glb|gltf|stl|obj)(?:[?#]|$)/i.exec(url);
  return `.${m ? m[1]!.toLowerCase() : 'glb'}`;
}

// `Source` par défaut (relevé : le cube d'exemple de Microsoft, en ligne) et sa copie de secours, un cube maison ;
// environnement d'éclairage par défaut de Babylon (BabylonJS/Assets, CC BY 4.0) : tous deux servis par le front
const SAMPLE_CUBE = 'https://raw.githubusercontent.com/microsoft/experimental-pcf-control-assets/master/default_cube.glb';
const LOCAL_CUBE = '/babylon/default_cube.glb';
const ENVIRONMENT = '/babylon/environmentSpecular.env';

// Couleur CSS rgb(a) → composantes 0–1
function rgba(css: string | undefined): [number, number, number, number] {
  const m = /rgba?\(([^)]+)\)/.exec(css ?? '');
  const [r = 230, g = 235, b = 240, a = 1] = m ? m[1]!.split(',').map(Number) : [];
  return [r / 255, g / 255, b / 255, a];
}

type Action = 'rotateCw' | 'zoomOut' | 'up' | 'rotateCcw' | 'left' | 'right' | 'forward' | 'zoomIn' | 'down' | 'backward';

// Boutons clavier, transparents, aux bords du canvas (relevé, dans l'ordre du DOM) : action, titre, position, taille
const KEYS: [Action, () => string, CSSProperties][] = [
  ['rotateCw', () => tr`Faire pivoter le modèle dans le sens des aiguilles d’une montre`, { left: 0, top: 0 }],
  ['zoomOut', () => tr`Effectuer un zoom arrière sur le modèle`, { left: '47.5%', top: 0 }],
  ['up', () => tr`Déplacer le modèle vers le haut`, { left: '52.5%', top: 0 }],
  ['rotateCcw', () => tr`Faire pivoter le modèle dans le sens inverse des aiguilles d’une montre`, { right: 0, top: 0 }],
  ['left', () => tr`Déplacer le modèle vers la gauche`, { left: 0, top: '50%' }],
  ['right', () => tr`Déplacer le modèle vers la droite`, { right: 0, top: '50%' }],
  ['forward', () => tr`Faire pivoter le modèle vers l’avant`, { left: 0, bottom: 0 }],
  ['zoomIn', () => tr`Effectuer un zoom avant sur le modèle`, { left: '47.5%', bottom: 0 }],
  ['down', () => tr`Déplacer le modèle vers le bas`, { left: '52.5%', bottom: 0 }],
  ['backward', () => tr`Faire pivoter le modèle vers l’arrière`, { right: 0, bottom: 0 }],
];

const STEP = Math.PI / 12;

// Effet d'une action clavier sur la caméra orbitale (pas supposés : 15°, 10 % du rayon, 5 % du rayon)
function act(camera: ArcRotateCamera, action: Action) {
  const pan = camera.radius * 0.05;
  switch (action) {
    case 'rotateCw': camera.alpha -= STEP; break;
    case 'rotateCcw': camera.alpha += STEP; break;
    case 'forward': camera.beta -= STEP; break;
    case 'backward': camera.beta += STEP; break;
    case 'zoomIn': camera.radius *= 0.9; break;
    case 'zoomOut': camera.radius /= 0.9; break;
    case 'up': camera.target.y -= pan; break;
    case 'down': camera.target.y += pan; break;
    case 'left': camera.target.x += pan; break;
    case 'right': camera.target.x -= pan; break;
  }
}

/**
 * Objet 3D (relevé du player, rapport 2 §1) : le modèle de `Source` (URL ou data URI : glb, gltf, stl, obj) dans un canvas
 * WebGL sur fond `BackgroundFill` peint dans le canvas, caméra orbitale cadrée sur le modèle (rotation à la souris, zoom à
 * la molette) ; canvas `role=img` nommé par `AltText` ; 10 boutons clavier transparents aux bords (rotations, zooms,
 * déplacements) ; bouton rond « Réinitialiser » (44, bleu, `ShowReset`) qui rend la position initiale. Disabled et View
 * comme Edit (relevé : les boutons agissent encore). Éclairage par l'environnement par défaut de Babylon (supposé) ; pins
 * (`Items`, `Pins*`, `ShowPins`), dimensions (`Object*`, `Units`) et événements non rendus.
 */
export function ViewIn3DView({ id, read, box }: ViewProps) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const camera = useRef<ArcRotateCamera | null>(null);
  const initial = useRef<(() => void) | null>(null);
  const [error, setError] = useState(false);
  const source = textOf(read('Source'));
  const background = cssColor(read('BackgroundFill'));
  const alt = textOf(read('AltText'));

  useEffect(() => {
    const el = canvas.current;
    if (!el || !source || typeof WebGLRenderingContext === 'undefined') return;
    let live = true;
    let dispose = () => {};
    void babylon().then(async (B) => {
      if (!live) return;
      const engine = new B.Engine(el, true, { preserveDrawingBuffer: false, stencil: true });
      const scene = new B.Scene(engine);
      const [r, g, b, a] = rgba(background);
      scene.clearColor = new B.Color4(r, g, b, a);
      const resize = new ResizeObserver(() => engine.resize());
      resize.observe(el);
      dispose = () => { resize.disconnect(); engine.dispose(); };
      const load = (url: string) => B.LoadAssetContainerAsync(url, scene, { pluginExtension: extension(url) });
      try {
        // Cube d'exemple injoignable (hors ligne) : le cube maison servi par le front
        const container = await load(source).catch((e: unknown) => (source === SAMPLE_CUBE ? load(LOCAL_CUBE) : Promise.reject(e)));
        if (!live) return;
        container.addAllToScene();
        setError(false);
      } catch {
        if (live) setError(true);
      }
      // Caméra orbitale cadrée sur le modèle, éclairage et reflets de l'environnement par défaut de Babylon, servi par le front
      scene.createDefaultCameraOrLight(true, true, true);
      scene.createDefaultEnvironment({ createGround: false, createSkybox: false, environmentTexture: ENVIRONMENT });
      const cam = scene.activeCamera as ArcRotateCamera;
      const { alpha, beta, radius } = cam;
      const target = cam.target.clone();
      camera.current = cam;
      initial.current = () => { cam.alpha = alpha; cam.beta = beta; cam.radius = radius; cam.setTarget(target.clone()); };
      engine.runRenderLoop(() => scene.render());
    });
    return () => { live = false; camera.current = null; initial.current = null; dispose(); };
  }, [source, background]);

  const reset: CSSProperties = {
    position: 'absolute', right: 15, bottom: 15, width: 44, height: 44, padding: 0, borderRadius: 22, display: 'flex',
    alignItems: 'center', justifyContent: 'center', color: '#fff', cursor: 'pointer',
  };
  return (
    <div id={id} style={{ ...box, overflow: 'hidden' }} title={textOf(read('Tooltip')) || undefined} lang={nameProps(read).lang}>
      <div style={{ position: 'relative', width: '100%', height: '100%' }}>
        <canvas
          ref={canvas} role="img" tabIndex={0} style={{ width: '100%', height: '100%', display: 'block', outline: 'none', touchAction: 'none' }}
          aria-label={tr`Canevas interactif pour afficher et manipuler un modèle 3D, avec le texte de remplacement : ${alt}.`}
        />
        <div role="alert" style={{ position: 'absolute', left: 8, right: 8, top: 8, color: '#a4262c', fontSize: 12 }}>
          {error ? tr`Impossible de charger le modèle 3D.` : ''}
        </div>
        {KEYS.map(([action, title, place]) => (
          <button
            key={action} type="button" title={title()} aria-label={title()} onClick={() => camera.current && act(camera.current, action)}
            style={{
              position: 'absolute', ...place, width: action === 'rotateCw' || action === 'rotateCcw' ? 2.5 : 5, height: 5, padding: 0,
              border: 'none', background: 'transparent', borderRadius: action === 'rotateCw' || action === 'rotateCcw' ? 0 : 5,
            }}
          />
        ))}
        {bool(read('ShowReset')) !== false && (
          <button type="button" className="view3d-reset" title={tr`Réinitialiser`} style={reset} onClick={() => initial.current?.()}>
            <ArrowCounterclockwise20Regular style={{ width: 18, height: 18 }} />
            <span style={{ position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)' }}>{tr`Rétablir le modèle à la position initiale`}</span>
          </button>
        )}
      </div>
    </div>
  );
}
