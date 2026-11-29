// Protocole UI ↔ runtime (docs/fr/protocol.md) : ce que le moteur envoie et ce
// qu'on lui renvoie. Un message par événement traité, appliqué en une frame.

export type Value = string | number | boolean | null | Record<string, unknown> | unknown[] | ValueError;

export interface ValueError {
  error: string;
}

export function isError(v: Value | undefined): v is ValueError {
  return typeof v === 'object' && v !== null && !Array.isArray(v) && typeof (v as ValueError).error === 'string';
}

export interface ScreenElement {
  name: string;
  control: string | null;
  parent: string | null;
  component: string | null;
  /** Variante du YAML, quand le contrôle en a une (galerie : hauteur flexible…). */
  variant?: string | null;
  /** `MetadataKey` du YAML : rôle du contrôle dans une carte générée (`FieldName`, `FieldValue`, `ErrorMessage`, `FieldRequired`). */
  metadataKey?: string | null;
}

export interface ScreenTree {
  name: string;
  elements: ScreenElement[];
  components: Record<string, ScreenElement[]>;
}

/** Réglages d'affichage de l'app, publiés au démarrage (`app`). */
export interface Layout {
  /** Fixed : le canvas de conception est mis à l'échelle dans la sous-fenêtre. Responsive : ses dimensions suivent la sous-fenêtre. */
  mode: 'Fixed' | 'Responsive';
  width: number;
  height: number;
  maintainAspectRatio: boolean;
  showStatusBar: boolean;
  /** Nom d'affichage de l'app (Properties.json), pour le bandeau et le titre de l'hôte. */
  name?: string;
  /** Écrans de l'app, dans l'ordre de l'archive, pour le panneau de navigation de l'hôte. */
  screens?: string[];
}

/**
 * Thème moderne de l'app, reçu au démarrage puis à chaque changement (`theme`) : le record `App.Theme` tel quel,
 * clés Power Fx comprises.
 */
export interface AppTheme {
  /** Nom du thème actif (`PowerAppsTheme` faute de règle dans l'archive). */
  Name: string;
  /** Liste CSS de la famille, applicable telle quelle (le moteur publie du texte, pas un énuméré). */
  Font: string;
  /** Les 16 teintes de la rampe de marque (`Darker70`…`Lighter80`) et le texte sur `Primary`, en `#rrggbbaa`. */
  Colors: Record<string, string>;
}

/** Message du runtime vers l'UI. */
export interface Batch {
  ack: number | null;
  busy: boolean;
  error?: string;
  app?: Layout;
  theme?: AppTheme;
  /** Cible de `SetFocus` jouée pendant l'action (clé de contrôle, `txtNom`, `btnOk#@3`) ; le front y pose le focus. */
  focus?: string;
  /** Effets sur le navigateur joués pendant les actions, dans l'ordre (`Launch`, `Copy`, `Download`, `Print`, `Notify`…). */
  effects?: Effect[];
  screen?: ScreenTree;
  /** `ScreenTransition` de l'arrivée sur `screen` (`Fade`, `Cover`, `UnCover`, `CoverRight`, `UnCoverRight`) ; absente : aucune. */
  transition?: string;
  rows?: Record<string, string[]>;
  selected?: Record<string, string[]>;
  /** Texte d'affichage par ligne des listes modernes (ItemDisplayText), aligné sur rows. */
  texts?: Record<string, string[]>;
  props?: Record<string, Value>;
}

/**
 * Effet sur le navigateur : `launch` ouvre `value` dans un nouvel onglet (`replace` : à la place de la page), `copy` copie
 * `value` dans le presse-papiers, `download` télécharge `value`, `print` imprime la page ; `save` garde les lignes `data` de
 * `SaveData` sous le nom `value`, `clear` efface celles du nom `value` (absent : toutes celles de l'app) ; `notify` pose un
 * bandeau de texte `value`, de type `type`, retiré après `timeout` ms (0 : à sa fermeture) ; `once` : bandeau intégré du
 * player, une fois par session (fermé, il ne revient pas).
 */
export interface Effect {
  kind: 'launch' | 'copy' | 'download' | 'print' | 'save' | 'clear' | 'notify';
  value?: string;
  replace?: boolean;
  data?: unknown;
  type?: NotificationType;
  timeout?: number;
  once?: boolean;
}

/** Type d'un bandeau de `Notify` (`NotificationType`). */
export type NotificationType = 'Information' | 'Error' | 'Warning' | 'Success';

/**
 * Question de `Confirm`, envoyée pendant l'action, qui attend la réponse (`confirmed`). Options absentes : textes par défaut
 * du front.
 */
export interface Confirmation {
  id: number;
  message: string;
  title?: string | null;
  subtitle?: string | null;
  confirmButton?: string | null;
  cancelButton?: string | null;
}

/** Réponse à `Confirm`, hors de la suite des événements (sans `seq`). */
export interface ConfirmAnswer {
  confirmed: number;
  value: boolean;
}

/** Ce que l'UI envoie au runtime, avant numérotation. */
/** Fichier déposé dans un `AddMedia` ou un `Attachments` : son nom et l'URI `appres://blobmanager/…` rendue par l'hôte. */
export interface FileItem {
  name: string;
  value: string;
}

export type EventFields =
  | { input: string; value: Value }
  | { change: string }
  | { select: string }
  | { pick: string; ids: string[] }
  | { scan: string; codes: { value: string; type: string }[] }
  | { stream: string; value: string; devices?: { name: string; id: string }[] }
  | { locate: string; values: Record<string, Value> }
  | { record: string; audio?: string }
  | { navigate: string }
  | { playback: string; time: number; duration: number; paused: boolean; event?: 'Start' | 'Pause' | 'End' }
  | { pdf: string; pages: number; error?: string; page?: number; zoom?: number; state?: boolean }
  | { chart: string; item: number; series: number }
  | { model: string }
  | { pin: string; item: number }
  | { viewport: string; from: number; count: number }
  | { sort: string; column: string | null; descending: boolean }
  | { search: string; text: string }
  | { files: string; items: FileItem[] }
  | { resize: { width: number; height: number } }
  | { heights: Record<string, number> };

/** Message de l'UI vers le runtime : `seq` croissant, renvoyé dans `ack`. */
export type Event = { seq: number } & EventFields;
