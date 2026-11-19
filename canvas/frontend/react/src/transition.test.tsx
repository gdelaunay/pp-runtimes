// @vitest-environment jsdom
import { act } from 'react';
import { createRoot } from 'react-dom/client';
import { describe, expect, it } from 'vitest';
import { ScreenTransitionHost } from './transition';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// ScreenTransition : copie figée de l'écran quitté, animée (UnCover) ou laissée dessous (Cover), retirée à la fin
describe('ScreenTransitionHost', () => {
  function mount() {
    const animated: { el: Element; keyframes: Keyframe[]; finish: () => void }[] = [];
    Element.prototype.animate = function (this: Element, keyframes: Keyframe[]) {
      const animation = { onfinish: null as (() => void) | null, oncancel: null };
      animated.push({ el: this, keyframes, finish: () => animation.onfinish?.() });
      return animation as unknown as Animation;
    } as Element['animate'];
    const host = document.createElement('div');
    document.body.append(host);
    const root = createRoot(host);
    const show = (screen: string, transition: string | null) =>
      act(() => root.render(<ScreenTransitionHost screen={screen} transition={transition}><p>{screen}</p></ScreenTransitionHost>));
    return { host, animated, show, unmount: () => act(() => root.unmount()) };
  }

  it('Cover : l écran entrant glisse par-dessus la copie du quitté', () => {
    const { host, animated, show, unmount } = mount();
    show('A', null);
    show('B', 'Cover');
    const leaving = host.querySelector('.screen-leaving')!;
    expect(leaving.textContent).toBe('A');
    expect(leaving.nextElementSibling?.className).toBe('screen-current');
    expect(animated[0]?.el.className).toBe('screen-current');
    expect(animated[0]?.keyframes[0]).toEqual({ transform: 'translateX(100%)' });
    animated[0]?.finish();
    expect(host.querySelector('.screen-leaving')).toBeNull();
    unmount();
  });

  it('UnCover : la copie du quitté part à gauche, dessus ; sans transition, rien', () => {
    const { host, animated, show, unmount } = mount();
    show('A', null);
    show('B', 'UnCover');
    expect(animated[0]?.el.classList.contains('screen-leaving')).toBe(true);
    expect(host.querySelector('.screen-host')?.lastElementChild?.classList.contains('screen-leaving')).toBe(true);
    animated[0]?.finish();
    show('C', null);
    expect(animated).toHaveLength(1);
    expect(host.querySelector('.screen-leaving')).toBeNull();
    unmount();
  });
});
