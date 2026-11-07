import type { ChangeEvent, CSSProperties, KeyboardEvent as ReactKeyboardEvent, ReactNode } from 'react';
import { useEffect, useRef, useState } from 'react';
import { cellKey } from './keys';
import { CLASSIC_ICONS } from './icons';
import { isError, type Value } from './protocol';
import { useRuntime, useStatus } from './runtime';
import { bool, boxStyle, chromeStyle, cssColor, displayMode, isDisabled, num, paddingStyle, textStyle, tone, valignStyle, word, type Read } from './style';

export interface ViewProps {
  /** Cible du contrôle (`[instance/]nom[#ligne…]`) : identifiant DOM et cible des événements. */
  id: string;
  name: string;
  /** Instance de composant englobante (`cmpA`). */
  instance: string | null;
  /** Lignes des galeries englobantes. */
  rows: string[];
  read: Read;
  box: CSSProperties;
  children?: ReactNode;
}

const JUSTIFY: Record<string, CSSProperties['justifyContent']> = {
  Left: 'flex-start',
  Center: 'center',
  Right: 'flex-end',
};

const justifyContent = (read: Read): CSSProperties => ({ justifyContent: JUSTIFY[word(read('Align')) ?? 'Left'] });

function textOf(v: Value | undefined): string {
  if (isError(v)) return `⚠ ${v.error}`; // une formule en échec se voit, ne se tait pas
  if (v === undefined || v === null) return '';
  return typeof v === 'string' ? v : String(v);
}

export function ScreenView({ id, read, box, children }: ViewProps) {
  // `Screen.Width`, `Screen.Height` et `Screen.Fill` arrivent à `null` tant que le moteur ne publie
  // pas le layout de l'app (ROADMAP, « À combler ») : l'écran occupe le viewport de l'app. Sans ce
  // repli, la boîte est à hauteur 0 et `overflow: hidden` rogne tous les contrôles.
  const style: CSSProperties = {
    ...box,
    width: box.width ?? '100%',
    height: box.height ?? '100%',
    background: cssColor(read('Fill')) ?? '#ffffff',
    overflow: 'hidden',
  };
  return <div id={id} style={style}>{children}</div>;
}

export function LabelView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    color: tone(read, 'Color', 'DisabledColor'),
    ...paddingStyle(read),
    ...valignStyle(read),
    display: 'flex',
    flexDirection: 'column',
    height: bool(read('AutoHeight')) ? undefined : box.height,
    whiteSpace: bool(read('Wrap')) ?? true ? 'normal' : 'nowrap',
    overflow: word(read('Overflow')) === 'Scroll' ? 'auto' : 'hidden',
  };
  return <div id={id} style={style}>{textOf(read('Text'))}</div>;
}

export function ButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const inert = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd', color: '#ffffff' }),
    ...textStyle(read),
    ...paddingStyle(read),
    ...justifyContent(read),
    display: 'flex',
    alignItems: 'center',
    overflow: 'hidden',
  };
  return (
    <button
      id={id}
      type="button"
      style={style}
      disabled={inert}
      title={textOf(read('Tooltip')) || undefined}
      onClick={() => client.select(id)}
    >
      {textOf(read('Text'))}
    </button>
  );
}

export function TextView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Text', rows });
  const remote = textOf(read('Text'));
  const hint = textOf(read('HintText'));
  const multiline = word(read('Mode')) === 'MultiLine';
  const password = word(read('Format')) === 'Password';
  const maxLength = num(read('MaxLength')) ?? 0;
  const inert = isDisabled(read) || displayMode(read) === 'View';

  // Valeur locale tant que nos événements sont en vol : sans ça, le texte saute à chaque frappe
  // (règle « champ qui a le focus » du protocole). Le local tombe quand un `ack` couvre le dernier
  // `seq` envoyé — y compris après le `change`, et y compris si l'app change l'entrée (`Default`).
  const [draft, setDraft] = useState<string | null>(null);
  const sent = useRef(0);
  const ack = useStatus((s) => s.ack);
  useEffect(() => {
    if (ack >= sent.current) setDraft(null);
  }, [ack]);

  const value = draft ?? remote;
  const send = (next: string) => {
    setDraft(next);
    sent.current = client.input(key, next);
  };

  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#ffffff', color: '#242424' }),
    ...textStyle(read),
    ...paddingStyle(read),
    resize: 'none',
  };

  const commit = () => {
    sent.current = client.change(id);
  };

  const onBlur = () => commit();
  const onKeyDown = (e: ReactKeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' && (!multiline || e.ctrlKey)) (e.target as HTMLInputElement).blur();
  };

  return multiline ? (
    <textarea
      id={id}
      style={style}
      value={value}
      placeholder={hint}
      disabled={inert}
      maxLength={maxLength || undefined}
      onChange={(e: ChangeEvent<HTMLTextAreaElement>) => send(e.target.value)}
      onBlur={onBlur}
      title={textOf(read('Tooltip')) || undefined}
    />
  ) : (
    <input
      id={id}
      style={style}
      type={password ? 'password' : 'text'}
      value={value}
      placeholder={hint}
      disabled={inert}
      maxLength={maxLength || undefined}
      onChange={(e: ChangeEvent<HTMLInputElement>) => send(e.target.value)}
      onBlur={onBlur}
      onKeyDown={onKeyDown}
      title={textOf(read('Tooltip')) || undefined}
    />
  );
}

export function RectangleView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd' }),
  };
  return <div id={id} style={style} />;
}

export function IconView({ id, read, box }: ViewProps) {
  const name = word(read('Icon'));
  const Icon = (name && CLASSIC_ICONS[name]) || null;
  const rotation = num(read('Rotation')) ?? 0;
  const style: CSSProperties = {
    ...box,
    ...paddingStyle(read),
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    color: cssColor(read('Color')),
    background: cssColor(read('Fill')),
    transform: rotation ? `rotate(${rotation}deg)` : undefined,
    overflow: 'hidden',
  };
  // Sans correspondance dans `icons.ts`, le nom s'affiche : ce qui reste à cartographier est visible.
  return <div id={id} style={style}>{Icon ? <Icon /> : name ? name : textOf(read('Icon'))}</div>;
}
