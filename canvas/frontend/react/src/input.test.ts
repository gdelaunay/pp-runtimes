import { afterEach, describe, expect, it, vi } from 'vitest';
import { keystrokes, triggerDelay } from './input';

afterEach(() => vi.useRealTimers());

describe('triggerDelay', () => {
  it('Keypress : délai 0', () => expect(triggerDelay('Keypress')).toBe(0));
  it('Delayed : 1000 ms', () => expect(triggerDelay('Delayed')).toBe(1000));
  it('FocusOut : null (pas d\'envoi à la frappe)', () => expect(triggerDelay('FocusOut')).toBeNull());
  it('indéfini : défaut Keypress', () => expect(triggerDelay(undefined)).toBe(0));
});

describe('keystrokes hold (FocusOut)', () => {
  it('hold garde la valeur sans envoyer ; flush l\'envoie', () => {
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.hold('Alph');
    expect(sent).toEqual([]);
    expect(keys.pending()).toBe(true);
    keys.flush();
    expect(sent).toEqual(['Alph']);
    expect(keys.pending()).toBe(false);
  });

  it('hold écrase la valeur précédente', () => {
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.hold('A');
    keys.hold('AB');
    keys.flush();
    expect(sent).toEqual(['AB']);
  });
});

describe('envoi de la saisie', () => {
  it('à chaque frappe quand DelayOutput est faux', () => {
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('A', 0);
    keys.type('Al', 0);
    expect(sent).toEqual(['A', 'Al']);
  });

  it('après une pause, en une seule valeur, quand DelayOutput est vrai', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('A', 500);
    keys.type('Al', 500);
    keys.type('Alph', 500);
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(499);
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(1);
    expect(sent).toEqual(['Alph']);
  });

  it('la pause est reprise à chaque frappe', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('A', 500);
    vi.advanceTimersByTime(400);
    keys.type('Al', 500);
    vi.advanceTimersByTime(400);
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(100);
    expect(sent).toEqual(['Al']);
  });

  it('flush avant un change : la valeur part, puis rien de plus', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('Alph', 500);
    keys.flush();
    expect(sent).toEqual(['Alph']);
    vi.advanceTimersByTime(1000);
    expect(sent).toEqual(['Alph']); // la pause programmée ne rejoue pas
    expect(keys.pending()).toBe(false);
    keys.flush();
    expect(sent).toEqual(['Alph']);
  });

  it('stop ne laisse rien en vol', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('Alph', 500);
    expect(keys.pending()).toBe(true);
    keys.stop();
    vi.advanceTimersByTime(1000);
    expect(sent).toEqual([]);
  });

  it('délai changé pendant la frappe : la valeur en attente suit le nouveau délai', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes((v) => sent.push(v));
    keys.type('Al', 500);
    keys.type('Alp', 0);
    expect(sent).toEqual(['Alp']);
    vi.advanceTimersByTime(1000);
    expect(sent).toEqual(['Alp']);
  });
});
