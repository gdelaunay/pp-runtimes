import type { CSSProperties } from 'react';
import { focusRing, nameProps, tabIndex } from '../../a11y';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, word } from '../../style';
import { textOf, type ViewProps } from '../view';

// L'`<input>` natif (focalisable, nommé, cible des événements) recouvre la boîte visuelle du contrôle sans se voir
const overlay: CSSProperties = { position: 'absolute', inset: 0, width: '100%', height: '100%', margin: 0, appearance: 'none', background: 'transparent', border: 0, cursor: 'inherit' };

const ALIGN_ITEMS: Record<string, CSSProperties['alignItems']> = { Top: 'flex-start', Middle: 'center', Bottom: 'flex-end' };

/**
 * Case à cocher classique (relevé RELEVES-DOM « Classiques restants ») : `<input type="checkbox">` natif sans rôle de wrapper,
 * coche en SVG sur `CheckboxBackgroundFill` / `CheckmarkFill`, libellé `Text`. `Disabled` : `input` désactivé et texte en
 * `DisabledColor`. Pas d'`OnChange` au catalogue : le clic envoie `OnCheck` / `OnUncheck`. Anneau de focus dans la boîte.
 */
export function CheckBoxView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const checked = bool(read('Value')) ?? false;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const size = num(read('CheckboxSize')) ?? 0;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    color: tone(read, 'Color', 'DisabledColor'),
    ...paddingStyle(read),
    ...focusRing(read),
    display: 'flex',
    alignItems: ALIGN_ITEMS[word(read('VerticalAlign')) ?? 'Middle'],
    cursor: disabled ? 'default' : 'pointer',
    overflow: 'hidden',
  };
  const square: CSSProperties = {
    position: 'relative',
    flex: 'none',
    width: size,
    height: size,
    background: cssColor(read('CheckboxBackgroundFill')),
    border: `2px solid ${tone(read, 'CheckboxBorderColor', 'DisabledBorderColor')}`,
  };
  return (
    <div className="pp-classic-within" style={style} title={textOf(read('Tooltip')) || undefined}>
      <span style={square}>
        <input
          id={id}
          type="checkbox"
          style={overlay}
          checked={checked}
          disabled={disabled}
          tabIndex={tabIndex(read)}
          {...nameProps(read)}
          onChange={() => {
            if (inert) return;
            client.input(cell('Value'), !checked);
            client.change(id);
          }}
        />
        {checked && (
          <svg viewBox="0 0 36 36" width="100%" height="100%" aria-hidden="true" style={{ position: 'absolute', inset: 0 }}>
            <polygon points="8,19 11,16 16,21 26,10 29,13 16,27" fill={tone(read, 'CheckmarkFill', 'DisabledColor')} />
          </svg>
        )}
      </span>
      <span style={{ paddingLeft: 8, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{textOf(read('Text'))}</span>
    </div>
  );
}

// Largeur du libellé d'un interrupteur (relevé : 40 px d'app, d'où « Désactivée » rogné en « tivée » : le texte déborde à gauche)
const LABEL = 40;

/**
 * Interrupteur classique : `role="switch"` avec `aria-checked`, piste sur `TrueFill` / `FalseFill`, poignée `HandleFill`, libellé
 * `TrueText` / `FalseText` de largeur fixe et rogné, à droite ou à gauche (`TextPosition`), absent si `ShowLabel` est faux. Le clic
 * envoie `OnChange`, puis `OnCheck` / `OnUncheck`.
 */
export function ToggleView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const checked = bool(read('Value')) ?? false;
  const disabled = isDisabled(read);
  const inert = displayMode(read) !== 'Edit';
  const showLabel = bool(read('ShowLabel')) ?? true;
  const left = word(read('TextPosition')) === 'Left';
  const padLeft = num(read('LabelPaddingLeft')) ?? 0;
  const padRight = num(read('LabelPaddingRight')) ?? 0;
  const height = typeof box.height === 'number' ? box.height : 0;
  const width = typeof box.width === 'number' ? box.width : 0;
  const track = Math.max(0, showLabel ? width - LABEL - padLeft - padRight : width);
  const handle = Math.max(0, height - 8);
  const style: CSSProperties = {
    ...box,
    ...textStyle(read),
    color: tone(read, 'Color', 'DisabledColor'),
    ...focusRing(read),
    display: 'flex',
    flexDirection: left ? 'row-reverse' : 'row',
    alignItems: 'center',
    cursor: disabled ? 'default' : 'pointer',
    overflow: 'hidden',
  };
  const rail: CSSProperties = {
    ...boxStyle(read),
    position: 'relative',
    flex: 'none',
    width: track,
    height,
    borderRadius: height / 2,
    background: disabled ? cssColor(read('DisabledBorderColor')) : cssColor(read(checked ? 'TrueFill' : 'FalseFill')),
  };
  const knob: CSSProperties = {
    position: 'absolute',
    top: 4,
    left: checked ? track - handle - 4 : 4,
    width: handle,
    height: handle,
    borderRadius: '50%',
    background: cssColor(read('HandleFill')),
  };
  return (
    <div className="pp-classic-within" style={style} title={textOf(read('Tooltip')) || undefined}>
      <span style={rail}>
        <input
          id={id}
          type="checkbox"
          role="switch"
          aria-checked={checked}
          style={overlay}
          checked={checked}
          disabled={disabled}
          tabIndex={tabIndex(read)}
          {...nameProps(read)}
          onChange={() => {
            if (inert) return;
            client.input(cell('Value'), !checked);
            client.change(id);
          }}
        />
        <span aria-hidden="true" style={knob} />
      </span>
      {showLabel && (
        <span style={{ flex: 'none', width: LABEL, margin: `0 ${padRight}px 0 ${padLeft}px`, display: 'flex', justifyContent: 'flex-end', whiteSpace: 'nowrap', overflow: 'hidden' }}>
          {textOf(read(checked ? 'TrueText' : 'FalseText'))}
        </span>
      )}
    </div>
  );
}
