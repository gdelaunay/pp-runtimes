// Vues des contrôles de la famille FluentV9 du catalogue (`reference/controls.json`) : les briques
// d'interface de Fluent importées telles quelles dans Power Apps, hors préfixe `Modern`. `Switch`,
// de même famille, se rend par `ModernToggleView` (alias dans `REGISTRY`, `render.tsx`).
import type { CSSProperties } from 'react';
import { Avatar, Breadcrumb, BreadcrumbButton, BreadcrumbDivider, BreadcrumbItem, Button, SpinButton, tokens } from '@fluentui/react-components';
import { interaction, nameProps } from '../a11y';
import { tr } from '../i18n';
import { fluentIcon } from '../icons';
import type { Value } from '../protocol';
import { useRuntime } from '../runtime';
import { itemText, textOf, type ViewProps } from './view';
import { bool, cssColor, modernFieldCursor, num, word } from '../style';

// ─── Header (FluentV9) ───────────────────────────────────────────────────────────

// `Style` : fond et texte (relevé). `Primary` : marque du thème, texte blanc ; `Light` : fond et texte de marque clairs
// (235,243,252 et 17,94,163 au thème par défaut) ; `Neutral` : blanc, texte neutre
const HEADER_STYLE: Record<string, [string, string]> = {
  Primary: [tokens.colorBrandBackground, tokens.colorNeutralForegroundOnBrand],
  Light: [tokens.colorBrandBackground2, tokens.colorBrandForeground2],
  Neutral: [tokens.colorNeutralBackground1, tokens.colorNeutralForeground1],
};

// Comme au player (relevé) : à gauche le logo (40 de haut, bouton nommé par `LogoTooltip`, clic → `OnSelectLogo`) puis le titre
// (600, sur une ligne), à droite l'avatar de l'utilisateur (40×40 dans un bouton rond de 48) ; marges de 20 aux bords. Sans
// `Logo` publié (le player montre alors son logo d'exemple), rien n'est rendu à sa place.
export function HeaderView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { inert } = interaction(read);
  const title = textOf(read('Title'));
  const userName = textOf(read('UserName')) || textOf(read('UserEmail'));
  const logo = (bool(read('IsLogoVisible')) ?? true) && textOf(read('Logo'));
  const userImage = textOf(read('UserImage'));
  const logoTooltip = textOf(read('LogoTooltip'));
  const [fill, color] = HEADER_STYLE[word(read('Style')) ?? 'Primary'] ?? HEADER_STYLE.Primary!;
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    background: cssColor(read('Fill')) ?? fill,
    color: cssColor(read('FontColor')) ?? color,
    fontFamily: word(read('Font')),
  };
  const select = () => !inert && client.select(id);
  return (
    <div id={id} {...nameProps(read)} style={style}>
      <div style={{ display: 'flex', alignItems: 'center', marginLeft: 20, padding: 2, minWidth: 0 }}>
        {logo && (
          <img
            src={logo}
            alt={logoTooltip}
            aria-label={logoTooltip}
            title={logoTooltip}
            role="button"
            tabIndex={0}
            style={{ height: 40, maxHeight: num(read('LogoMaxHeight')), marginRight: 12, cursor: 'pointer' }}
            onClick={select}
            onKeyDown={(e) => (e.key === 'Enter' || e.key === ' ') && select()}
          />
        )}
        {(bool(read('IsTitleVisible')) ?? true) && (
          <span style={{ fontSize: num(read('TitleFontSize')) ?? 20, fontWeight: 600, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{title}</span>
        )}
      </div>
      {(bool(read('IsProfilePictureVisible')) ?? true) && (
        <div style={{ padding: '0 20px 0 8px' }}>
          <Button appearance="transparent" shape="circular" aria-label={userName || undefined} style={{ width: 48, height: 48, minWidth: 48, padding: 5 }}>
            <Avatar name={userName} color="neutral" size={40} image={userImage ? { src: userImage, alt: textOf(read('UserImageAltText')) } : undefined} />
          </Button>
        </div>
      )}
    </div>
  );
}

// ─── InteractiveText (FluentV9) ──────────────────────────────────────────────────

export function InteractiveTextView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { inert } = interaction(read);
  const text = textOf(read('Text'));
  const underline = bool(read('FontUnderline')) ?? true;
  // Relevé DOM : `AutoHeight` n'agrandit pas le contrôle ; le texte (interligne 20, retours gardés) défile dans sa boîte
  const style: CSSProperties = {
    ...box,
    color: cssColor(read('FontColor')) ?? '#0078d4',
    textDecoration: underline ? 'underline' : undefined,
    cursor: inert ? 'default' : 'pointer',
    lineHeight: '20px',
    whiteSpace: bool(read('Wrap')) ?? false ? 'pre-wrap' : 'pre',
    overflow: 'hidden auto',
  };
  return <div id={id} role="button" tabIndex={0} {...nameProps(read)} style={style} onClick={() => !inert && client.select(id)}>{text}</div>;
}

// ─── Breadcrumb (FluentV9) ───────────────────────────────────────────────────────

export function BreadcrumbView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const items = read('Items');
  const rowIds = rowsOf() ?? [];
  const selectedIds = selectedOf() ?? [];
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = { ...box, display: 'flex', alignItems: 'center' };

  const table = Array.isArray(items) ? items : [];

  const onClick = (idx: number) => {
    if (inert) return;
    client.pick(id, [rowIds[idx]!]);
  };

  // Le player nomme le groupe de navigation ; sans `AccessibleLabel` publié, on garde « Breadcrumb »
  const a11y = nameProps(read);
  return (
    <nav id={id} style={style} aria-label={a11y['aria-label'] ?? 'Breadcrumb'} lang={a11y.lang}>
      <Breadcrumb>
        {rowIds.map((rid, i) => (
          <BreadcrumbItem key={rid}>
            {i > 0 && <BreadcrumbDivider />}
            <BreadcrumbButton
              onClick={() => onClick(i)}
              disabled={disabled || (selectedIds.length > 0 && selectedIds.includes(rid))}
              aria-disabled={view || undefined}
            >
              {itemText(table[i])}
            </BreadcrumbButton>
          </BreadcrumbItem>
        ))}
      </Breadcrumb>
    </nav>
  );
}

// ─── Toolbar (FluentV9) ──────────────────────────────────────────────────────────

const TOOLBAR_APPEARANCE: Record<string, 'primary' | 'secondary' | 'outline' | 'subtle' | 'transparent'> = {
  Primary: 'primary', Secondary: 'secondary', Outline: 'outline', Subtle: 'subtle', Transparent: 'transparent',
};

// `Padding` : la marge de la Toolbar Fluent v9 de même taille (`size` small, medium, large)
const TOOLBAR_PADDING: Record<string, string> = { Small: '0 4px', Medium: '4px 8px', Large: '4px 20px' };
const FONT_WEIGHT: Record<string, number> = { Lighter: 300, Normal: 400, Semibold: 600, Bold: 700 };

// Un bouton Fluent par ligne d'`Items` (relevé : `ItemDisplayName`, icône `ItemIconName`, `ItemAppearance` Primary en plein,
// Subtle discret, `ItemDisabled` grisé et inerte, `ItemTooltip` en description) ; clic → `pick` de la ligne, le moteur joue
// `OnSelect`. `Layout` place l'icône (le défaut du catalogue s'écrit « Icon before »), `Alignment` empile les boutons.
export function ToolbarView({ id, read, box, rowsOf, children }: ViewProps) {
  const { client } = useRuntime();
  const { disabled, inert } = interaction(read);
  const items = read('Items');
  const rows = Array.isArray(items) ? items : [];
  const rowIds = rowsOf() ?? [];
  const layout = (word(read('Layout')) ?? 'IconBefore').replace(/\s/g, '');
  const vertical = word(read('Alignment')) === 'Vertical';
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    flexDirection: vertical ? 'column' : 'row',
    alignItems: vertical ? 'stretch' : 'center',
    gap: 4,
    boxSizing: 'border-box',
    padding: TOOLBAR_PADDING[word(read('Padding')) ?? 'Medium'] ?? TOOLBAR_PADDING.Medium,
  };
  // Police des boutons ; `FontSize` 0 (défaut) : celle de Fluent
  const size = num(read('FontSize'));
  const decoration = [bool(read('FontUnderline')) && 'underline', bool(read('FontStrikethrough')) && 'line-through'].filter(Boolean).join(' ');
  const font: CSSProperties = {
    fontFamily: word(read('Font')),
    fontSize: size ? size : undefined,
    fontWeight: FONT_WEIGHT[word(read('FontWeight')) ?? ''],
    fontStyle: bool(read('FontItalic')) ? 'italic' : undefined,
    textDecoration: decoration || undefined,
    color: cssColor(read('FontColor')),
  };
  return (
    <div id={id} role="toolbar" aria-orientation={vertical ? 'vertical' : 'horizontal'} {...nameProps(read)} style={style}>
      {rowIds.map((rid, i) => {
        const row = (rows[i] ?? {}) as Record<string, Value>;
        if (bool(row.ItemVisible) === false) return null;
        const label = textOf(row.ItemDisplayName);
        const tooltip = textOf(row.ItemTooltip) || undefined;
        const Icon = layout === 'TextOnly' ? null : fluentIcon(textOf(row.ItemIconName), textOf(row.ItemIconStyle) === 'Filled') ?? null;
        return (
          <Button
            key={rid}
            appearance={TOOLBAR_APPEARANCE[textOf(row.ItemAppearance)] ?? 'subtle'}
            disabled={disabled || bool(row.ItemDisabled) === true}
            aria-label={layout === 'IconOnly' ? label : undefined}
            aria-description={tooltip}
            title={tooltip}
            icon={Icon ? <Icon /> : undefined}
            iconPosition={layout === 'IconAfter' ? 'after' : 'before'}
            style={{ ...font, ...(layout === 'IconAbove' ? { flexDirection: 'column' } : {}) }}
            onClick={() => !inert && client.pick(id, [rid])}
          >
            {layout === 'IconOnly' ? undefined : label}
          </Button>
        );
      })}
      {children}
    </div>
  );
}

// ─── SpinButton (FluentV9) ───────────────────────────────────────────────────────

export function SpinButtonView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('Value');
  const value = num(read('Value')) ?? 0;
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const step = num(read('Step')) ?? 1;
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = { ...box, ...modernFieldCursor(read) };

  const onChange = (_: unknown, data: { value?: number | null }) => {
    if (inert || data.value == null) return;
    client.input(key, data.value);
    client.change(id);
  };

  return (
    <SpinButton
      id={id}
      {...nameProps(read)}
      value={value}
      min={min}
      max={max}
      step={step}
      disabled={disabled}
      aria-disabled={view || undefined}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── Table (FluentV9, PowerAppsOneGrid) ──────────────────────────────────────────

// Table sans source (aucune ligne publiée) : état vide relevé, « Aucune donnée » / « Cette table n'est pas encore
// connectée à des données. », centré. Avec source, la grille OneGrid demanderait le support moteur de lignes par champ
// (pas encore implémenté) : emprise en attendant.
export function TableView({ id, read, box, rowsOf }: ViewProps) {
  const style: CSSProperties = { ...box, overflow: 'hidden' };
  if (rowsOf() !== undefined) return <div id={id} style={style} {...nameProps(read)} />;
  return (
    <div
      id={id}
      style={{ ...style, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 4, textAlign: 'center' }}
      {...nameProps(read)}
    >
      <div style={{ fontSize: 16, fontWeight: 600, color: tokens.colorNeutralForeground1 }}>{tr`Aucune donnée`}</div>
      <div style={{ fontSize: 14, color: tokens.colorNeutralForeground3 }}>{tr`Cette table n'est pas encore connectée à des données.`}</div>
    </div>
  );
}
