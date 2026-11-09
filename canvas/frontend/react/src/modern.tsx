import { useState, useEffect, useRef, useMemo } from 'react';
import type { ChangeEvent, CSSProperties } from 'react';
import { Avatar, Badge, Breadcrumb, BreadcrumbButton, BreadcrumbDivider, BreadcrumbItem, Button, Card, CardHeader, Checkbox, Combobox, Dropdown, Input, Link, Option, ProgressBar, Radio, RadioGroup, Rating, Slider, SpinButton, Spinner, Switch, Tab, TabList, Textarea, Toolbar as FluentToolbar, ToolbarButton, tokens } from '@fluentui/react-components';
import { nameProps } from './a11y';
import { cellKey } from './keys';
import { CLASSIC_ICONS } from './icons';
import { keystrokes, triggerDelay } from './input';
import { isError, type Value } from './protocol';
import { useRuntime, useStatus } from './runtime';
import type { ViewProps } from './controls';
import {
  bool,
  cssColor,
  displayMode,
  isDisabled,
  modernButtonCursor,
  modernCheckCursor,
  modernFieldCursor,
  num,
  paddingStyle,
  word,
  type Read,
} from './style';

function textOf(v: Value | undefined): string {
  if (isError(v)) return `⚠ ${v.error}`;
  if (v === undefined || v === null) return '';
  return typeof v === 'string' ? v : String(v);
}

/** Style inline minimal : couleur et taille si le moteur les publie (override du thème Fluent). */
function fontOverride(read: Read): CSSProperties {
  const style: CSSProperties = {};
  const color = cssColor(read('Color'));
  const size = num(read('Size'));
  if (color) style.color = color;
  if (size) style.fontSize = size;
  return style;
}

// ─── ModernButton ────────────────────────────────────────────────────────────

const APPEARANCE: Record<string, 'primary' | 'secondary' | 'outline' | 'subtle' | 'transparent'> = {
  Primary: 'primary',
  Secondary: 'secondary',
  Outline: 'outline',
  Subtle: 'subtle',
  Transparent: 'transparent',
};

export function ModernButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const mode = displayMode(read);
  const disabled = isDisabled(read) || mode === 'View';
  const appearance = APPEARANCE[word(read('Appearance')) ?? 'Primary'] ?? 'primary';
  const label = textOf(read('Text'));
  const tooltip = textOf(read('Tooltip')) || undefined;
  const style: CSSProperties = {
    ...box,
    ...fontOverride(read),
    ...modernButtonCursor(read),
  };

  // View : aria-disabled (le bouton garde pointer, relevé au player)
  if (mode === 'View') {
    return (
      <Button
        id={id}
        {...nameProps(read)}
        appearance={appearance}
        style={style}
        title={tooltip}
        aria-disabled
      >
        {label}
      </Button>
    );
  }

  return (
    <Button
      id={id}
      {...nameProps(read)}
      appearance={appearance}
      style={style}
      disabled={disabled}
      title={tooltip}
      onClick={() => client.select(id)}
    >
      {label}
    </Button>
  );
}

// ─── ModernTextInput ─────────────────────────────────────────────────────────

export function ModernTextInputView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Text', rows });
  const remote = textOf(read('Text'));
  const placeholder = textOf(read('Placeholder')) || undefined;
  const multiline = word(read('Type')) === 'Multiline';
  const password = word(read('Type')) === 'Password';
  const search = word(read('Type')) === 'Search';
  const maxLength = num(read('MaxLength')) ?? 0;
  const view = displayMode(read) === 'View';
  const disabled = isDisabled(read);
  const trigger = word(read('TriggerOutput'));
  const delay = triggerDelay(trigger);

  // Valeur locale tant que nos événements sont en vol ou en attente
  const [draft, setDraft] = useState<string | null>(null);
  const sent = useRef(0);
  const ack = useStatus((s) => s.ack);
  const screen = useStatus((s) => s.screen);
  const keys = useMemo(() => keystrokes((value) => (sent.current = client.input(key, value))), [key, client]);
  useEffect(() => () => keys.stop(), [keys]);
  useEffect(() => {
    if (ack >= sent.current && !keys.pending()) setDraft(null);
  }, [ack, keys]);
  useEffect(() => {
    keys.stop();
    setDraft(null);
    sent.current = 0;
  }, [screen, keys]);

  const value = draft ?? remote;

  const send = (next: string) => {
    setDraft(next);
    if (delay === null) {
      // FocusOut : on garde juste la valeur locale, rien n'est envoyé avant le blur
      keys.hold(next);
    } else {
      keys.type(next, delay);
    }
  };

  const commit = () => {
    keys.flush();
    sent.current = client.change(id);
  };

  const onBlur = () => commit();

  // Moderne : Entrée ne fait PAS change (contrairement au classique)
  const style: CSSProperties = {
    ...box,
    ...fontOverride(read),
    ...modernFieldCursor(read),
  };

  if (multiline) {
    return (
      <Textarea
        id={id}
        {...nameProps(read)}
        value={value}
        placeholder={placeholder}
        disabled={disabled}
        readOnly={view}
        maxLength={maxLength || undefined}
        style={style}
        onChange={(e: ChangeEvent<HTMLTextAreaElement>) => send(e.target.value)}
        onBlur={onBlur}
      />
    );
  }

  const type = password ? 'password' : search ? 'search' : 'text';
  return (
    <Input
      id={id}
      {...nameProps(read)}
      type={type}
      value={value}
      placeholder={placeholder}
      disabled={disabled}
      readOnly={view}
      maxLength={maxLength || undefined}
      style={style}
      onChange={(e: ChangeEvent<HTMLInputElement>) => send(e.target.value)}
      onBlur={onBlur}
    />
  );
}

// ─── ModernCheckbox ──────────────────────────────────────────────────────────

export function ModernCheckboxView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Checked', rows });
  const checked = bool(read('Checked')) ?? false;
  const label = textOf(read('Label'));
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = {
    ...box,
    ...modernCheckCursor(read),
  };

  const onChange = () => {
    if (disabled) return;
    client.input(key, !checked);
    client.change(id);
  };

  return (
    <Checkbox
      id={id}
      {...nameProps(read)}
      checked={checked}
      label={label}
      disabled={disabled}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernToggle ────────────────────────────────────────────────────────────

export function ModernToggleView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Checked', rows });
  const checked = bool(read('Checked')) ?? false;
  const label = textOf(read('Label'));
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = {
    ...box,
    ...modernCheckCursor(read),
  };

  const onChange = () => {
    if (disabled) return;
    client.input(key, !checked);
    client.change(id);
  };

  return (
    <Switch
      id={id}
      {...nameProps(read)}
      checked={checked}
      label={label}
      disabled={disabled}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernDropdown ──────────────────────────────────────────────────────────────

/** Extrait le texte d'affichage d'une ligne d'Items : colonne `Value`, sinon première colonne scalaire. */
function itemText(row: unknown): string {
  if (row === null || row === undefined || typeof row !== 'object') return String(row ?? '');
  const rec = row as Record<string, unknown>;
  if ('Value' in rec && (typeof rec.Value === 'string' || typeof rec.Value === 'number')) return String(rec.Value);
  const first = Object.values(rec).find((v) => typeof v === 'string' || typeof v === 'number' || typeof v === 'boolean');
  return first !== undefined ? String(first) : '';
}

export function ModernDropdownView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const items = read('Items');
  const rowIds = store.rowsOf(id) ?? [];
  const selectedIds = store.selectedOf(id) ?? [];
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const placeholder = textOf(read('Placeholder')) || undefined;
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  // Texte affiché : SelectedText (publié par le moteur), sinon dérivé de la ligne sélectionnée
  const table = Array.isArray(items) ? items : [];
  const selectedText = textOf(read('SelectedText'))
    || (selectedIds.length > 0 && rowIds.length > 0 ? itemText(table[rowIds.indexOf(selectedIds[0]!)] ?? '') : '');

  const selectedOptions = selectedIds.length > 0 ? [String(rowIds.indexOf(selectedIds[0]!))] : [];

  const onOptionSelect = (_: unknown, data: { optionValue: string | undefined; optionText: string | undefined }) => {
    if (disabled || data.optionValue === undefined) return;
    const idx = Number(data.optionValue);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <Dropdown
      id={id}
      {...nameProps(read)}
      style={style}
      disabled={disabled}
      placeholder={placeholder}
      value={selectedText}
      selectedOptions={selectedOptions}
      onOptionSelect={onOptionSelect}
    >
      {rowIds.map((rid, i) => (
        <Option key={rid} value={String(i)}>{itemText(table[i])}</Option>
      ))}
    </Dropdown>
  );
}

// ─── ModernCombobox ──────────────────────────────────────────────────────────────

export function ModernComboboxView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const items = read('Items');
  const rowIds = store.rowsOf(id) ?? [];
  const selectedIds = store.selectedOf(id) ?? [];
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const placeholder = textOf(read('InputTextPlaceholder')) || undefined;
  const multi = bool(read('SelectMultiple')) ?? false;
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  const table = Array.isArray(items) ? items : [];
  const selectedOptions = selectedIds.map((sid) => String(rowIds.indexOf(sid))).filter((s) => s !== '-1');
  const value = selectedOptions.length === 1 ? itemText(table[Number(selectedOptions[0])]) : '';

  const onOptionSelect = (_: unknown, data: { optionValue: string | undefined; selectedOptions: string[] }) => {
    if (disabled) return;
    const idxs = (multi ? data.selectedOptions : [data.optionValue]).map(Number).filter((n) => n >= 0 && n < rowIds.length);
    client.pick(id, idxs.map((i) => rowIds[i]!));
  };

  return (
    <Combobox
      id={id}
      {...nameProps(read)}
      style={style}
      disabled={disabled}
      placeholder={placeholder}
      value={value}
      selectedOptions={selectedOptions}
      multiselect={multi}
      onOptionSelect={onOptionSelect}
    >
      {rowIds.map((rid, i) => (
        <Option key={rid} value={String(i)}>{itemText(table[i])}</Option>
      ))}
    </Combobox>
  );
}

// ─── ModernRadio ─────────────────────────────────────────────────────────────────

export function ModernRadioView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const items = read('Items');
  const rowIds = store.rowsOf(id) ?? [];
  const selectedIds = store.selectedOf(id) ?? [];
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const vertical = word(read('Layout')) !== 'Horizontal';
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    flexDirection: vertical ? 'column' : 'row',
    gap: 4,
    ...modernCheckCursor(read),
  };

  const table = Array.isArray(items) ? items : [];
  const checkedValue = selectedIds.length > 0 ? String(rowIds.indexOf(selectedIds[0]!)) : undefined;

  const onChange = (_: unknown, data: { value: string }) => {
    if (disabled) return;
    const idx = Number(data.value);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <RadioGroup id={id} {...nameProps(read)} style={style} disabled={disabled} value={checkedValue} onChange={onChange} name={id}>
      {rowIds.map((rid, i) => (
        <Radio key={rid} value={String(i)} label={itemText(table[i])} />
      ))}
    </RadioGroup>
  );
}

// ─── ModernSlider ────────────────────────────────────────────────────────────────

export function ModernSliderView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Value', rows });
  const value = num(read('Value')) ?? num(read('Default')) ?? 0;
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const vertical = word(read('LayoutDirection')) === 'Vertical';
  const style: CSSProperties = { ...box };

  const onChange = (_: unknown, data: { value: number }) => {
    if (disabled) return;
    client.input(key, data.value);
    client.change(id);
  };

  return (
    <Slider
      id={id}
      {...nameProps(read)}
      style={style}
      value={value}
      min={min}
      max={max}
      disabled={disabled}
      vertical={vertical}
      onChange={onChange}
    />
  );
}

// ─── ModernText ──────────────────────────────────────────────────────────────────

const ALIGN_CSS: Record<string, CSSProperties['textAlign']> = { Left: 'left', Center: 'center', Right: 'right' };

export function ModernTextView({ id, read, box }: ViewProps) {
  const color = cssColor(read('Color'));
  const size = num(read('Size'));
  const style: CSSProperties = {
    ...box,
    color,
    fontSize: size,
    textAlign: ALIGN_CSS[word(read('Align')) ?? 'Left'],
    whiteSpace: bool(read('Wrap')) ?? true ? 'normal' : 'nowrap',
    overflow: 'hidden',
  };
  return <div id={id} {...nameProps(read)} style={style}>{textOf(read('Text'))}</div>;
}

// ─── ModernSpinner ───────────────────────────────────────────────────────────────

export function ModernSpinnerView({ id, read, box }: ViewProps) {
  const label = textOf(read('Label')) || undefined;
  const style: CSSProperties = box;
  return <Spinner id={id} {...nameProps(read)} style={style} label={label} />
}

// ─── ModernProgressBar ───────────────────────────────────────────────────────────

export function ModernProgressBarView({ id, read, box }: ViewProps) {
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const value = num(read('Value')) ?? 0;
  const display = max > min ? (value - min) / (max - min) : 0;
  const style: CSSProperties = box;
  return <ProgressBar id={id} {...nameProps(read)} style={style} value={display} />
}

// ─── ModernBadge ─────────────────────────────────────────────────────────────────

export function ModernBadgeView({ id, read, box }: ViewProps) {
  const text = textOf(read('Text'));
  const style: CSSProperties = { ...box, display: 'flex', alignItems: 'center', justifyContent: 'center' };
  return <Badge id={id} {...nameProps(read)} style={style} appearance="tint">{text}</Badge>
}

// ─── ModernRating ────────────────────────────────────────────────────────────────

export function ModernRatingView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Value', rows });
  const value = num(read('Value')) ?? 0;
  const max = num(read('Max')) ?? 5;
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = box;

  const onChange = (_: unknown, data: { value: number }) => {
    if (disabled) return;
    client.input(key, data.value);
    client.change(id);
  };

  return <Rating id={id} {...nameProps(read)} style={style} value={value} max={max} onChange={disabled ? undefined : onChange} />;
}

// ─── ModernTabList ────────────────────────────────────────────────────────────────

export function ModernTabListView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const items = read('Items');
  const rowIds = store.rowsOf(id) ?? [];
  const selectedIds = store.selectedOf(id) ?? [];
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  const table = Array.isArray(items) ? items : [];
  const selectedIdx = selectedIds.length > 0 ? rowIds.indexOf(selectedIds[0]!) : -1;

  const onTabSelect = (_: unknown, data: { value: unknown }) => {
    if (disabled) return;
    const idx = Number(data.value);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <TabList id={id} {...nameProps(read)} style={style} disabled={disabled} selectedValue={selectedIdx >= 0 ? String(selectedIdx) : undefined} onTabSelect={onTabSelect}>
      {rowIds.map((rid, i) => (
        <Tab key={rid} value={String(i)}>{itemText(table[i])}</Tab>
      ))}
    </TabList>
  );
}

// ─── ModernIcon ───────────────────────────────────────────────────────────────────

export function ModernIconView({ id, read, box }: ViewProps) {
  const name = word(read('Icon'));
  const Icon = (name && CLASSIC_ICONS[name]) || null;
  const rotation = num(read('Rotation')) ?? 0;
  const padding = paddingStyle(read);
  const room = (axis: 'Width' | 'Height', side1: 'PaddingLeft' | 'PaddingTop', side2: 'PaddingRight' | 'PaddingBottom') =>
    (num(read(axis)) ?? 0) - (num(read(side1)) ?? 0) - (num(read(side2)) ?? 0);
  const size = Math.max(0, Math.min(room('Width', 'PaddingLeft', 'PaddingRight'), room('Height', 'PaddingTop', 'PaddingBottom')));
  const style: CSSProperties = {
    ...box,
    ...padding,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    color: cssColor(read('IconColor')) ?? cssColor(read('Color')),
    background: cssColor(read('Fill')),
    transform: rotation ? `rotate(${rotation}deg)` : undefined,
    overflow: 'hidden',
  };
  return <div id={id} {...nameProps(read)} style={style}>{Icon ? <Icon style={{ width: size, height: size }} /> : name ?? textOf(read('Icon'))}</div>;
}

// ─── ModernNumberInput ────────────────────────────────────────────────────────────

export function ModernNumberInputView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Value', rows });
  const value = num(read('Value')) ?? num(read('Default')) ?? 0;
  const min = num(read('Min'));
  const max = num(read('Max'));
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const view = displayMode(read) === 'View';
  const placeholder = textOf(read('HintText')) || undefined;
  const trigger = word(read('TriggerOutput'));
  const delay = triggerDelay(trigger);

  // Valeur locale
  const [draft, setDraft] = useState<string | null>(null);
  const sent = useRef(0);
  const ack = useStatus((s) => s.ack);
  const screen = useStatus((s) => s.screen);
  const keys = useMemo(() => keystrokes((v) => { sent.current = client.input(key, v === '' ? 0 : Number(v)); }), [key, client]);
  useEffect(() => () => keys.stop(), [keys]);
  useEffect(() => { if (ack >= sent.current && !keys.pending()) setDraft(null); }, [ack, keys]);
  useEffect(() => { keys.stop(); setDraft(null); sent.current = 0; }, [screen, keys]);

  const display = draft ?? String(value);

  const send = (next: string) => {
    // Ne laisse passer que des chiffres, point, moins
    if (next && !/^-?\d*\.?\d*$/.test(next)) return;
    setDraft(next);
    if (delay === null) keys.hold(next);
    else keys.type(next, delay);
  };

  const commit = () => { keys.flush(); sent.current = client.change(id); };

  const style: CSSProperties = { ...box, ...fontOverride(read), ...modernFieldCursor(read) };
  return (
    <Input
      id={id}
      {...nameProps(read)}
      type="text"
      inputMode="decimal"
      value={display}
      placeholder={placeholder}
      disabled={disabled}
      readOnly={view}
      min={min}
      max={max}
      style={style}
      onChange={(e: ChangeEvent<HTMLInputElement>) => send(e.target.value)}
      onBlur={commit}
    />
  );
}

// ─── ModernDatePicker ─────────────────────────────────────────────────────────────

export function ModernDatePickerView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'SelectedDate', rows });
  // Le moteur publie SelectedDate en texte (format ISO court yyyy-MM-dd)
  const remote = textOf(read('SelectedDate'));
  const placeholder = textOf(read('Placeholder')) || undefined;
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const view = displayMode(read) === 'View';
  const style: CSSProperties = { ...box, ...modernFieldCursor(read) };

  const onChange = (e: ChangeEvent<HTMLInputElement>) => {
    if (disabled) return;
    const v = e.target.value;
    client.input(key, v || null);
    client.change(id);
  };

  return (
    <input
      id={id}
      {...nameProps(read)}
      type="date"
      value={remote}
      placeholder={placeholder}
      disabled={disabled}
      readOnly={view}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernCard ───────────────────────────────────────────────────────────────────
// En-tête et corps viennent des propriétés publiées : `Title` et `Subtitle` dans l'en-tête, `Description` dans le corps.
// Rien de plus ne se monte : Power Apps ne donne à la carte ni pied dédié (aucune propriété) ni enfants (`nesting` non
// pris en charge) ; `children` reste rendu, comme dans tout conteneur.

const SHADOWS: Record<string, string> = {
  None: 'none',
  Semilight: tokens.shadow2,
  Light: tokens.shadow4,
  Regular: tokens.shadow8,
  Semibold: tokens.shadow16,
  Bold: tokens.shadow28,
  ExtraBold: tokens.shadow64,
};

export function ModernCardView({ id, read, box, children }: ViewProps) {
  const disabled = isDisabled(read);
  const title = textOf(read('Title'));
  const subtitle = textOf(read('Subtitle'));
  const description = textOf(read('Description'));
  const style: CSSProperties = {
    ...box,
    background: cssColor(read('Fill')),
    borderRadius: num(read('BorderRadius')) ?? 12,
    boxShadow: SHADOWS[word(read('DropShadow')) ?? 'Regular'],
    // Ce qui dépasse la boîte publiée est rogné
    overflow: 'hidden',
  };

  return (
    <Card
      id={id}
      {...nameProps(read)}
      style={style}
      disabled={disabled}
      orientation={word(read('LayoutDirection')) === 'Horizontal' ? 'horizontal' : 'vertical'}
    >
      {(title || subtitle) && (
        <CardHeader
          header={<span style={{ color: cssColor(read('TitleColor')), fontSize: num(read('TitleSize')) ?? 16 }}>{title}</span>}
          description={<span style={{ color: cssColor(read('SubtitleColor')), fontSize: num(read('SubtitleSize')) ?? 14 }}>{subtitle}</span>}
        />
      )}
      {description && <span style={{ color: cssColor(read('DescriptionColor')), fontSize: num(read('DescriptionSize')) ?? 12 }}>{description}</span>}
      {children}
    </Card>
  );
}

// ─── Switch (FluentV9) ───────────────────────────────────────────────────────────
// Mêmes propriétés que ModernToggle (Checked, Label, LabelPosition, DisplayMode).
// Enregistré dans REGISTRY comme alias de ModernToggleView.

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
    <div id={id} style={style}>
      <span>{title}</span>
      {(userName || userEmail) && <span style={{ fontSize: 14 }}>{userName || userEmail}</span>}
    </div>
  );
}

// ─── InteractiveText (FluentV9) ──────────────────────────────────────────────────

export function InteractiveTextView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const text = textOf(read('Text'));
  const underline = bool(read('FontUnderline')) ?? true;
  const style: CSSProperties = {
    ...box,
    color: cssColor(read('FontColor')) ?? '#0078d4',
    textDecoration: underline ? 'underline' : undefined,
    cursor: disabled ? 'default' : 'pointer',
    display: 'flex',
    alignItems: 'center',
    whiteSpace: bool(read('Wrap')) ?? false ? 'normal' : 'nowrap',
    overflow: 'hidden',
  };
  return <div id={id} style={style} onClick={() => !disabled && client.select(id)}>{text}</div>;
}

// ─── Breadcrumb (FluentV9) ───────────────────────────────────────────────────────

export function BreadcrumbView({ id, read, box }: ViewProps) {
  const { store, client } = useRuntime();
  const items = read('Items');
  const rowIds = store.rowsOf(id) ?? [];
  const selectedIds = store.selectedOf(id) ?? [];
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = { ...box, display: 'flex', alignItems: 'center' };

  const table = Array.isArray(items) ? items : [];

  const onClick = (idx: number) => {
    if (disabled) return;
    client.pick(id, [rowIds[idx]!]);
  };

  // Le player nomme le groupe de navigation ; sans `AccessibleLabel` publié, on garde « Breadcrumb »
  const a11y = nameProps(read);
  return (
    <nav id={id} aria-label={a11y['aria-label'] ?? 'Breadcrumb'} lang={a11y.lang}>
      <Breadcrumb>
        {rowIds.map((rid, i) => (
          <BreadcrumbItem key={rid}>
            {i > 0 && <BreadcrumbDivider />}
            <BreadcrumbButton
              onClick={() => onClick(i)}
              disabled={disabled || (selectedIds.length > 0 && selectedIds.includes(rid))}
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

export function SpinButtonView({ id, name, instance, rows, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cellKey({ instance, control: name, property: 'Value', rows });
  const value = num(read('Value')) ?? 0;
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const step = num(read('Step')) ?? 1;
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = { ...box, ...modernFieldCursor(read) };

  const onChange = (_: unknown, data: { value?: number | null }) => {
    if (disabled || data.value == null) return;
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
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernLink ──────────────────────────────────────────────────────────────────

export function ModernLinkView({ id, read, box }: ViewProps) {
  const text = textOf(read('Text'));
  const url = textOf(read('URL'));
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const style: CSSProperties = { ...box, ...fontOverride(read) };
  if (disabled || !url) {
    return <span id={id} {...nameProps(read)} style={style}>{text}</span>;
  }
  return (
    <Link id={id} {...nameProps(read)} href={url} target="_blank" style={style} disabled={disabled}>
      {text}
    </Link>
  );
}

// ─── ModernInformationButton ─────────────────────────────────────────────────────
// Pas de composant Fluent dédié ; un bouton subtle circulaire avec tooltip.

export function ModernInformationButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const content = textOf(read('Content')) || undefined;
  const style: CSSProperties = { ...box, ...modernButtonCursor(read), display: 'flex', alignItems: 'center', justifyContent: 'center' };
  return (
    <Button
      id={id}
      {...nameProps(read)}
      appearance="subtle"
      shape="circular"
      icon={<span aria-hidden="true">ⓘ</span>}
      title={content}
      disabled={disabled}
      style={style}
      onClick={() => !disabled && client.select(id)}
    />
  );
}

// ─── ModernAvatar ────────────────────────────────────────────────────────────────

export function ModernAvatarView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const disabled = isDisabled(read) || displayMode(read) === 'View';
  const name = textOf(read('Name')) || undefined;
  const tooltip = textOf(read('Tooltip')) || undefined;
  const appearance = word(read('Appearance'));
  const shape = word(read('Shape')) === 'Square' ? 'square' : 'circular';
  const style: CSSProperties = { ...box };

  const image = read('Image');
  // `Image` d'un enregistrement arrive comme une URL (le moteur résout les médias)
  const src = typeof image === 'string' && image ? image : undefined;

  const color = appearance === 'Brand' ? 'brand' : appearance === 'Anchor' ? 'neutral' : 'colorful';

  return (
    <Avatar
      id={id}
      {...nameProps(read)}
      name={name}
      image={src ? { src } : undefined}
      color={color}
      shape={shape}
      title={tooltip}
      style={style}
      onClick={disabled ? undefined : () => client.select(id)}
    />
  );
}
