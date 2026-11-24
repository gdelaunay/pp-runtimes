import { targetOfCellKey } from './keys';
import type { AppTheme, Batch, Confirmation, Layout, NotificationType, ScreenTree, Value } from './protocol';

/** Bandeau de `Notify` affiché, dans l'ordre des appels. `once` : bandeau intégré du player, une fois par session. */
export interface Notice {
  id: number;
  text: string;
  type: NotificationType;
  once?: boolean;
}

/** Cible de `SetFocus` d'un lot : la cible et le numéro du lot qui l'apporte (deux lots sur la même cible : deux focus). */
export interface Focus {
  batch: number;
  target: string;
}

/** État global du runtime : ce qui ne dépend pas d'un contrôle. */
export interface Status {
  connected: boolean;
  busy: boolean;
  /** Dernier `seq` traité ; un `ack: null` (timer) ne le change pas. */
  ack: number;
  error: string | null;
  screen: ScreenTree | null;
  /** `ScreenTransition` de l'arrivée sur l'écran courant (null : aucune). */
  transition: string | null;
  /** Réglages d'affichage de l'app, reçus au démarrage (null avant). */
  layout: Layout | null;
  /** Thème moderne de l'app, reçu au démarrage puis à chaque changement (null avant). */
  theme: AppTheme | null;
  /** Focus demandé par le moteur pendant l'action traitée (null : rien à poser). */
  focus: Focus | null;
  /** Question de `Confirm` en attente de réponse (null : aucune). */
  confirm: Confirmation | null;
  /** Bandeaux de `Notify` affichés, le premier appel en haut. */
  notices: Notice[];
}

/**
 * Miroir de l'état tenu par le runtime : le moteur est la seule source de l'état, ici on n'applique
 * que ce qu'il publie. Chaque cible (contrôle, galerie) porte le numéro du dernier lot qui l'a
 * touchée : un contrôle ne se re-rend que si ce numéro change.
 */
export class Store {
  private status: Status = {
    connected: false, busy: false, ack: 0, error: null, screen: null, transition: null, layout: null, theme: null, focus: null, confirm: null,
    notices: [],
  };
  private noticeIds = 0;
  // Bandeaux intégrés (`once`) fermés dans la session : ils ne reviennent pas (relevé au player web)
  private onceDismissed = new Set<string>();
  private props = new Map<string, Value>();
  private rows = new Map<string, string[]>();
  private selected = new Map<string, string[]>();
  private texts = new Map<string, string[]>();
  private versions = new Map<string, number>();
  private batches = 0;
  private listeners = new Set<() => void>();

  subscribe = (onChange: () => void): (() => void) => {
    this.listeners.add(onChange);
    return () => this.listeners.delete(onChange);
  };

  getStatus = (): Status => this.status;
  get = (key: string): Value | undefined => this.props.get(key);
  rowsOf = (key: string): string[] | undefined => this.rows.get(key);
  selectedOf = (key: string): string[] | undefined => this.selected.get(key);
  textsOf = (key: string): string[] | undefined => this.texts.get(key);
  version = (target: string): number => this.versions.get(target) ?? 0;

  setConnected(connected: boolean): void {
    // Déconnecté : la question en cours est perdue (le runtime reprend l'action par un refus)
    this.status = { ...this.status, connected, confirm: connected ? this.status.confirm : null };
    this.notify();
  }

  /** Question de `Confirm` à afficher ; `null` : répondue. */
  setConfirm(confirm: Confirmation | null): void {
    this.status = { ...this.status, confirm };
    this.notify();
  }

  /**
   * Pose un bandeau de `Notify` sous les autres (pas de dédoublonnage : relevé au player) ; retiré après `timeout` ms, 0 : à
   * sa fermeture seulement. `once` : bandeau intégré du player — affiché tant qu'il n'a pas été fermé, et une fois fermé ne
   * revient pas de la session (relevé). Rend son numéro (0 : rien posé).
   */
  addNotice(text: string, type: NotificationType, timeout: number, once = false): number {
    if (once && (this.onceDismissed.has(text) || this.status.notices.some((n) => n.once && n.text === text))) return 0;
    const id = ++this.noticeIds;
    this.status = { ...this.status, notices: [...this.status.notices, { id, text, type, ...(once ? { once: true } : {}) }] };
    this.notify();
    if (timeout > 0) setTimeout(() => this.dismissNotice(id), timeout);
    return id;
  }

  /** Retire un bandeau (fermé, ou son délai écoulé) ; les suivants remontent. */
  dismissNotice(id: number): void {
    const notice = this.status.notices.find((n) => n.id === id);
    if (!notice) return;
    if (notice.once) this.onceDismissed.add(notice.text);
    this.status = { ...this.status, notices: this.status.notices.filter((n) => n.id !== id) };
    this.notify();
  }

  /** Applique un lot du runtime en une fois : arbre, lignes, puis valeurs. */
  apply(batch: Batch): void {
    const n = ++this.batches;
    if (batch.screen !== undefined) {
      // Nouvel écran : les valeurs de l'écran précédent ne comptent plus.
      this.props.clear();
      this.rows.clear();
      this.selected.clear();
      this.texts.clear();
      this.versions.clear();
    }
    for (const [key, ids] of Object.entries(batch.rows ?? {})) {
      this.rows.set(key, ids);
      this.versions.set(key, n);
    }
    for (const [key, ids] of Object.entries(batch.selected ?? {})) {
      this.selected.set(key, ids);
      this.versions.set(key, n);
    }
    for (const [key, list] of Object.entries(batch.texts ?? {})) {
      this.texts.set(key, list);
      this.versions.set(key, n);
    }
    for (const [key, value] of Object.entries(batch.props ?? {})) {
      this.props.set(key, value);
      this.versions.set(targetOfCellKey(key) ?? key, n);
    }
    this.status = {
      connected: this.status.connected,
      busy: batch.busy,
      ack: typeof batch.ack === 'number' ? batch.ack : this.status.ack,
      error: batch.error ?? null,
      screen: batch.screen ?? this.status.screen,
      transition: batch.screen !== undefined ? (batch.transition ?? null) : this.status.transition,
      layout: batch.app ?? this.status.layout,
      theme: batch.theme ?? this.status.theme,
      // Un focus par lot reçu ; un lot qui n'en porte pas n'en pose plus (le moteur n'envoie `focus` que sur l'action qui le joue)
      focus: batch.focus === undefined ? null : { batch: n, target: batch.focus },
      confirm: this.status.confirm,
      notices: this.status.notices,
    };
    this.notify();
  }

  private notify(): void {
    for (const listener of this.listeners) listener();
  }
}
