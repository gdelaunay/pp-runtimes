import { useState } from 'react';
import type { ChangeEvent, CSSProperties } from 'react';
import { Button, Checkbox, Input, Switch, Text } from '@fluentui/react-components';
import { cellKey } from './keys';
import { isError, type Value } from './protocol';
import { useRuntime } from './runtime';
import { cssColor, displayMode, isDisabled, num, word, type Read } from './style';
import type { ViewProps } from './controls';

/**
 * POC étape 4.5 — contrôles modernes Power Apps traduits en composants Fluent v9.
 *
 * Power Apps a bâti ses contrôles modernes (`family: React`, noms `Modern*`) sur Fluent v9 :
 * la traduction est quasi 1:1 (ROADMAP, 4.5 « registre Fluent v9 »). On garde la position
 * absolue publiée par le moteur (`box`) sur un conteneur, et on laisse Fluent rendre le chrome,
 * les états (hover/focus) et l'accessibilité. Le thème de l'app dans son propre `FluentProvider`
 * reste à faire (étape 4.5, « À combler ») ; ici on hérite du thème du chrome.
 *
 * Liste courte volontairement : les basiques trouvés dans les fixtures (`ModernButton`,
 * `ModernText`) plus deux contrôles de saisie courants (`ModernTextInput`, `ModernCheckbox`,
 * `ModernToggle`) pour montrer le patron aller-retour. Le reste de la famille `React` suit le même
 * patron.
 */

function textOf(v: Value | undefined): string {
  if (isError(v)) return `⚠ ${v.error}`;
  if (v === undefined || v === null) return '';
  return typeof v === 'string' ? v : String(v);
}

// `not-allowed` en `Disabled` : relevé propre aux modernes (le classique garde `pointer`, style.ts).
const modernCursor = (read: Read) => ({ cursor: isDisabled(read) ? 'not-allowed' : 'pointer' });

/** `Appearance` du catalogue (ModernButton) → `appearance` Fluent v9. `Outline` se rend en `secondary`. */
const APPEARANCE: Record<string, 'primary' | 'secondary' | 'subtle' | 'transparent'> = {
  Primary: 'primary',
  Secondary: 'secondary',
  Outline: 'secondary',
  Subtle: 'subtle',
  Transparent: 'transparent',
};

export function ModernButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  // `View` et `Disabled` rendent le bouton inerte ; Fluent n'a pas de mode `View`, on le plie en `disabled`.
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const appearance = APPEARANCE[word(read('Appearance')) ?? ''] ?? 'secondary';
  return (
    <div id={id} style={box}>
      <Button
        appearance={appearance}
        disabled={disabled}
        icon={textOf(read('Icon')) || undefined}
        title={textOf(read('Tooltip')) || undefined}
        style={{ ...modernCursor(read), width: '100%', height: '100%' }}
        onClick={() => client.select(id)}
      >
        {textOf(read('Text'))}
      </Button>
    </div>
  );
}

const ALIGN: Record<string, CSSProperties['textAlign']> = { Left: 'left', Center: 'center', Right: 'right' };
const VALIGN: Record<string, CSSProperties['alignItems']> = { Top: 'flex-start', Middle: 'center', Bottom: 'flex-end' };

export function ModernTextView({ id, read, box }: ViewProps) {
  return (
    <div
      id={id}
      style={{
        ...box,
        display: 'flex',
        flexDirection: 'column',
        justifyContent: VALIGN[word(read('VerticalAlign')) ?? 'Middle'],
        overflow: 'hidden',
      }}
    >
      <Text
        wrap
        style={{
          fontSize: num(read('Size')),
          color: cssColor(read('Color')),
          textAlign: ALIGN[word(read('Align')) ?? 'Left'],
          width: '100%',
        }}
      >
        {textOf(read('Text'))}
      </Text>
    </div>
  );
}

export function ModernTextInputView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Text', rows });
  // La valeur vivante d'un champ se publie dans `Text` (le moteur dérive de `Default`) ; repli sur `Default`.
  const remote = textOf(read('Text') ?? read('Default'));
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const type = word(read('Type')) === 'Password' ? 'password' : 'text';
  const maxLength = num(read('MaxLength')) ?? 0;

  // Valeur locale pendant la frappe (règle « champ qui a le focus ») ; `TriggerOutput` des modernes :
  // la valeur part à chaque frappe, sinon seulement au `change` (blur). POC : on n'implémente pas le
  // `DelayOutput` des classiques ni la mécanique d'`ack` complète, juste le chemin d'un contrôle moderne.
  const [draft, setDraft] = useState<string | null>(null);
  // `TriggerOutput` publié en booléen ou texte : on n'envoie à chaque frappe que si ce n'est pas explicitement faux.
  const trigger = read('TriggerOutput');
  const sendEach = trigger !== false && trigger !== 'false';
  const value = draft ?? remote;

  const onChange = (e: ChangeEvent<HTMLInputElement>) => {
    const next = e.target.value;
    setDraft(next);
    if (sendEach) client.input(key, next);
  };
  const onBlur = () => {
    if (draft !== null) client.input(key, draft);
    client.change(id);
    setDraft(null);
  };

  return (
    <div id={id} style={box}>
      <Input
        type={type}
        value={value}
        placeholder={textOf(read('Placeholder'))}
        disabled={disabled}
        maxLength={maxLength || undefined}
        style={{ width: '100%', ...modernCursor(read) }}
        onChange={onChange}
        onBlur={onBlur}
        title={textOf(read('Tooltip')) || undefined}
      />
    </div>
  );
}

export function ModernCheckboxView({ id, read }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  // Le moteur publie l'état cochée/décochée dans `Checked` (dérivé de `Default`).
  const checked = (read('Checked') ?? read('Default')) === true;
  return (
    <div id={id} style={{ display: 'flex', alignItems: 'center', height: '100%' }}>
      <Checkbox
        label={textOf(read('Label'))}
        checked={checked}
        disabled={disabled}
        style={modernCursor(read)}
        onChange={() => client.change(id)} // OnCheck / OnUncheck côté moteur
        title={textOf(read('Tooltip')) || undefined}
      />
    </div>
  );
}

export function ModernToggleView({ id, read }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const checked = (read('Checked') ?? read('Default')) === true;
  return (
    <div id={id} style={{ display: 'flex', alignItems: 'center', height: '100%' }}>
      <Switch
        label={textOf(read('Label'))}
        checked={checked}
        disabled={disabled}
        style={modernCursor(read)}
        onChange={() => client.change(id)}
      />
    </div>
  );
}
