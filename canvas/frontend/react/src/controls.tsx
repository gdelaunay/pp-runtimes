import type { ChangeEvent, CSSProperties, KeyboardEvent as ReactKeyboardEvent, ReactNode } from 'react';
import { cellKey } from './keys';
import { classicFocus, focusRing, nameProps, tabIndex } from './a11y';
import { CLASSIC_ICONS } from './icons';
import { useField } from './field';
import { isError, type Value } from './protocol';
import { useRuntime } from './runtime';
import { bool, boxStyle, buttonCursor, chromeStyle, cssColor, displayMode, fieldCursor, isDisabled, num, paddingStyle, textStyle, tone, valignStyle, word, type Read } from './style';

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

export function ScreenView({ id, name, read, box, children }: ViewProps) {
  // Repli si `Screen.Width` / `Screen.Height` ne sont pas publiés (valeur en erreur) : l'écran occupe
  // le viewport de l'app. Sans lui, la boîte est à hauteur 0 et `overflow: hidden` rogne tous les
  // contrôles.
  // Le player nomme l'écran par son nom Power Apps, sans rôle (A10) ; `ContentLanguage` y pose `lang` (H1).
  const style: CSSProperties = {
    ...box,
    width: box.width ?? '100%',
    height: box.height ?? '100%',
    background: cssColor(read('Fill')) ?? '#ffffff',
    overflow: 'hidden',
  };
  return <div id={id} style={style} aria-label={name} {...nameProps(read)}>{children}</div>;
}

// `Role` et `Live` d'un libellé, relevés au player : les niveaux de titre sont des balises réelles
// (`h1`…`h4`), sans `role` ni `aria-level`, et sans effet sur la taille du texte (E3, E4) ; un texte
// `Polite` ou `Assertive` pose `aria-live` et `aria-atomic="true"` sur le nœud du texte, `Off` ne pose
// rien (E1, E2). Ces deux propriétés n'existent que sur `Label` (E5).
const HEADING: Record<string, 'h1' | 'h2' | 'h3' | 'h4'> = { Heading1: 'h1', Heading2: 'h2', Heading3: 'h3', Heading4: 'h4' };
const LIVE: Record<string, 'polite' | 'assertive'> = { Polite: 'polite', Assertive: 'assertive' };

export function LabelView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    color: tone(read, 'Color', 'DisabledColor'),
    ...paddingStyle(read),
    ...valignStyle(read),
    ...focusRing(read),
    display: 'flex',
    flexDirection: 'column',
    height: bool(read('AutoHeight')) ? undefined : box.height,
    whiteSpace: bool(read('Wrap')) ?? true ? 'normal' : 'nowrap',
    overflow: word(read('Overflow')) === 'Scroll' ? 'auto' : 'hidden',
  };
  const Tag = HEADING[word(read('Role')) ?? ''] ?? 'div';
  const live = LIVE[word(read('Live')) ?? ''];
  const index = tabIndex(read);
  return (
    <Tag
      id={id}
      className={classicFocus}
      style={style}
      {...nameProps(read)}
      tabIndex={index}
      // Un libellé rendu atteignable prend un rôle de bouton (A5) ; un titre a déjà le sien par sa balise (E3)
      role={Tag === 'div' && index === 0 ? 'button' : undefined}
      aria-live={live}
      aria-atomic={live ? true : undefined}
    >
      {textOf(read('Text'))}
    </Tag>
  );
}

export function ButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const inert = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd', color: '#ffffff' }),
    ...buttonCursor,
    ...textStyle(read),
    ...paddingStyle(read),
    ...justifyContent(read),
    ...focusRing(read),
    display: 'flex',
    alignItems: 'center',
    overflow: 'hidden',
  };
  return (
    <button
      id={id}
      type="button"
      className={classicFocus}
      style={style}
      disabled={inert}
      // Le player pose `title` même vide (D4) ; `AccessibleLabel` n'existe pas sur ce contrôle (D4)
      title={textOf(read('Tooltip'))}
      tabIndex={tabIndex(read)}
      {...nameProps(read)}
      onClick={() => client.select(id)}
    >
      {textOf(read('Text'))}
    </button>
  );
}

export function TextView({ id, name, instance, rows, read, box }: ViewProps) {
  const key = cellKey({ instance, control: name, property: 'Text', rows });
  const remote = textOf(read('Text'));
  const hint = textOf(read('HintText'));
  const multiline = word(read('Mode')) === 'MultiLine';
  const password = word(read('Format')) === 'Password';
  const maxLength = num(read('MaxLength')) ?? 0;
  // `View` : le champ du player n'est pas `disabled`, seulement non éditable (relevé) ; `Disabled` l'est
  const view = displayMode(read) === 'View';
  const disabled = isDisabled(read);

  const field = useField({ cell: key, target: id, remote });

  // Règle DelayOutput du classique : 0,5 s sans frappe quand la propriété est vraie
  const value = field.value;
  const send = (next: string) => field.type(next, bool(read('DelayOutput')) ? 500 : 0);

  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#ffffff', color: '#242424' }),
    ...fieldCursor(read),
    ...textStyle(read),
    ...paddingStyle(read),
    ...focusRing(read),
    resize: 'none',
  };

  const onBlur = () => field.commit();
  const onKeyDown = (e: ReactKeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' && (!multiline || e.ctrlKey)) (e.target as HTMLInputElement).blur();
  };
  // `AccessibleLabel` devient `aria-label` sur l'`<input>` lui-même, `Tooltip` son `title` (D1, D2) ; vide, aucun `aria-label` (D3)
  const a11y = { tabIndex: tabIndex(read), ...nameProps(read) };

  return multiline ? (
    <textarea
      id={id}
      className={classicFocus}
      style={style}
      value={value}
      placeholder={hint}
      disabled={disabled}
      readOnly={view}
      maxLength={maxLength || undefined}
      onChange={(e: ChangeEvent<HTMLTextAreaElement>) => send(e.target.value)}
      onBlur={onBlur}
      title={textOf(read('Tooltip')) || undefined}
      {...a11y}
    />
  ) : (
    <input
      id={id}
      className={classicFocus}
      style={style}
      type={password ? 'password' : 'text'}
      value={value}
      placeholder={hint}
      disabled={disabled}
      readOnly={view}
      maxLength={maxLength || undefined}
      onChange={(e: ChangeEvent<HTMLInputElement>) => send(e.target.value)}
      onBlur={onBlur}
      onKeyDown={onKeyDown}
      title={textOf(read('Tooltip')) || undefined}
      {...a11y}
    />
  );
}

export function RectangleView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd' }),
    ...focusRing(read),
  };
  return <div id={id} className={classicFocus} style={style} {...nameProps(read)} tabIndex={tabIndex(read)} />;
}

export function IconView({ id, read, box }: ViewProps) {
  const name = word(read('Icon'));
  const Icon = (name && CLASSIC_ICONS[name]) || null;
  const rotation = num(read('Rotation')) ?? 0;
  const padding = paddingStyle(read);
  // Les icônes Fluent importées sont de taille fixe (20 px) : la taille se pose sur le svg, dans la
  // boîte du contrôle moins ses marges
  const room = (axis: 'Width' | 'Height', side1: 'PaddingLeft' | 'PaddingTop', side2: 'PaddingRight' | 'PaddingBottom') =>
    (num(read(axis)) ?? 0) - (num(read(side1)) ?? 0) - (num(read(side2)) ?? 0);
  const size = Math.max(0, Math.min(room('Width', 'PaddingLeft', 'PaddingRight'), room('Height', 'PaddingTop', 'PaddingBottom')));
  const style: CSSProperties = {
    ...box,
    ...padding,
    ...focusRing(read),
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    color: cssColor(read('Color')),
    background: cssColor(read('Fill')),
    transform: rotation ? `rotate(${rotation}deg)` : undefined,
    overflow: 'hidden',
  };
  // Sans correspondance dans `icons.ts`, le nom s'affiche : ce qui reste à cartographier est visible.
  return (
    <div id={id} className={classicFocus} style={style} {...nameProps(read)} tabIndex={tabIndex(read)}>
      {Icon ? <Icon style={{ width: size, height: size }} /> : name ? name : textOf(read('Icon'))}
    </div>
  );
}

// « ImagePosition » du contrôle Image classique → « object-fit ». « Tile » se rend en fond répété, « Center » sans échelle.
const IMAGE_FIT: Record<string, CSSProperties['objectFit']> = { Fit: 'contain', Stretch: 'fill', Center: 'none', Zoom: 'scale-down' };

export function ImageView({ id, read, box }: ViewProps) {
  const source = textOf(read('Image'));
  const position = word(read('ImagePosition')) ?? 'Fit';
  // L'enum publiée vaut son nom (« None », « 90 », « 180 », « 270 ») : le degré s'y lit quand il y est
  const rotation = Number(/(\d+)/.exec(word(read('ImageRotation')) ?? '')?.[1] ?? 0);
  const flip = [bool(read('FlipHorizontal')) && 'scaleX(-1)', bool(read('FlipVertical')) && 'scaleY(-1)'].filter(Boolean).join(' ');
  const transform = [rotation && `rotate(${rotation}deg)`, flip].filter(Boolean).join(' ') || undefined;
  // « Transparency » : 0 opaque, 100 invisible ; le player n'atténue que l'image, pas le fond du contrôle. À 0, rien n'est posé.
  const transparency = num(read('Transparency')) ?? 0;
  const opacity = transparency ? 1 - transparency / 100 : undefined;
  const style: CSSProperties = { ...box, ...boxStyle(read), ...paddingStyle(read), ...focusRing(read), overflow: 'hidden' };
  const tooltip = textOf(read('Tooltip')) || undefined;
  return (
    <div id={id} className={classicFocus} style={style} {...nameProps(read)} tabIndex={tabIndex(read)} title={tooltip}>
      {source &&
        (position === 'Tile' ? (
          // Fond répété : la répétition n'a pas d'équivalent en « object-fit »
          <div style={{ width: '100%', height: '100%', backgroundImage: `url("${source}")`, backgroundRepeat: 'repeat', opacity, transform }} />
        ) : (
          <img src={source} alt="" draggable={false} style={{ width: '100%', height: '100%', display: 'block', objectFit: IMAGE_FIT[position] ?? 'contain', opacity, transform }} />
        ))}
    </div>
  );
}
