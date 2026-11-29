// Famille MixedReality du catalogue : l'objet 3D (`ViewIn3D`), rendu par Babylon.js comme au player (relevé : Babylon 5),
// chargé au premier modèle affiché.
import { useEffect, useRef, useState, type CSSProperties } from 'react';
import type { ArcRotateCamera } from '@babylonjs/core/Cameras/arcRotateCamera';
import { ArrowCounterclockwise20Regular } from '@fluentui/react-icons/svg/arrow-counterclockwise';
import { Cube20Regular } from '@fluentui/react-icons/svg/cube';
import { Dismiss20Regular } from '@fluentui/react-icons/svg/dismiss';
import { nameProps } from '../a11y';
import { tr } from '../i18n';
import type { Value } from '../protocol';
import { bool, cssColor, num } from '../style';
import { useRuntime } from '../runtime';
import { textOf, type ViewProps } from './view';

// Babylon.js (Apache-2.0) : les seuls modules utilisés (pas l'index, qui tire tout le moteur), aides de scène (caméra,
// lumière, environnement par défaut) et chargeurs glTF/GLB, STL, OBJ
async function babylon() {
  const [{ Engine }, { Scene }, { Color4 }, { Vector3, Matrix }, { Viewport }, { LoadAssetContainerAsync }] = await Promise.all([
    import('@babylonjs/core/Engines/engine'),
    import('@babylonjs/core/scene'),
    import('@babylonjs/core/Maths/math.color'),
    import('@babylonjs/core/Maths/math.vector'),
    import('@babylonjs/core/Maths/math.viewport'),
    import('@babylonjs/core/Loading/sceneLoader'),
    import('@babylonjs/core/Helpers/sceneHelpers'),
    import('@babylonjs/loaders/glTF'),
    import('@babylonjs/loaders/STL'),
    import('@babylonjs/loaders/OBJ'),
  ]);
  return { Engine, Scene, Color4, Vector3, Matrix, Viewport, LoadAssetContainerAsync };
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

// Cadrage relevé : le modèle occupe 24,6 % de la largeur du canvas, vu de face et légèrement plongeant
const FRAME = 0.246;
const PITCH = 0.15;
// Diamètre d'une épingle, en fraction de la largeur du modèle non redimensionné (relevé : ≈ 11 px)
const PIN = 0.078;

// Unités de `Units` (catalogue : 3DViewer_Meters…) en mètres, taille des `Object*`
const UNITS: Record<string, number> = {
  Meters: 1, '3DViewer_Meters': 1, Centimeters: 0.01, '3DViewer_Centimeters': 0.01, Inches: 0.0254, '3DViewer_Inches': 0.0254,
  Feet: 0.3048, '3DViewer_Feet': 0.3048,
};

// Couleur CSS rgb(a) → composantes 0–1
function rgba(css: string | undefined): [number, number, number, number] {
  const m = /rgba?\(([^)]+)\)/.exec(css ?? '');
  const [r = 230, g = 235, b = 240, a = 1] = m ? m[1]!.split(',').map(Number) : [];
  return [r / 255, g / 255, b / 255, a];
}

/** Position d'une épingle dans l'espace du modèle (repère de Babylon, Y vers le haut). */
export interface Pin {
  x: number;
  y: number;
  z: number;
}

const rowsOf = (v: Value | undefined): Record<string, unknown>[] =>
  (Array.isArray(v) ? v.filter((r): r is Record<string, unknown> => typeof r === 'object' && r !== null) : []);

const count = (v: unknown): number => (typeof v === 'number' && Number.isFinite(v) ? v : Number(v) || 0);

/** Rayon de caméra qui place un modèle de largeur `width` à `fraction` de la largeur du canvas. */
export function frameRadius(width: number, fraction: number, fov: number, aspect: number): number {
  return width / 2 / (fraction * Math.tan(fov / 2) * aspect);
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

// Pas d'une rotation au clavier (relevé : une face devient un coin) ; pas d'un zoom (relevé : +6,4 % d'emprise)
const STEP = Math.PI / 12;
const ZOOM = 0.94;

// Effet d'une action clavier sur la caméra orbitale (déplacements : 5 % du rayon, non relevés)
function act(camera: ArcRotateCamera, action: Action) {
  const pan = camera.radius * 0.05;
  switch (action) {
    case 'rotateCw': camera.alpha -= STEP; break;
    case 'rotateCcw': camera.alpha += STEP; break;
    case 'forward': camera.beta -= STEP; break;
    case 'backward': camera.beta += STEP; break;
    case 'zoomIn': camera.radius *= ZOOM; break;
    case 'zoomOut': camera.radius /= ZOOM; break;
    case 'up': camera.target.y -= pan; break;
    case 'down': camera.target.y += pan; break;
    case 'left': camera.target.x += pan; break;
    case 'right': camera.target.x -= pan; break;
  }
}

/**
 * Objet 3D (relevé du player) : le modèle de `Source` (URL ou data URI : glb, gltf, stl, obj) dans un canvas WebGL sur fond
 * `BackgroundFill` peint dans le canvas, caméra orbitale cadrée sur le modèle à 24,6 % de la largeur, de face et
 * légèrement plongeante (rotation à la souris, zoom à la molette) ; canvas `role=img` nommé par `AltText`. 10 boutons
 * clavier transparents aux bords (rotations, zooms, déplacements) ; bouton rond « Réinitialiser » (44, bleu, `ShowReset`)
 * qui rend la position initiale. Épingles (`Items`, `PinsX/Y/Z`, `ShowPins`, `MaxPins`) posées sur le modèle : disque bleu
 * à liseré blanc, anneau et point blancs une fois sélectionnée, clic → `OnSelect` et `Selected` ; quatre épingles d'exemple
 * quand `Items` est vide (rien à sélectionner au moteur : elles ne changent que l'affichage). `Object*` redimensionne le
 * modèle (`Units`), le cadrage suit. Le modèle chargé joue `OnModelLoad`.
 * Échec de `Source` : bloc d'erreur Fluent (icône, titre, formats, lien), sans boutons, et pas d'`OnModelLoad`. Disabled et
 * View comme Edit (relevé).
 */
export function ViewIn3DView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const canvas = useRef<HTMLCanvasElement>(null);
  const camera = useRef<ArcRotateCamera | null>(null);
  const initial = useRef<(() => void) | null>(null);
  const pinEls = useRef<(HTMLButtonElement | null)[]>([]);
  // Épingles à poser à chaque image, diamètre dans l'espace du modèle et sélection, tenus à jour par les rendus
  const placed = useRef<Pin[]>([]);
  const diameter = useRef(0);
  const chosen = useRef<number | null>(null);
  const [error, setError] = useState(false);
  const [focused, setFocused] = useState(false);
  const [selected, setSelected] = useState<number | null>(null);
  // Épingles d'exemple, posées sur le modèle au chargement (Items vide)
  const [samples, setSamples] = useState<Pin[]>([]);
  const source = textOf(read('Source'));
  const background = cssColor(read('BackgroundFill'));
  const alt = textOf(read('AltText'));
  const showPins = bool(read('ShowPins')) !== false;
  const maxPins = num(read('MaxPins')) ?? 1000;
  const width = num(read('ObjectWidth')) ?? 0;
  const height = num(read('ObjectHeight')) ?? 0;
  const depth = num(read('ObjectDepth')) ?? 0;
  const units = UNITS[textOf(read('Units'))] ?? 1;

  // Épingles d'Items : une par ligne, aux colonnes lues « __PinsX/Y/Z » publiées avec Items (Y compté vers le bas, relevé)
  const rows = rowsOf(read('Items')).slice(0, Math.max(0, maxPins));
  const pins: Pin[] = rows.map((row) => ({ x: count(row.__PinsX), y: -count(row.__PinsY), z: count(row.__PinsZ) }));
  const shown = rows.length > 0 ? pins : samples;
  const current = selected !== null && selected < shown.length ? selected : null;
  // Le rendu de la scène lit les épingles à poser et la sélection dans des refs (hors du rendu React)
  useEffect(() => {
    placed.current = shown;
    chosen.current = current;
  });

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
      let container;
      try {
        // Cube d'exemple injoignable (hors ligne) : le cube maison servi par le front
        container = await load(source).catch((e: unknown) => (source === SAMPLE_CUBE ? load(LOCAL_CUBE) : Promise.reject(e)));
        if (!live) return;
        container.addAllToScene();
      } catch {
        if (live) setError(true);
        return;
      }
      // Taille d'origine, puis échelle demandée par `Object*` (0 : dimension d'origine) sur la racine du modèle
      const before = scene.getWorldExtends((m) => m.isVisible && m.isEnabled());
      const size = before.max.subtract(before.min);
      const scale = new B.Vector3(
        width > 0 ? (width * units) / (size.x || 1) : 1,
        height > 0 ? (height * units) / (size.y || 1) : 1,
        depth > 0 ? (depth * units) / (size.z || 1) : 1,
      );
      for (const node of container.rootNodes) if ('scaling' in node) node.scaling = scale;
      for (const mesh of container.meshes) mesh.computeWorldMatrix(true);
      // Caméra orbitale cadrée sur le modèle, de face et légèrement plongeante ; éclairage et reflets de l'environnement par
      // défaut de Babylon, servi par le front
      scene.createDefaultCameraOrLight(true, true, true);
      scene.createDefaultEnvironment({ createGround: false, createSkybox: false, environmentTexture: ENVIRONMENT });
      const cam = scene.activeCamera as ArcRotateCamera;
      const bounds = scene.getWorldExtends((m) => m.isVisible && m.isEnabled());
      const center = bounds.min.add(bounds.max).scale(0.5);
      const model = bounds.max.subtract(bounds.min);
      cam.alpha = -Math.PI / 2;
      cam.beta = Math.PI / 2 - PITCH;
      cam.setTarget(center.clone());
      cam.radius = frameRadius(model.x || 1, FRAME, cam.fov, engine.getRenderWidth() / engine.getRenderHeight());
      cam.lowerRadiusLimit = cam.radius * 0.01;
      camera.current = cam;
      const start = { alpha: cam.alpha, beta: cam.beta, radius: cam.radius, target: cam.target.clone() };
      initial.current = () => { cam.alpha = start.alpha; cam.beta = start.beta; cam.radius = start.radius; cam.setTarget(start.target.clone()); };
      // Épingles d'exemple : posées sur le modèle (centre de la face avant, milieu de l'arête gauche, centre du sol et
      // milieu de l'arête du bas), d'après ses bornes d'origine
      setSamples([
        { x: center.x, y: center.y, z: before.max.z },
        { x: before.min.x, y: center.y, z: center.z },
        { x: center.x, y: before.min.y, z: center.z },
        { x: center.x, y: before.min.y, z: before.max.z },
      ]);
      // Les épingles suivent l'échelle du modèle ; leur diamètre est une fraction de sa largeur d'origine
      diameter.current = PIN * (size.x || 1) * Math.max(scale.x, scale.y, scale.z);
      scene.onAfterRenderObservable.add(() => {
        const matrix = scene.getTransformMatrix();
        const viewport = new B.Viewport(0, 0, 1, 1);
        const pixels = engine.getRenderHeight();
        placed.current.forEach((pin, i) => {
          const element = pinEls.current[i];
          if (!element) return;
          const world = new B.Vector3(pin.x, pin.y, pin.z).multiply(scale);
          const point = B.Vector3.Project(world, B.Matrix.Identity(), matrix, viewport);
          const distance = B.Vector3.Distance(cam.position, world);
          // Sélectionnée : anneau d'un peu plus du double du diamètre (relevé : 23 px contre 11)
          const size = (diameter.current / (2 * distance * Math.tan(cam.fov / 2))) * pixels * (chosen.current === i ? 2.1 : 1);
          element.style.left = `${point.x * 100}%`;
          element.style.top = `${point.y * 100}%`;
          element.style.width = `${size}px`;
          element.style.height = `${size}px`;
          element.style.visibility = point.z > 0 && point.z < 1 ? 'visible' : 'hidden';
        });
      });
      engine.runRenderLoop(() => scene.render());
      // Modèle chargé (relevé : OnModelLoad une fois par chargement, rien quand Source échoue)
      setError(false);
      client.model(id);
    });
    return () => {
      live = false;
      camera.current = null;
      initial.current = null;
      placed.current = [];
      dispose();
    };
    // Le modèle est rechargé quand sa source ou sa taille change (chaque chargement joue OnModelLoad)
  }, [source, background, width, height, depth, units, id, client]);

  const reset: CSSProperties = {
    position: 'absolute', right: 15, bottom: 15, width: 44, height: 44, padding: 0, borderRadius: 22, display: 'flex',
    alignItems: 'center', justifyContent: 'center', color: '#fff', cursor: 'pointer',
  };
  const pinStyle = (isSelected: boolean): CSSProperties => ({
    position: 'absolute', left: 0, top: 0, width: 11, height: 11, padding: 0, borderRadius: '50%', cursor: 'pointer',
    transform: 'translate(-50%, -50%)', boxSizing: 'border-box', visibility: 'hidden',
    // Sélectionnée : anneau fin bleu et point blanc au centre (relevé) ; sinon disque plein à liseré blanc
    background: isSelected ? '#fff' : 'rgb(0, 120, 212)',
    border: isSelected ? '1px solid rgb(122, 181, 227)' : '1px solid #fff',
  });
  const stack: CSSProperties = {
    width: '100%', height: '100%', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center',
    gap: 12, padding: 24, boxSizing: 'border-box', textAlign: 'center', color: 'rgb(50, 49, 48)',
  };
  return (
    <div id={id} style={{ ...box, overflow: 'hidden' }} title={textOf(read('Tooltip')) || undefined} lang={nameProps(read).lang}>
      <div style={{ position: 'relative', width: '100%', height: '100%' }}>
        <div style={{ width: '100%', height: '100%', boxShadow: focused ? 'inset 0 0 0 1px rgb(128, 128, 128)' : 'none' }}>
          <canvas
            ref={canvas} role="img" tabIndex={0}
            style={{ width: '100%', height: '100%', display: error ? 'none' : 'block', outline: 'none', touchAction: 'none' }}
            aria-label={tr`Canevas interactif pour afficher et manipuler un modèle 3D, avec le texte de remplacement : ${alt}.`}
            onFocus={() => setFocused(true)}
            onBlur={() => setFocused(false)}
          />
        </div>
        {error && (
          <div style={stack}>
            <span style={{ position: 'relative', width: 95, height: 95, display: 'block', color: 'rgb(50, 49, 48)' }}>
              <Cube20Regular style={{ width: 95, height: 95 }} />
              <Dismiss20Regular style={{ position: 'absolute', right: -8, bottom: -8, width: 40, height: 40 }} />
            </span>
            <div style={{ fontSize: 24, fontWeight: 700 }}>{tr`Impossible d’afficher le contenu`}</div>
            <div style={{ fontSize: 24, fontWeight: 400 }}>{tr`Afficher en 3D peut uniquement afficher le contenu 3D aux formats GLB, OBJ ou STL.`}</div>
            <a href="https://go.microsoft.com/fwlink/?linkid=2125059" style={{ fontSize: 24, color: 'rgb(0, 120, 212)' }}>
              {tr`Découvrez comment convertir votre contenu.`}
            </a>
          </div>
        )}
        {!error && showPins && shown.map((_pin, i) => (
          <button
            key={i} type="button" aria-label={tr`Épingle ${i + 1}`} style={pinStyle(current === i)}
            ref={(el) => { pinEls.current[i] = el; }}
            // Épingles d'exemple (Items vide) : aucune ligne à désigner, le moteur n'a rien à sélectionner
            onClick={() => { setSelected(i); if (rows.length > 0) client.pin(id, i); }}
          />
        ))}
        {!error && KEYS.map(([action, title, place]) => (
          <button
            key={action} type="button" title={title()} aria-label={title()} onClick={() => camera.current && act(camera.current, action)}
            style={{
              position: 'absolute', ...place, width: action === 'rotateCw' || action === 'rotateCcw' ? 2.5 : 5, height: 5, padding: 0,
              border: 'none', background: 'transparent', borderRadius: action === 'rotateCw' || action === 'rotateCcw' ? 0 : 5,
            }}
          />
        ))}
        {!error && bool(read('ShowReset')) !== false && (
          <button type="button" className="view3d-reset" title={tr`Réinitialiser`} style={reset} onClick={() => initial.current?.()}>
            <ArrowCounterclockwise20Regular style={{ width: 18, height: 18 }} />
            <span style={{ position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)' }}>{tr`Rétablir le modèle à la position initiale`}</span>
          </button>
        )}
      </div>
    </div>
  );
}
