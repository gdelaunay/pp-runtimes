// Langue des textes du front : celle du navigateur, français par défaut dans les tests (test-setup.ts)
import { afterEach, describe, expect, it } from 'vitest';
import { french, tr } from './i18n';

const speak = (language: string) => Object.defineProperty(globalThis.navigator, 'language', { value: language, configurable: true });

describe('i18n', () => {
  afterEach(() => speak('fr-FR'));

  it('garde le français, texte de référence', () => {
    const screen = 'Accueil';
    expect(french()).toBe(true);
    expect(tr`Écran ${screen}`).toBe('Écran Accueil');
  });

  it('traduit en anglais par le catalogue, valeurs à leur place', () => {
    speak('en-US');
    const screen = 'Accueil';
    expect(tr`Écran ${screen}`).toBe('Screen Accueil');
  });

  it('toute autre langue que le français : anglais', () => {
    speak('de-DE');
    expect(tr`Ouvrir`).toBe('Open');
  });

  it('texte absent du catalogue : français', () => {
    speak('en-US');
    expect(tr`absent du catalogue`).toBe('absent du catalogue');
  });
});
