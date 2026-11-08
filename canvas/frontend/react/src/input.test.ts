import { afterEach, describe, expect, it, vi } from 'vitest';
import { keystrokes } from './input';

afterEach(() => vi.useRealTimers());

describe('envoi de la saisie', () => {
  it('à chaque frappe quand DelayOutput est faux', () => {
    const sent: string[] = [];
    const keys = keystrokes(0, (v) => sent.push(v));
    keys.type('A');
    keys.type('Al');
    expect(sent).toEqual(['A', 'Al']);
  });

  it('après une pause, en une seule valeur, quand DelayOutput est vrai', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes(500, (v) => sent.push(v));
    keys.type('A');
    keys.type('Al');
    keys.type('Alph');
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(499);
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(1);
    expect(sent).toEqual(['Alph']);
  });

  it('la pause est reprise à chaque frappe', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes(500, (v) => sent.push(v));
    keys.type('A');
    vi.advanceTimersByTime(400);
    keys.type('Al');
    vi.advanceTimersByTime(400);
    expect(sent).toEqual([]);
    vi.advanceTimersByTime(100);
    expect(sent).toEqual(['Al']);
  });

  it('flush avant un change : la valeur part, puis rien de plus', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes(500, (v) => sent.push(v));
    keys.type('Alph');
    keys.flush();
    expect(sent).toEqual(['Alph']);
    vi.advanceTimersByTime(1000);
    expect(sent).toEqual(['Alph']); // la pause programmée ne rejoue pas
    keys.flush();
    expect(sent).toEqual(['Alph']);
  });

  it('stop ne laisse rien en vol', () => {
    vi.useFakeTimers();
    const sent: string[] = [];
    const keys = keystrokes(500, (v) => sent.push(v));
    keys.type('Alph');
    keys.stop();
    vi.advanceTimersByTime(1000);
    expect(sent).toEqual([]);
  });
});
