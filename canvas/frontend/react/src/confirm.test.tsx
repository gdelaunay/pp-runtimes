// @vitest-environment jsdom
import { FluentProvider, webLightTheme } from '@fluentui/react-components';
import { act } from 'react';
import { createRoot } from 'react-dom/client';
import { describe, expect, it } from 'vitest';
import { Client } from './client';
import { ConfirmDialog } from './confirm';
import { RuntimeProvider } from './runtime';
import { Store } from './store';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// Boîte de Confirm : textes de la question (défauts sinon), Confirmer rend vrai, Annuler faux, et la boîte se ferme
describe('ConfirmDialog', () => {
  function mount() {
    const sent: string[] = [];
    const store = new Store();
    const socket = { readyState: 1, send: (d: string) => sent.push(d), close() {} } as unknown as WebSocket;
    const client = new Client(store, 'ws://test', { open: () => socket });
    client.start();
    const host = document.createElement('div');
    document.body.append(host);
    const root = createRoot(host);
    act(() =>
      root.render(
        <FluentProvider theme={webLightTheme}>
          <RuntimeProvider runtime={{ store, client }}>
            <ConfirmDialog />
          </RuntimeProvider>
        </FluentProvider>,
      ),
    );
    const button = (text: string) => [...document.querySelectorAll('button')].find((b) => b.textContent === text)!;
    return { store, sent, button, unmount: () => act(() => root.unmount()) };
  }

  it('textes de la question, Confirmer rend vrai', () => {
    const { store, sent, button, unmount } = mount();
    act(() => store.setConfirm({ id: 1, message: 'Supprimer la tâche ?', title: 'Suppression', subtitle: 'Définitif', confirmButton: 'Supprimer' }));
    expect(document.body.textContent).toContain('Suppression');
    expect(document.body.textContent).toContain('Définitif');
    expect(document.body.textContent).toContain('Supprimer la tâche ?');
    act(() => button('Supprimer').click());
    expect(sent.map((d) => JSON.parse(d))).toEqual([{ confirmed: 1, value: true }]);
    expect(store.getStatus().confirm).toBeNull();
    unmount();
  });

  it('boutons par défaut, Annuler rend faux', () => {
    const { store, sent, button, unmount } = mount();
    act(() => store.setConfirm({ id: 2, message: 'Continuer ?' }));
    expect(button('Confirmer')).toBeDefined();
    act(() => button('Annuler').click());
    expect(sent.map((d) => JSON.parse(d))).toEqual([{ confirmed: 2, value: false }]);
    unmount();
  });
});
