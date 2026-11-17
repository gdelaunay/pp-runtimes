// Vues des contrôles de la famille FluentV9 du catalogue (`reference/controls.json`) : les briques
// d'interface de Fluent importées telles quelles dans Power Apps, hors préfixe `Modern`. `Switch`,
// de même famille, se rend par `ModernToggleView` (alias dans `REGISTRY`, `render.tsx`).
import type { CSSProperties } from 'react';
import { Breadcrumb, BreadcrumbButton, BreadcrumbDivider, BreadcrumbItem, SpinButton } from '@fluentui/react-components';
import { interaction, nameProps } from '../a11y';
import { useAutoHeight } from '../measure';
import { useRuntime } from '../runtime';
import { itemText, textOf, type ViewProps } from './view';
import { bool, cssColor, modernFieldCursor, num, word } from '../style';

// ─── Header (FluentV9) ───────────────────────────────────────────────────────────

export function HeaderView({ id, read, box }: ViewProps) {
  const title = textOf(read('Title'));
  const userName = textOf(read('UserName'));
  const userEmail = textOf(read('UserEmail'));
  const fontColor = cssColor(read('FontColor'));
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    padding: '0 16px',
    background: cssColor(read('Fill')) ?? '#2564b0',
    color: fontColor ?? '#ffffff',
    fontFamily: word(read('Font')),
    fontSize: num(read('TitleFontSize')) ?? 18,
  };
  return (
    <div id={id} {...nameProps(read)} style={style}>
      <span>{title}</span>
      {(userName || userEmail) && <span style={{ fontSize: 14 }}>{userName || userEmail}</span>}
    </div>
  );
}

// ─── InteractiveText (FluentV9) ──────────────────────────────────────────────────

export function InteractiveTextView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { inert } = interaction(read);
  const text = textOf(read('Text'));
  const underline = bool(read('FontUnderline')) ?? true;
  // `AutoHeight` : hauteur du contenu, rapportée au moteur comme pour `ModernText`
  const auto = bool(read('AutoHeight')) === true && text !== '';
  const ref = useAutoHeight<HTMLDivElement>(id, read, auto);
  const style: CSSProperties = {
    ...box,
    height: auto ? undefined : box.height,
    color: cssColor(read('FontColor')) ?? '#0078d4',
    textDecoration: underline ? 'underline' : undefined,
    cursor: inert ? 'default' : 'pointer',
    display: 'flex',
    alignItems: 'center',
    whiteSpace: bool(read('Wrap')) ?? false ? 'normal' : 'nowrap',
    overflow: 'hidden',
  };
  return <div ref={ref} id={id} {...nameProps(read)} style={style} onClick={() => !inert && client.select(id)}>{text}</div>;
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

export function ToolbarView({ id, read, box, children }: ViewProps) {
  const style: CSSProperties = { ...box, display: 'flex' };
  return <div id={id} role="toolbar" {...nameProps(read)} style={style}>{children}</div>;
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
