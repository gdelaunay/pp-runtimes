import { useState, type ChangeEvent, type CSSProperties, type KeyboardEvent as ReactKeyboardEvent, type MouseEvent as ReactMouseEvent } from 'react';
import { tr } from '../../i18n';
import { classicFocus, classicHover, focusRing, nameProps, tabIndex } from '../../a11y';
import { classicIcon } from '../../classic-icons';
import { useField } from '../../field';
import { useFormMode } from './form';
import { sanitizeHtml } from '../../html';
import { useAutoHeight } from '../../measure';
import { useRuntime } from '../../runtime';
import { bool, boxStyle, buttonCursor, chromeStyle, cssColor, displayMode, fieldCursor, hoverStyle, iconSize, isDisabled, num, paddingStyle, textStyle, tone, valignStyle, word, type Read } from '../../style';
import { textOf, type ViewProps } from '../view';

const JUSTIFY: Record<string, CSSProperties['justifyContent']> = {
  Left: 'flex-start',
  Center: 'center',
  Right: 'flex-end',
};

const justifyContent = (read: Read): CSSProperties => ({ justifyContent: JUSTIFY[word(read('Align')) ?? 'Left'] });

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

export function LabelView({ id, read, box, metadataKey }: ViewProps) {
  const formView = useFormMode() === 'View';
  const text = textOf(read('Text'));
  // Hauteur automatique : rendue au contenu, rapportée au moteur (`Height` en formule) ; texte vide, la hauteur déclarée
  // (relevé : ErrorMessage vide garde 10)
  const auto = bool(read('AutoHeight')) === true && text !== '';
  const ref = useAutoHeight<HTMLDivElement>(id, read, auto);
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
    height: auto ? undefined : box.height,
    whiteSpace: bool(read('Wrap')) ?? true ? 'normal' : 'nowrap',
    overflow: word(read('Overflow')) === 'Scroll' ? 'auto' : 'hidden',
  };
  // Carte en View : l'étoile du champ requis se rend 0×0 (encore dans le DOM, relevé), le message d'erreur est masqué —
  // leurs propriétés publiées (`Visible`) restent celles d'Edit
  if (formView && metadataKey === 'FieldRequired') {
    style.width = 0;
    style.height = 0;
  }
  if (formView && metadataKey === 'ErrorMessage') style.display = 'none';
  const Tag = HEADING[word(read('Role')) ?? ''] ?? 'div';
  const live = LIVE[word(read('Live')) ?? ''];
  const index = tabIndex(read);
  return (
    <Tag
      ref={ref}
      id={id}
      className={classicFocus}
      style={style}
      {...nameProps(read)}
      tabIndex={index}
      // Un libellé rendu atteignable prend un rôle de bouton (A5) ; un titre a déjà le sien par sa balise (E3) ; le nom d'un
      // champ de carte (`DataCardKey`) est `presentation`, non associé au champ (relevé Form/DataCard)
      role={Tag === 'div' && index === 0 ? 'button' : metadataKey === 'FieldName' ? 'presentation' : undefined}
      aria-live={live}
      aria-atomic={live ? true : undefined}
    >
      {text}
    </Tag>
  );
}

/**
 * Visionneuse HTML classique (relevé du player « Classiques restants ») : le `HtmlText` nettoyé ([html.ts](../../html.ts)) injecté
 * dans une boîte défilante (`overflow-y: auto`), sans iframe, sans rôle ; texte (`Color`, `Font`, `Size`), `Fill`, bordure,
 * interligne `normal`. Un clic hors lien envoie `OnSelect` (pas en `View`) ; un lien s'ouvre dans un nouvel onglet, sans
 * `OnSelect`. `AutoHeight` : hauteur rendue au contenu (+ 12), rapportée au moteur comme pour `Label`.
 */
export function HtmlViewerView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const auto = bool(read('AutoHeight')) === true;
  const ref = useAutoHeight<HTMLDivElement>(id, read, auto);
  const style: CSSProperties = {
    position: 'relative',
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    // Pas de `DisabledColor` : le texte garde `Color`, un calque `DisabledFill` le couvre (relevé DOM)
    color: cssColor(read('Color')),
    height: auto ? undefined : box.height,
    // Interligne `normal` (pas 1,4) ; AutoHeight = lignes × interligne + 12
    lineHeight: 'normal',
    paddingTop: 6,
    paddingBottom: 6,
    boxSizing: 'border-box',
    overflowX: 'hidden',
    overflowY: auto ? 'hidden' : 'auto',
  };
  const view = displayMode(read) === 'View';
  // Un clic sur un lien ouvre un nouvel onglet sans `OnSelect` ; ailleurs, `OnSelect` (sauf en `View`)
  const onClick = (e: ReactMouseEvent<HTMLDivElement>) => {
    const link = (e.target as HTMLElement).closest('a');
    if (link) {
      e.preventDefault();
      const href = link.getAttribute('href');
      if (href) window.open(href, '_blank', 'noopener,noreferrer');
      return;
    }
    if (!view) client.select(id);
  };
  const disabled = isDisabled(read);
  return (
    <div
      ref={ref}
      id={id}
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style, false, true) }}
      title={textOf(read('Tooltip')) || undefined}
      lang={word(read('ContentLanguage')) || undefined}
      onClick={disabled ? undefined : onClick}
    >
      <div dangerouslySetInnerHTML={{ __html: sanitizeHtml(textOf(read('HtmlText'))) }} />
      {disabled && <div className="appmagic-htmlviewer-disabled-overlay" style={{ position: 'absolute', inset: 0, background: cssColor(read('DisabledFill')) }} />}
    </div>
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
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style) }}
      disabled={inert}
      // Le player pose `title` même vide (D4) ; `AccessibleLabel` n'existe pas sur ce contrôle (D4)
      title={textOf(read('Tooltip'))}
      tabIndex={tabIndex(read)}
      {...nameProps(read)}
      // Le clic est celui du bouton : la ligne de galerie qui le contient ne le rejoue pas
      onClick={(e) => {
        e.stopPropagation();
        client.select(id);
      }}
    >
      {textOf(read('Text'))}
    </button>
  );
}

export function TextView({ id, cell, read, box }: ViewProps) {
  const key = cell('Text');
  const remote = textOf(read('Text'));
  const hint = textOf(read('HintText'));
  const multiline = word(read('Mode')) === 'MultiLine';
  const password = word(read('Format')) === 'Password';
  const maxLength = num(read('MaxLength')) ?? 0;
  // `View` : le champ du player n'est pas `disabled`, seulement non éditable (relevé) ; `Disabled` l'est. Un formulaire en
  // View rend ses champs ainsi alors que leur `DisplayMode` publié reste Edit (relevé Form/DataCard)
  const formView = useFormMode() === 'View';
  const view = displayMode(read) === 'View' || formView;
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
  // Formulaire en View : fond blanc, bordure non dessinée (relevé)
  if (formView) {
    style.background = '#ffffff';
    style.borderStyle = 'hidden';
    style.cursor = 'default';
  }

  const onBlur = () => field.commit();
  const onKeyDown = (e: ReactKeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' && (!multiline || e.ctrlKey)) (e.target as HTMLInputElement).blur();
  };
  // `AccessibleLabel` devient `aria-label` sur l'`<input>` lui-même, `Tooltip` son `title` (D1, D2) ; vide, aucun `aria-label` (D3)
  const a11y = { tabIndex: tabIndex(read), ...nameProps(read) };

  return multiline ? (
    <textarea
      id={id}
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style, view) }}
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
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style, view) }}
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

/**
 * Minuteur (relevé du player « Classiques restants ») : un `<button>` sur `Fill` en `Color`, dont le texte est `Text` (le temps écoulé,
 * « 00:00:17 ») et le nom accessible aussi ; `Disabled` : `disabled` natif. Un clic le démarre (`select`, moteur).
 */
export function TimerView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const inert = isDisabled(read) || displayMode(read) === 'View';
  const text = textOf(read('Text'));
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd', color: '#ffffff' }),
    ...buttonCursor,
    ...textStyle(read),
    ...paddingStyle(read),
    ...justifyContent(read),
    ...valignStyle(read),
    ...focusRing(read),
    display: 'flex',
    overflow: 'hidden',
  };
  // Région live du player (relevé) : 1×1 sous le bouton, vide au repos, « Minuteur démarré » dès que le décompte avance,
  // sans changer ensuite
  const value = num(read('Value')) ?? 0;
  const [started, setStarted] = useState(false);
  if (value > 0 && !started) setStarted(true);
  return (
    <>
      <button
        id={id}
        type="button"
        className={classicHover}
        style={{ ...style, ...hoverStyle(read, style) }}
        disabled={inert}
        title={textOf(read('Tooltip'))}
        tabIndex={tabIndex(read)}
        {...nameProps(read)}
        aria-label={nameProps(read)['aria-label'] ?? text}
        onClick={(e) => {
          e.stopPropagation();
          client.select(id);
        }}
      >
        {text}
      </button>
      <div
        aria-label={tr`Dernier état du minuteur :`}
        aria-live="polite"
        style={{ position: 'absolute', left: box.left, top: box.top, width: 1, height: 1, overflow: 'hidden', clipPath: 'inset(50%)' }}
      >
        {started ? tr`Minuteur démarré` : ''}
      </div>
    </>
  );
}

// `DropShadow` d'un conteneur (relevé du player : Light, le défaut, Regular, Semibold, Bold, ExtraBold ; Semilight supposé) :
// les ombres Fluent, de plus en plus portées
const soft = (offset: number, blur: number) => `rgba(0, 0, 0, 0.14) 0px ${offset}px ${blur}px 0px, rgba(0, 0, 0, 0.12) 0px 0px 2px 0px`;
const CONTAINER_SHADOWS: Record<string, string> = {
  None: 'none',
  Light: soft(1, 2),
  Semilight: soft(2, 4),
  Regular: soft(4, 8),
  Semibold: soft(8, 16),
  Bold: 'rgba(0, 0, 0, 0.24) 0px 14px 28.8px 0px, rgba(0, 0, 0, 0.2) 0px 0px 8px 0px',
  ExtraBold: 'rgba(0, 0, 0, 0.24) 0px 32px 64px 0px, rgba(0, 0, 0, 0.2) 0px 0px 8px 0px',
};

// Conteneur : le moteur place les enfants (auto et grille compris, X/Y relatifs au conteneur, padding inclus). Comme au
// player, la boîte visuelle rogne et un div intérieur défile quand `LayoutOverflowX/Y` vaut `Scroll` ; sans rôle, nom ni
// tabulation (relevé).
export function GroupContainerView({ id, read, box, children }: ViewProps) {
  const scroll = (axis: 'X' | 'Y') => (word(read(`LayoutOverflow${axis}`)) === 'Scroll' ? 'auto' : 'hidden');
  return (
    <div id={id} style={{ ...box, borderRadius: 4, ...boxStyle(read), boxShadow: CONTAINER_SHADOWS[word(read('DropShadow')) ?? 'Light'], overflow: 'hidden' }}>
      <div style={{ position: 'absolute', inset: 0, overflowX: scroll('X'), overflowY: scroll('Y') }}>{children}</div>
    </div>
  );
}

// FluidGrid : conteneur à bordure (2 px noire par défaut), à part de `Form`. `AcceptsFocus` (relevé) : la zone d'affichage
// devient un arrêt de tabulation (`tabindex=0`, sans rôle ni nom), au cadre par défaut du navigateur — pas de bordure de
// focus ; sans lui, le focus sort du contrôle. `FocusedBorderThickness` ne s'applique pas.
export function FluidGridView({ id, read, box, children }: ViewProps) {
  const focusable = bool(read('AcceptsFocus')) === true;
  return (
    <div id={id} style={{ ...box, ...boxStyle(read), boxSizing: 'border-box', overflow: 'hidden' }}>
      <div className="scrollContainer" tabIndex={focusable ? 0 : undefined} style={{ position: 'absolute', inset: 0, overflow: 'auto' }}>{children}</div>
    </div>
  );
}

export function RectangleView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...chromeStyle(read, { fill: '#0f6cbd' }),
    ...focusRing(read),
  };
  return <div id={id} className={classicHover} style={{ ...style, ...hoverStyle(read, style) }} {...nameProps(read)} tabIndex={tabIndex(read)} />;
}

export function IconView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  // Le clic joue `OnSelect`, sauf en `View` (ni en `Disabled`)
  const inert = displayMode(read) !== 'Edit';
  const name = word(read('Icon'));
  const rotation = num(read('Rotation')) ?? 0;
  const padding = paddingStyle(read);
  // Le dessin se pose dans la boîte du contrôle moins ses marges, plus petit côté
  const size = iconSize(read);
  const style: CSSProperties = {
    ...box,
    ...padding,
    ...focusRing(read),
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    // Désactivée : blanc cassé relevé (`rgb(244,244,244)`), pas un gris foncé ; `View` comme en `Edit`
    color: isDisabled(read) ? 'rgb(244, 244, 244)' : cssColor(read('Color')),
    background: cssColor(read('Fill')),
    transform: rotation ? `rotate(${rotation}deg)` : undefined,
    overflow: 'hidden',
  };
  // Un nom hors de l'énumération `Icon` s'affiche tel quel
  const glyph = name ? classicIcon(name, size) : undefined;
  return (
    <div id={id} className={classicHover} style={{ ...style, ...hoverStyle(read, style) }} {...nameProps(read)} tabIndex={tabIndex(read)} onClick={inert ? undefined : () => client.select(id)}>
      {glyph ?? (name ? name : textOf(read('Icon')))}
    </div>
  );
}

// « ImagePosition » du contrôle Image classique → « object-fit » (relevé : Fit contain, Fill cover, Stretch fill, Center sans
// échelle). « Tile » se rend en fond répété.
const IMAGE_FIT: Record<string, CSSProperties['objectFit']> = { Fit: 'contain', Fill: 'cover', Stretch: 'fill', Center: 'none', Zoom: 'scale-down' };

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
  // « ApplyEXIFOrientation » faux : l'image se rend sans le quart de tour EXIF (le navigateur l'applique par défaut)
  const imageOrientation = bool(read('ApplyEXIFOrientation')) === false ? 'none' : undefined;
  const style: CSSProperties = { ...box, ...boxStyle(read), ...paddingStyle(read), ...focusRing(read), overflow: 'hidden' };
  const tooltip = textOf(read('Tooltip')) || undefined;
  return (
    <div id={id} className={classicHover} style={{ ...style, ...hoverStyle(read, style) }} {...nameProps(read)} tabIndex={tabIndex(read)} title={tooltip}>
      {source &&
        (position === 'Tile' ? (
          // Fond répété : la répétition n'a pas d'équivalent en « object-fit »
          <div style={{ width: '100%', height: '100%', backgroundImage: `url("${source}")`, backgroundRepeat: 'repeat', opacity, transform }} />
        ) : (
          <img src={source} alt="" draggable={false} style={{ width: '100%', height: '100%', display: 'block', objectFit: IMAGE_FIT[position] ?? 'contain', imageOrientation, opacity, transform }} />
        ))}
    </div>
  );
}
