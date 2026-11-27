// Famille MixedReality du catalogue : les boutons MR. Dans le player web, un bouton bleu (icône et texte selon
// `DisplayType`) ; le clic pose un bandeau jaune, que le moteur notifie (Runtime.Galleries : MrMessage).
import { Cube24Regular } from '@fluentui/react-icons/svg/cube';
import { Highlight24Regular } from '@fluentui/react-icons/svg/highlight';
import { Ruler24Regular } from '@fluentui/react-icons/svg/ruler';
import type { CSSProperties, ReactElement } from 'react';
import { nameProps, tabIndex } from '../a11y';
import { useRuntime } from '../runtime';
import { bool, cssColor, displayMode, num, paddingStyle, WEIGHTS, word, type Read } from '../style';
import { textOf, type ViewProps } from './view';

const BORDER: Record<string, CSSProperties['borderStyle']> = { none: 'hidden', solid: 'solid', dashed: 'dashed', dotted: 'dotted' };

/** Graisse publiée : un nom (`Semibold`) ou sa valeur numérique (`"600"`, le défaut du catalogue). */
function weight(read: Read): CSSProperties['fontWeight'] {
  const w = word(read('FontWeight'));
  return w === undefined ? undefined : WEIGHTS[w] ?? (/^\d+$/.test(w) ? w : undefined);
}

function MrButton({ id, read, box, icon }: ViewProps & { icon: ReactElement }): ReactElement {
  const { client } = useRuntime();
  const disabled = bool(read('Disabled')) === true || displayMode(read) === 'Disabled';
  const view = displayMode(read) === 'View';
  const inert = disabled || view;
  // `DisplayType` : `*_Icon`, `*_IconText` (défaut), `*_Text` — le préfixe varie par contrôle (ARV_, SHP_, MSR_)
  const display = word(read('DisplayType')) ?? 'IconText';
  const thickness = num(read('BorderThickness')) ?? 0;
  const fill = cssColor(read(disabled ? 'DisabledFillColor' : 'FillColor')) ?? 'rgb(56,96,178)';
  const color = cssColor(read(disabled ? 'DisabledContentColor' : 'TextColor')) ?? 'rgb(255,255,255)';
  const border = cssColor(read(disabled ? 'DisabledBorderColor' : 'BorderFillColor'));
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    background: fill,
    color,
    fontFamily: word(read('Font')),
    fontSize: num(read('FontSize')) ?? 20,
    fontWeight: weight(read),
    fontStyle: bool(read('Italic')) ? 'italic' : undefined,
    borderRadius: num(read('BorderRadius')) ?? 10,
    borderColor: border,
    borderStyle: thickness === 0 || view ? 'hidden' : (BORDER[(word(read('BorderStyle')) ?? 'solid').toLowerCase()] ?? 'solid'),
    borderWidth: thickness,
    cursor: 'pointer',
    overflow: 'hidden',
    ...paddingStyle(read),
  };
  // Survol et appui comme les classiques (`.pp-hover`), aux noms de propriétés MR (`HoverFillColor`, `PressedContentColor`…)
  const vars: Record<string, string | undefined> = { '--pp-n-bg': fill, '--pp-n-color': color, '--pp-n-border': border };
  if (!inert)
    for (const [state, prefix] of [['h', 'Hover'], ['p', 'Pressed']] as const) {
      vars[`--pp-${state}-bg`] = cssColor(read(`${prefix}FillColor`));
      vars[`--pp-${state}-color`] = cssColor(read(`${prefix}ContentColor`));
      vars[`--pp-${state}-border`] = cssColor(read(`${prefix}BorderColor`));
    }
  return (
    <button
      id={id}
      type="button"
      className="pp-hover"
      style={{ ...style, ...(Object.fromEntries(Object.entries(vars).filter(([, v]) => v !== undefined)) as CSSProperties) }}
      disabled={inert}
      title={textOf(read('Tooltip'))}
      tabIndex={tabIndex(read)}
      {...nameProps(read)}
      onClick={(e) => {
        e.stopPropagation();
        client.select(id);
      }}
    >
      {display.includes('Icon') && icon}
      {!display.endsWith('_Icon') && textOf(read('Text'))}
    </button>
  );
}

export const ViewInMRView = (props: ViewProps): ReactElement => <MrButton {...props} icon={<Cube24Regular />} />;
export const ViewShapeInMRView = (props: ViewProps): ReactElement => <MrButton {...props} icon={<Cube24Regular />} />;
export const MeasureInMRView = (props: ViewProps): ReactElement => <MrButton {...props} icon={<Ruler24Regular />} />;
export const AnnotateInMRView = (props: ViewProps): ReactElement => <MrButton {...props} icon={<Highlight24Regular />} />;