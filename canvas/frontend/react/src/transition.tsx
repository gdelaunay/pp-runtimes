// ScreenTransition, comme au player (relevé DOM) : 250 ms, ease-out (15 % du trajet à 10 % du temps, 58 % à 31 %, 95 % à
// 73 %), translations de la largeur de l'écran. Fade : l'écran entrant passe de 0 à 1 par-dessus l'autre ; Cover / CoverRight :
// il entre par la droite / la gauche par-dessus ; UnCover / UnCoverRight : l'écran quitté part à gauche / à droite et découvre
// l'autre, immobile dessous. L'écran quitté est une copie figée de son DOM, retirée à la fin (le store n'a plus ses valeurs).
import { Component, createRef, type ReactNode } from 'react';

const DURATION = 250;
const EASING = 'cubic-bezier(0.25, 0.46, 0.45, 0.94)';

type Motion = { incoming: boolean; keyframes: Keyframe[] };

const MOTIONS: Record<string, Motion> = {
  Fade: { incoming: true, keyframes: [{ opacity: 0 }, { opacity: 1 }] },
  Cover: { incoming: true, keyframes: [{ transform: 'translateX(100%)' }, { transform: 'none' }] },
  CoverRight: { incoming: true, keyframes: [{ transform: 'translateX(-100%)' }, { transform: 'none' }] },
  UnCover: { incoming: false, keyframes: [{ transform: 'none' }, { transform: 'translateX(-100%)' }] },
  UnCoverRight: { incoming: false, keyframes: [{ transform: 'none' }, { transform: 'translateX(100%)' }] },
};

interface Props {
  /** Nom de l'écran courant : son changement déclenche la transition. */
  screen: string | null;
  transition: string | null;
  children: ReactNode;
}

/** Hôte de l'écran courant : anime l'arrivée d'un nouvel écran selon sa `ScreenTransition`. */
export class ScreenTransitionHost extends Component<Props> {
  private host = createRef<HTMLDivElement>();
  private current = createRef<HTMLDivElement>();

  // Copie de l'écran quitté, prise avant que React ne le remplace
  getSnapshotBeforeUpdate(prev: Props): HTMLElement | null {
    const motion = this.props.transition ? MOTIONS[this.props.transition] : undefined;
    if (prev.screen === this.props.screen || !prev.screen || !motion || !this.current.current) return null;
    return this.current.current.cloneNode(true) as HTMLElement;
  }

  componentDidUpdate(_: Props, __: unknown, leaving: HTMLElement | null): void {
    const host = this.host.current;
    const current = this.current.current;
    const motion = this.props.transition ? MOTIONS[this.props.transition] : undefined;
    if (!leaving || !host || !current || !motion) return;
    leaving.setAttribute('aria-hidden', 'true');
    leaving.inert = true;
    leaving.className = 'screen-leaving';
    // Entrant par-dessus (Fade, Cover…) : la copie dessous ; sortant par-dessus (UnCover…) : la copie dessus
    if (motion.incoming) host.insertBefore(leaving, current);
    else host.appendChild(leaving);
    const moving = motion.incoming ? current : leaving;
    if (typeof moving.animate !== 'function') {
      leaving.remove();
      return;
    }
    const animation = moving.animate(motion.keyframes, { duration: DURATION, easing: EASING });
    const done = () => leaving.remove();
    animation.onfinish = done;
    animation.oncancel = done;
  }

  render(): ReactNode {
    return (
      <div ref={this.host} className="screen-host">
        <div ref={this.current} className="screen-current">
          {this.props.children}
        </div>
      </div>
    );
  }
}
