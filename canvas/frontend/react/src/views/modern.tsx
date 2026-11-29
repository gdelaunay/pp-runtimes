import { Fragment, useCallback, useEffect, useMemo, useRef, useState, type ChangeEvent, type CSSProperties, type RefObject } from 'react';
import { Avatar, AvatarGroup, AvatarGroupItem, AvatarGroupPopover, Badge, Button, Card, CardHeader, CardPreview, Checkbox, Combobox, Dropdown, InfoLabel, Input, Link, Option, Persona, ProgressBar, Radio, RadioGroup, Rating, Slider, SpinButton, Spinner, Switch, Tab, TabList, Textarea, tokens, type AvatarProps, type AvatarSize, type PresenceBadgeStatus } from '@fluentui/react-components';
import { ChevronRight20Regular } from '@fluentui/react-icons/svg/chevron-right';
import { Dismiss20Regular } from '@fluentui/react-icons/svg/dismiss';
import { interaction, nameProps } from '../a11y';
import { DatePicker, defaultDatePickerStrings } from '@fluentui/react-datepicker-compat';
import { calendarNames, formatDate, fromIso, parseDate, toIso } from '../date';
import { CLASSIC_ICONS, fluentIcon } from '../icons';
import { useField } from '../field';
import { locale, tr } from '../i18n';
import { triggerDelay } from '../input';
import { useAutoHeight } from '../measure';
import { type Value } from '../protocol';
import { useRowTexts, useRuntime, useTarget } from '../runtime';
import { optionText, rowIndexOf, textOf, type ViewProps } from './view';
import {
  ALIGN,
  bool,
  cssColor,
  iconSize,
  modernButtonCursor,
  modernCheckCursor,
  modernFieldCursor,
  num,
  paddingStyle,
  valignStyle,
  WEIGHTS,
  word,
  type Read,
} from '../style';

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

// `Layout` (relevé) : l'icône de Fluent (20×20, écart de 6 avec le texte) avant ou après le texte ; `IconOnly` sans nœud
// texte (le bouton n'a alors que l'`AccessibleLabel` pour nom), `TextOnly` sans icône
export function ModernButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { disabled, view } = interaction(read);
  const appearance = APPEARANCE[word(read('Appearance')) ?? 'Primary'] ?? 'primary';
  const layout = word(read('Layout')) ?? 'IconBefore';
  const label = layout === 'IconOnly' ? undefined : textOf(read('Text'));
  const tooltip = textOf(read('Tooltip')) || undefined;
  const Icon = layout === 'TextOnly' ? null : fluentIcon(textOf(read('Icon')), word(read('IconStyle')) === 'Filled') ?? null;
  const rotation = num(read('IconRotation')) ?? 0;
  const style: CSSProperties = {
    ...box,
    // Fluent borne un bouton icône seule à 32 : il garde ici sa boîte, l'icône centrée
    maxWidth: 'none',
    ...fontOverride(read),
    ...modernButtonCursor(read),
  };

  return (
    <Button
      id={id}
      {...nameProps(read)}
      appearance={appearance}
      style={style}
      // L'icône vient d'une table de module (composants stables) : la règle static-components s'y trompe
      // eslint-disable-next-line react-hooks/static-components
      icon={Icon ? <Icon style={rotation ? { transform: `rotate(${rotation}deg)` } : undefined} /> : undefined}
      iconPosition={layout === 'IconAfter' ? 'after' : 'before'}
      // View : `aria-disabled` — atteignable, geste refusé (relevé : le player pose cet attribut, le bouton garde `pointer`)
      disabled={view ? undefined : disabled}
      aria-disabled={view || undefined}
      title={tooltip}
      onClick={view ? undefined : () => client.select(id)}
    >
      {label}
    </Button>
  );
}

// ─── ModernTextInput ─────────────────────────────────────────────────────────

export function ModernTextInputView({ id, cell, read, box }: ViewProps) {
  const key = cell('Text');
  const remote = textOf(read('Text'));
  const placeholder = textOf(read('Placeholder')) || undefined;
  const multiline = word(read('Type')) === 'Multiline';
  const password = word(read('Type')) === 'Password';
  const search = word(read('Type')) === 'Search';
  const maxLength = num(read('MaxLength')) ?? 0;
  const { disabled, view } = interaction(read);
  const trigger = word(read('TriggerOutput'));
  const delay = triggerDelay(trigger);

  const field = useField({ cell: key, target: id, remote });
  const value = field.value;
  const send = (next: string) => field.type(next, delay);
  const onBlur = () => field.commit();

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

export function ModernCheckboxView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('Checked');
  const checked = bool(read('Checked')) ?? false;
  const label = textOf(read('Label'));
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = {
    ...box,
    ...modernCheckCursor(read),
  };

  const onChange = () => {
    if (inert) return;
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
      aria-disabled={view || undefined}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernToggle ────────────────────────────────────────────────────────────

export function ModernToggleView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('Checked');
  const checked = bool(read('Checked')) ?? false;
  const label = textOf(read('Label'));
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = {
    ...box,
    ...modernCheckCursor(read),
  };

  const onChange = () => {
    if (inert) return;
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
      aria-disabled={view || undefined}
      style={style}
      onChange={onChange}
    />
  );
}

// ─── ModernDropdown ──────────────────────────────────────────────────────────────

export function ModernDropdownView({ id, read, box, rowsOf, selectedOf, textsOf }: ViewProps) {
  const { client } = useRuntime();
  const rowIds = rowsOf() ?? [];
  const selectedIds = selectedOf() ?? [];
  const texts = textsOf();
  const { disabled, view, inert } = interaction(read);
  const placeholder = textOf(read('Placeholder')) || undefined;
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  // Texte affiché : SelectedText (publié par le moteur), sinon le libellé de la ligne sélectionnée
  const indexOf = rowIndexOf(rowIds);
  const selectedText = textOf(read('SelectedText'))
    || (selectedIds.length > 0 && rowIds.length > 0 ? optionText(texts, indexOf(selectedIds[0]!)) : '');

  const selectedOptions = selectedIds.length > 0 ? [String(indexOf(selectedIds[0]!))] : [];

  const onOptionSelect = (_: unknown, data: { optionValue: string | undefined; optionText: string | undefined }) => {
    if (inert || data.optionValue === undefined) return;
    const idx = Number(data.optionValue);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <Dropdown
      id={id}
      {...nameProps(read)}
      style={style}
      disabled={disabled}
      aria-disabled={view || undefined}
      placeholder={placeholder}
      value={selectedText}
      selectedOptions={selectedOptions}
      onOptionSelect={onOptionSelect}
    >
      {rowIds.map((rid, i) => (
        <Option key={rid} value={String(i)}>{optionText(texts, i)}</Option>
      ))}
    </Dropdown>
  );
}

// ─── ModernCombobox ──────────────────────────────────────────────────────────────

export function ModernComboboxView({ id, read, box, rowsOf, selectedOf, textsOf }: ViewProps) {
  const { client } = useRuntime();
  const rowIds = rowsOf() ?? [];
  const selectedIds = selectedOf() ?? [];
  const texts = textsOf();
  const { disabled, view, inert } = interaction(read);
  const placeholder = textOf(read('InputTextPlaceholder')) || undefined;
  const multi = bool(read('SelectMultiple')) ?? true;
  const [open, setOpen] = useState(false);
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  const indexOf = rowIndexOf(rowIds);
  const selectedOptions = selectedIds.map((sid) => String(indexOf(sid))).filter((s) => s !== '-1');
  // Fermé : libellés joints par « , » dans l'ordre d'`Items` (pas celui de la sélection), rognés par une ellipse ;
  // ouvert : vide, le placeholder revient (relevé)
  const value = open
    ? ''
    : selectedOptions.map(Number).sort((a, b) => a - b).map((i) => optionText(texts, i)).join(', ');
  // ✕ d'effacement (relevé) : volet ouvert avec une sélection, simple ou multiple, à la place du chevron ; il vide la
  // sélection (`OnChange`) et le volet reste ouvert. Posé à part : le `clearable` de Fluent ne vaut qu'en simple et paraît au repos
  const clear = open && selectedOptions.length > 0 && !inert;

  const onOptionSelect = (_: unknown, data: { optionValue: string | undefined; selectedOptions: string[] }) => {
    if (inert) return;
    const idxs = (multi ? data.selectedOptions : data.selectedOptions.slice(0, 1)).map(Number).filter((n) => n >= 0 && n < rowIds.length);
    client.pick(id, idxs.map((i) => rowIds[i]!));
  };

  return (
    <div style={{ position: 'relative', ...box, display: 'flex' }}>
      <Combobox
        id={id}
        {...nameProps(read)}
        style={{ ...style, position: undefined, left: undefined, top: undefined, width: '100%', height: '100%', minWidth: 0 }}
        disabled={disabled}
        aria-disabled={view || undefined}
        placeholder={placeholder}
        value={value}
        input={{ style: { textOverflow: 'ellipsis' } }}
        selectedOptions={selectedOptions}
        multiselect={multi}
        expandIcon={clear ? { style: { visibility: 'hidden' } } : undefined}
        onOpenChange={(_, data) => setOpen(data.open)}
        onOptionSelect={onOptionSelect}
      >
        {rowIds.map((rid, i) => (
          <Option key={rid} value={String(i)}>{optionText(texts, i)}</Option>
        ))}
      </Combobox>
      {clear && (
        <span
          aria-hidden
          className="fui-Combobox__clearIcon"
          style={{ position: 'absolute', right: 11, top: '50%', transform: 'translateY(-50%)', width: 20, height: 20, display: 'flex', color: tokens.colorNeutralForeground3, cursor: 'pointer' }}
          // Le focus reste dans le champ : le volet ne se ferme pas
          onMouseDown={(e) => e.preventDefault()}
          onClick={() => client.pick(id, [])}
        >
          <Dismiss20Regular />
        </span>
      )}
    </div>
  );
}

// ─── ModernRadio ─────────────────────────────────────────────────────────────────

export function ModernRadioView({ id, read, box, rowsOf, selectedOf, textsOf }: ViewProps) {
  const { client } = useRuntime();
  const rowIds = rowsOf() ?? [];
  const selectedIds = selectedOf() ?? [];
  const texts = textsOf();
  const { disabled, view, inert } = interaction(read);
  const vertical = word(read('Layout')) !== 'Horizontal';
  const style: CSSProperties = {
    ...box,
    display: 'flex',
    flexDirection: vertical ? 'column' : 'row',
    gap: 4,
    ...modernCheckCursor(read),
  };

  const indexOf = rowIndexOf(rowIds);
  const checkedValue = selectedIds.length > 0 ? String(indexOf(selectedIds[0]!)) : undefined;

  const onChange = (_: unknown, data: { value: string }) => {
    if (inert) return;
    const idx = Number(data.value);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <RadioGroup id={id} {...nameProps(read)} style={style} disabled={disabled} aria-disabled={view || undefined} value={checkedValue} onChange={onChange} name={id}>
      {rowIds.map((rid, i) => (
        <Radio key={rid} value={String(i)} label={optionText(texts, i)} />
      ))}
    </RadioGroup>
  );
}

// ─── ModernSlider ────────────────────────────────────────────────────────────────

export function ModernSliderView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('Value');
  const value = num(read('Value')) ?? num(read('Default')) ?? 0;
  const min = num(read('Min')) ?? 0;
  const max = num(read('Max')) ?? 100;
  const { disabled, view, inert } = interaction(read);
  const vertical = word(read('LayoutDirection')) === 'Vertical';
  const style: CSSProperties = { ...box };

  const onChange = (_: unknown, data: { value: number }) => {
    if (inert) return;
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
      aria-disabled={view || undefined}
      vertical={vertical}
      onChange={onChange}
    />
  );
}

// ─── ModernText ──────────────────────────────────────────────────────────────────

// Un `<pre>` comme au player : interligne 1,4 × la taille, 5 de marge verticale ; `AutoHeight` : lignes × interligne + 10,
// rapporté au moteur
export function ModernTextView({ id, read, box }: ViewProps) {
  const color = cssColor(read('Color'));
  const size = num(read('Size'));
  const text = textOf(read('Text'));
  const auto = bool(read('AutoHeight')) === true && text !== '';
  const ref = useAutoHeight<HTMLPreElement>(id, read, auto);
  const style: CSSProperties = {
    ...box,
    height: auto ? undefined : box.height,
    boxSizing: 'border-box',
    margin: 0,
    paddingTop: 5,
    paddingBottom: 5,
    font: 'inherit',
    lineHeight: 1.4,
    color,
    fontSize: size,
    textAlign: ALIGN[word(read('Align')) ?? 'Left'],
    whiteSpace: bool(read('Wrap')) ?? true ? 'pre-wrap' : 'pre',
    overflow: 'hidden',
  };
  return <pre ref={ref} id={id} {...nameProps(read)} style={style}>{text}</pre>;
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
  // Texte du badge : `Content` (seule propriété de texte du catalogue)
  const text = textOf(read('Content'));
  const style: CSSProperties = { ...box, display: 'flex', alignItems: 'center', justifyContent: 'center' };
  return <Badge id={id} {...nameProps(read)} style={style} appearance="tint">{text}</Badge>
}

// ─── ModernRating ────────────────────────────────────────────────────────────────

export function ModernRatingView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('Value');
  const value = num(read('Value')) ?? 0;
  const max = num(read('Max')) ?? 5;
  const { view, inert } = interaction(read);
  const style: CSSProperties = box;

  const onChange = (_: unknown, data: { value: number }) => {
    if (inert) return;
    client.input(key, data.value);
    client.change(id);
  };

  return <Rating id={id} {...nameProps(read)} style={style} value={value} max={max} aria-disabled={view || undefined} onChange={inert ? undefined : onChange} />;
}

// ─── ModernTabList ────────────────────────────────────────────────────────────────

export function ModernTabListView({ id, read, box, rowsOf, selectedOf, textsOf }: ViewProps) {
  const { client } = useRuntime();
  const rowIds = rowsOf() ?? [];
  const selectedIds = selectedOf() ?? [];
  const texts = textsOf();
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = { ...box, ...modernButtonCursor(read) };

  const indexOf = rowIndexOf(rowIds);
  const selectedIdx = selectedIds.length > 0 ? indexOf(selectedIds[0]!) : -1;

  const onTabSelect = (_: unknown, data: { value: unknown }) => {
    if (inert) return;
    const idx = Number(data.value);
    if (idx >= 0 && idx < rowIds.length) client.pick(id, [rowIds[idx]!]);
  };

  return (
    <TabList id={id} {...nameProps(read)} style={style} disabled={disabled} aria-disabled={view || undefined} selectedValue={selectedIdx >= 0 ? String(selectedIdx) : undefined} onTabSelect={onTabSelect}>
      {rowIds.map((rid, i) => (
        <Tab key={rid} value={String(i)}>{optionText(texts, i)}</Tab>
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
  const size = iconSize(read);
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
  // L'icône vient d'une table de module (composants stables, pas créés au rendu) : la règle static-components s'y trompe
  // eslint-disable-next-line react-hooks/static-components
  const glyph = Icon ? <Icon style={{ width: size, height: size }} /> : null;
  return <div id={id} {...nameProps(read)} style={style}>{glyph ?? name ?? textOf(read('Icon'))}</div>;
}

// ─── ModernNumberInput ────────────────────────────────────────────────────────────

// Une saisie numérique vidée part en `null` : le protocole rend `Blank` par le vide, et un champ qui enverrait
// 0 à l'effacement ne peut plus jamais être vide (le moteur le renverrait) — écart de parité relevé par l'audit.
const numberValue = (text: string): Value => (text === '' ? null : Number(text));

export function ModernNumberInputView({ id, cell, read, box }: ViewProps) {
  const key = cell('Value');
  // `Default` ne fait repli tant que `Value` n'est pas publiée ; une `Value` publiée à `null` (Blank)
  // s'affiche vide — un champ effacé ne doit pas voir sa valeur par défaut revenir.
  const published = read('Value');
  const value = published === undefined ? num(read('Default')) : num(published);
  // `Precision` (relevé) : nombre de décimales du texte affiché, y compris la valeur reçue (`3.14159` → `3` à 0, `3.14`
  // à 2) ; `Auto` garde ce qui est saisi ou reçu. La saisie n'est pas arrondie pendant la frappe, seulement au blur.
  const decimals = word(read('Precision'));
  const precision = decimals && decimals !== 'Auto' && /^\d+$/.test(decimals) ? Number(decimals) : null;
  const format = (text: string) => {
    if (precision === null || text === '') return text;
    const n = Number(text);
    return Number.isNaN(n) ? text : String(Number(n.toFixed(precision)));
  };
  const min = num(read('Min'));
  const max = num(read('Max'));
  const { disabled, view } = interaction(read);
  const placeholder = textOf(read('HintText')) || undefined;
  const trigger = word(read('TriggerOutput'));
  const delay = triggerDelay(trigger);

  const field = useField({ cell: key, target: id, remote: value === undefined ? '' : format(String(value)), toValue: numberValue });
  // Le brouillon de la frappe s'affiche tel quel ; sans brouillon, la valeur publiée est arrondie à `Precision`
  const display = field.value;

  const send = (next: string) => {
    // Ne laisse passer que des chiffres, point, moins
    if (next && !/^-?\d*\.?\d*$/.test(next)) return;
    field.type(next, delay);
  };

  const onBlur = () => field.commit();

  const style: CSSProperties = { ...box, ...fontOverride(read), ...modernFieldCursor(read) };
  // Comme au player (relevé DOM) : un `SpinButton` Fluent, ses boutons « Increment value » / « Decrement value » ; un pas
  // (bouton, flèches) valide aussitôt, la frappe suit `TriggerOutput` et valide au blur
  const step = num(read('Step')) ?? 1;
  return (
    <SpinButton
      id={id}
      {...nameProps(read)}
      value={display === '' || Number.isNaN(Number(display)) ? null : Number(display)}
      displayValue={display}
      step={step}
      min={min}
      max={max}
      disabled={disabled}
      style={style}
      input={{
        placeholder,
        readOnly: view,
        inputMode: 'decimal',
        onChange: (e: ChangeEvent<HTMLInputElement>) => send(e.target.value),
        onBlur,
      }}
      onChange={(_, data) => {
        if (view || data.value == null) return;
        field.type(String(data.value), 0);
        field.commit();
      }}
    />
  );
}

// ─── ModernDatePicker ─────────────────────────────────────────────────────────────

// Saisie au rythme « validation » (relevé) : rien ne part pendant la frappe, la date part à Entrée ou au blur,
// d'où un composant à part plutôt que `useField`. Le DatePicker de Fluent valide déjà ainsi (champ vidé → blank, Entrée
// rouvre le calendrier) ; un texte refusé reste affiché et rend `SelectedDate` blank, Entrée y prend la date du jour (relevé).
const WEEK_START: Record<string, number> = { Sunday: 0, Monday: 1, MondayZero: 1, Tuesday: 2, Wednesday: 3, Thursday: 4, Friday: 5, Saturday: 6 };
// Libellés de Fluent dans la langue de la page (ses défauts sont en anglais) ; le « {0} » que Fluent remplit passe en valeur
const SLOT = '{0}';
const CALENDAR = {
  ...defaultDatePickerStrings,
  ...calendarNames(),
  goToToday: tr`Aller à aujourd’hui`,
  weekNumberFormatString: tr`Semaine ${SLOT}`,
  prevMonthAriaLabel: tr`Mois précédent`,
  nextMonthAriaLabel: tr`Mois suivant`,
  prevYearAriaLabel: tr`Année précédente`,
  nextYearAriaLabel: tr`Année suivante`,
  prevYearRangeAriaLabel: tr`Années précédentes`,
  nextYearRangeAriaLabel: tr`Années suivantes`,
  closeButtonAriaLabel: tr`Fermer le calendrier`,
  selectedDateFormatString: tr`Date sélectionnée ${SLOT}`,
  todayDateFormatString: tr`Aujourd’hui, ${SLOT}`,
  monthPickerHeaderAriaLabel: tr`${SLOT}, changer d’année`,
  yearPickerHeaderAriaLabel: tr`${SLOT}, changer de mois`,
  dayMarkedAriaLabel: tr`marqué`,
};

export function ModernDatePickerView({ id, cell, read, box }: ViewProps) {
  const { client } = useRuntime();
  const key = cell('SelectedDate');
  // Le moteur publie SelectedDate en texte (yyyy-MM-dd)
  const remote = textOf(read('SelectedDate'));
  // Texte refusé (relevé : le player le garde, `SelectedDate` blank sans `OnChange`) : Fluent remet le texte de sa date, d'où
  // un `formatDate` qui rend ce texte et une `value` gardée côté Fluent tant qu'il est là
  const [refusal, setRefusal] = useState<{ text: string; kept: Date | null } | null>(null);
  const refused = refusal?.text ?? null;
  // Fluent remet son texte dans la même passe que le refus, avant le nouvel état : `show` lit aussi le refus en cours
  const refusing = useRef<string | null>(null);
  // Après un refus, Fluent remet sa date par `onSelectDate` : cet appel-là est ignoré
  const restoring = useRef(false);
  const setRefused = (text: null) => {
    refusing.current = text;
    setRefusal(text);
  };
  // `value` et `formatDate` stables : le DatePicker remet son texte à chaque nouvelle valeur de l'un ou l'autre
  const remoteDate = useMemo(() => fromIso(remote) ?? null, [remote]);
  const value = refusal ? refusal.kept : remoteDate;
  const format = word(read('Format'));
  const show = useCallback((date?: Date) => refusing.current ?? refused ?? (date ? formatDate(date, format) : ''), [format, refused]);
  const parse = useCallback((text: string) => {
    const date = parseDate(text);
    if (!date && text.trim() !== '') {
      refusing.current = text;
      restoring.current = true;
      setRefusal({ text, kept: remoteDate });
    }
    return date;
  }, [remoteDate]);
  const placeholder = textOf(read('Placeholder')) || undefined;
  const { disabled, view, inert } = interaction(read);
  const style: CSSProperties = { ...box, ...modernFieldCursor(read) };

  const onSelectDate = (date: Date | null | undefined) => {
    if (restoring.current) {
      restoring.current = false;
      return;
    }
    if (inert) return;
    setRefused(null);
    const next = date ? toIso(date) : null;
    if (next === (remote || null)) return;
    client.input(key, next);
    client.change(id);
  };
  // Refus : `SelectedDate` blank, sans `OnChange`
  useEffect(() => {
    if (refused !== null && remote) client.input(key, null);
  }, [refused, remote, client, key]);

  return (
    <DatePicker
      id={id}
      {...nameProps(read)}
      style={style}
      value={value}
      placeholder={placeholder}
      disabled={disabled}
      aria-disabled={view || undefined}
      allowTextInput={(bool(read('IsEditable')) ?? false) && !view}
      firstDayOfWeek={WEEK_START[word(read('StartOfWeek')) ?? 'Sunday'] ?? 0}
      strings={CALENDAR}
      formatDate={show}
      parseDateFromString={parse}
      onSelectDate={onSelectDate}
      onInput={() => refused !== null && setRefused(null)}
      onKeyDownCapture={(e) => {
        // Entrée sur un texte refusé : la date du jour (relevé)
        if (e.key === 'Enter' && refused !== null && !inert) onSelectDate(new Date());
      }}
    />
  );
}

// ─── ModernCard ───────────────────────────────────────────────────────────────────
// En-tête et corps viennent des propriétés publiées : `Title` et `Subtitle` dans l'en-tête, `Description` dans le corps.
// Rien de plus ne se monte : Power Apps ne donne à la carte ni pied dédié (aucune propriété) ni enfants (`nesting` non
// pris en charge) ; `children` reste rendu, comme dans tout conteneur.

export const SHADOWS: Record<string, string> = {
  None: 'none',
  Semilight: tokens.shadow2,
  Light: tokens.shadow4,
  Regular: tokens.shadow8,
  Semibold: tokens.shadow16,
  Bold: tokens.shadow28,
  ExtraBold: tokens.shadow64,
};

// `ImagePosition` de l'image de la carte → fond CSS (relevé : `Fill` en `cover`)
const CARD_IMAGE: Record<string, CSSProperties> = {
  Fill: { backgroundSize: 'cover', backgroundRepeat: 'no-repeat' },
  Fit: { backgroundSize: 'contain', backgroundRepeat: 'no-repeat' },
  Stretch: { backgroundSize: '100% 100%', backgroundRepeat: 'no-repeat' },
  Center: { backgroundRepeat: 'no-repeat' },
  Tile: { backgroundRepeat: 'repeat', backgroundPosition: 'left top' },
};

// Comme au player (relevé) : `Image` dans un `CardPreview` qui prend la place libre, en fond centré ; `HeaderImage` de 32×32
// devant le titre. Une image blank (l'exemple par défaut, média sans fichier) n'est pas rendue.
export function ModernCardView({ id, read, box, children }: ViewProps) {
  const { disabled } = interaction(read);
  const title = textOf(read('Title'));
  const subtitle = textOf(read('Subtitle'));
  const description = textOf(read('Description'));
  const image = textOf(read('Image'));
  const headerImage = textOf(read('HeaderImage'));
  const preview = image && (
    <CardPreview style={{ flex: '1 1 0', minHeight: 0 }}>
      <div
        role="img"
        aria-label={textOf(read('ImageAccessibleLabel')) || undefined}
        style={{ height: '100%', backgroundImage: `url("${image}")`, backgroundPosition: 'center', ...CARD_IMAGE[word(read('ImagePosition')) ?? 'Fill'] }}
      />
    </CardPreview>
  );
  const after = word(read('ImagePlacement')) === 'AfterHeader';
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
      // Nom du player (relevé, texte du player en anglais) : « Card. Title: …. Subtitle: … », sauf `AccessibleLabel` ; arrêt de tabulation
      aria-label={tr`Carte. Titre : ${title}. Sous-titre : ${subtitle}`}
      tabIndex={0}
      {...nameProps(read)}
      style={style}
      disabled={disabled}
      orientation={word(read('LayoutDirection')) === 'Horizontal' ? 'horizontal' : 'vertical'}
    >
      {!after && preview}
      {(title || subtitle || headerImage) && (
        <CardHeader
          image={headerImage ? <img src={headerImage} alt={textOf(read('HeaderImageAccessibleLabel'))} style={{ width: 32, height: 32 }} /> : undefined}
          header={<span style={{ color: cssColor(read('TitleColor')), fontSize: num(read('TitleSize')) ?? 16 }}>{title}</span>}
          description={<span style={{ color: cssColor(read('SubtitleColor')), fontSize: num(read('SubtitleSize')) ?? 14 }}>{subtitle}</span>}
        />
      )}
      {description && <span style={{ color: cssColor(read('DescriptionColor')), fontSize: num(read('DescriptionSize')) ?? 12 }}>{description}</span>}
      {after && preview}
      {children}
    </Card>
  );
}

// ─── ModernLink ──────────────────────────────────────────────────────────────────

export function ModernLinkView({ id, read, box }: ViewProps) {
  const text = textOf(read('Text'));
  const url = textOf(read('URL'));
  const { disabled, view, inert } = interaction(read);
  // `AutoHeight` : hauteur du contenu, rapportée au moteur comme pour `ModernText`
  const auto = bool(read('AutoHeight')) === true && text !== '';
  const ref = useAutoHeight<HTMLElement>(id, read, auto);
  // Relevé DOM : 15 px, interligne 21 (1,4), 5 de marge autour du texte, retours gardés ; `AutoHeight` = lignes × 21 + 10
  const style: CSSProperties = { ...box, height: auto ? undefined : box.height, boxSizing: 'border-box', padding: 5, whiteSpace: 'pre-wrap', ...fontOverride(read), lineHeight: 1.4 };
  if (!url || disabled) {
    return <span ref={ref as RefObject<HTMLSpanElement>} id={id} {...nameProps(read)} style={style}>{text}</span>;
  }
  // `View` : le lien reste posé et atteignable, la navigation est refusée (relevé : `View` garde couleurs
  // et curseur d'`Edit`, seul le geste est inerte).
  return (
    <Link
      ref={ref as RefObject<HTMLAnchorElement>}
      id={id}
      // Relevé : nommé par son texte, l'URL en description
      aria-label={text}
      aria-description={url}
      {...nameProps(read)}
      href={url}
      target="_blank"
      style={style}
      aria-disabled={view || undefined}
      onClick={inert ? (e) => e.preventDefault() : undefined}
    >
      {text}
    </Link>
  );
}

// ─── ModernInformationButton ─────────────────────────────────────────────────────
// Comme au player (relevé) : `InfoLabel` de Fluent sans libellé, son `InfoButton` de 32×32 (nommé « information ») ouvre
// `Content` en popover au clic.

export function ModernInformationButtonView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { disabled, view, inert } = interaction(read);
  const content = textOf(read('Content')) || undefined;
  const { lang, ...names } = nameProps(read);
  return (
    <InfoLabel
      id={id}
      lang={lang}
      info={content}
      style={{ ...box, display: 'flex', alignItems: 'center', justifyContent: 'center' }}
      infoButton={{
        ...names,
        // InfoButton n'a pas de `disabled` : grisé et inerte par aria-disabled
        'aria-disabled': disabled || view || undefined,
        tabIndex: disabled ? -1 : undefined,
        style: { width: 32, height: 32, ...modernButtonCursor(read) },
        onClick: () => !inert && client.select(id),
      }}
    />
  );
}

// ─── ModernAvatar ────────────────────────────────────────────────────────────────

export function ModernAvatarView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { view, inert } = interaction(read);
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
      aria-disabled={view || undefined}
      style={style}
      onClick={inert ? undefined : () => client.select(id)}
    />
  );
}

// ─── ModernPersona ───────────────────────────────────────────────────────────────

// `Presence` publié → statut du badge Fluent ; `None` (défaut) : pas de badge.
const PRESENCE: Record<string, PresenceBadgeStatus> = {
  Available: 'available',
  Away: 'away',
  Blocked: 'blocked',
  Busy: 'busy',
  'Do not disturb': 'do-not-disturb',
  Offline: 'offline',
  'Out of office': 'out-of-office',
  Unknown: 'unknown',
};

// Persona Fluent : `Name` en texte principal (et nom de l'avatar), `Caption` en secondaire, `Details` en tertiaire ;
// `Image`, `Appearance`, `Shape` sur l'avatar, `Presence`/`OutOfOffice` sur le badge. `Size` (0 par défaut) n'est pas
// mappé : la taille de Fluent est un préréglage, comme sur `ModernAvatar`.
export function ModernPersonaView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { view, inert } = interaction(read);
  const name = textOf(read('Name'));
  const caption = textOf(read('Caption'));
  const details = textOf(read('Details'));
  const image = read('Image');
  const src = typeof image === 'string' && image ? image : undefined;
  const appearance = word(read('Appearance'));
  const color = appearance === 'Brand' ? 'brand' : appearance === 'Anchor' ? 'neutral' : 'colorful';
  const presence = PRESENCE[word(read('Presence')) ?? ''];
  // Relevé : lignes empilées sans écart, hauteur de ligne 1,4 × la taille (22,4 / 19,6 / 16,8 aux défauts 16/14/12).
  const textStyle = (colorProp: string, sizeProp: string, fallback: number): CSSProperties => ({
    color: cssColor(read(colorProp)),
    fontSize: num(read(sizeProp)) ?? fallback,
    lineHeight: num(read('LineHeight')) ?? 1.4,
  });
  const style: CSSProperties = {
    ...box,
    ...paddingStyle(read),
    ...valignStyle(read),
    color: cssColor(read('Color')),
    fontFamily: word(read('Font')) || undefined,
    fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''],
    fontStyle: bool(read('Italic')) ? 'italic' : undefined,
  };
  return (
    <Persona
      id={id}
      {...nameProps(read)}
      primaryText={{ children: name, style: textStyle('NameColor', 'NameSize', 16) }}
      secondaryText={caption ? { children: caption, style: textStyle('CaptionColor', 'CaptionSize', 14) } : undefined}
      tertiaryText={details ? { children: details, style: textStyle('DetailsColor', 'DetailsSize', 12) } : undefined}
      avatar={{ name: name || undefined, image: src ? { src } : undefined, color, shape: word(read('Shape')) === 'Square' ? 'square' : 'circular' }}
      presence={presence ? { status: presence, outOfOffice: bool(read('OutOfOffice')) ?? false } : undefined}
      textPosition={word(read('TextPosition')) === 'Before' ? 'before' : 'after'}
      textAlignment={word(read('TextAlignment')) === 'Center' ? 'center' : 'start'}
      style={style}
      aria-disabled={view || undefined}
      onClick={inert ? undefined : () => client.select(id)}
    />
  );
}

// ─── ModernMetricCard ────────────────────────────────────────────────────────────

// Pastille de tendance selon TrendType (relevé, sans flèche) : texte, fond, bordure.
const TREND_PILL: Record<string, CSSProperties> = {
  Positive: { color: tokens.colorPaletteGreenForeground1, background: tokens.colorPaletteGreenBackground1, borderColor: tokens.colorPaletteGreenBorder1 },
  Negative: { color: tokens.colorPaletteRedForeground1, background: tokens.colorPaletteRedBackground1, borderColor: tokens.colorPaletteRedBorder1 },
  Neutral: { color: tokens.colorNeutralForeground3, background: tokens.colorNeutralBackground1, borderColor: tokens.colorNeutralStroke2 },
};

// Nom accessible de la pastille (relevé : « Plus 18,6; Positif », « Minus 7,5; Négatif » — le player laisse le mot en
// anglais —, « 0; Neutre » : ni Plus ni Moins à zéro ; le mot ne suit que la valeur, la nature vient de TrendType).
function trendLabel(value: number, type: string): string {
  const amount = Math.abs(value).toLocaleString(locale());
  const kind = type === 'Negative' ? tr`Négatif` : type === 'Positive' ? tr`Positif` : tr`Neutre`;
  if (value === 0) return `${amount}; ${kind}`;
  return value < 0 ? tr`Moins ${amount}; ${kind}` : tr`Plus ${amount}; ${kind}`;
}

// Police d'un texte de la carte : `{préfixe}Font`/`FontWeight`/`Italic`/`Size` (Title, DisplayText, Description) ;
// graisse et hauteur de ligne par défaut relevées.
const metricText = (read: Read, prefix: string, size: number, weight: number, lineHeight: number): CSSProperties => ({
  fontFamily: word(read(`${prefix}Font`)) || undefined,
  fontWeight: WEIGHTS[word(read(`${prefix}FontWeight`)) ?? ''] ?? weight,
  fontStyle: bool(read(`${prefix}Italic`)) ? 'italic' : undefined,
  fontSize: num(read(`${prefix}Size`)) ?? size,
  lineHeight: `${lineHeight}px`,
});

// Liseré de `HighlightColor` : bande de 4px posée sur le bord `HighlightPosition`, sans décaler le contenu.
const HIGHLIGHT_EDGE: Record<string, CSSProperties> = {
  Top: { top: 0, left: 0, right: 0, height: 4 },
  Bottom: { bottom: 0, left: 0, right: 0, height: 4 },
  Left: { top: 0, bottom: 0, left: 0, width: 4 },
  Right: { top: 0, bottom: 0, right: 0, width: 4 },
};

// Carte de mesures (relevé) : `Card` en colonne, padding 20, écart 8 — `Title`, `DisplayText` (la valeur),
// `Description`, puis la tendance : pastille `TrendValue` signée, colorée par `TrendType`, et `TrendText` dessous.
export function ModernMetricCardView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { disabled, view, inert } = interaction(read);
  const title = textOf(read('Title'));
  const displayText = textOf(read('DisplayText'));
  const description = textOf(read('Description'));
  const trendText = textOf(read('TrendText')).trim();
  const trendValue = num(read('TrendValue'));
  const trendType = word(read('TrendType')) ?? 'Neutral';
  const auto = bool(read('AutoHeight')) === true;
  const ref = useAutoHeight<HTMLDivElement>(id, read, auto);
  const highlight = cssColor(read('HighlightColor')) ?? tokens.colorBrandBackground;
  const edge = HIGHLIGHT_EDGE[word(read('HighlightPosition')) ?? 'Top'];
  const shadow = word(read('DropShadow')) ?? 'Light';
  const style: CSSProperties = {
    ...box,
    height: auto ? undefined : box.height,
    boxSizing: 'border-box',
    padding: 20,
    gap: 8,
    justifyContent: 'flex-start',
    background: cssColor(read('Fill')),
    borderRadius: `${num(read('RadiusTopLeft')) ?? 16}px ${num(read('RadiusTopRight')) ?? 16}px ${num(read('RadiusBottomRight')) ?? 16}px ${num(read('RadiusBottomLeft')) ?? 16}px`,
    // relevé : l'ombre par défaut (Light) est shadow2 sur cette carte
    boxShadow: shadow === 'Light' ? tokens.shadow2 : SHADOWS[shadow],
    overflow: word(read('Overflow')) === 'Scroll' ? 'auto' : 'hidden',
  };
  return (
    <Card
      ref={ref}
      id={id}
      {...nameProps(read)}
      title={textOf(read('Tooltip')) || undefined}
      style={style}
      disabled={disabled}
      aria-disabled={view || undefined}
      onClick={inert ? undefined : () => client.select(id)}
    >
      {edge && <span aria-hidden style={{ position: 'absolute', ...edge, background: highlight }} />}
      {title && <span style={{ ...metricText(read, 'Title', 14, 600, 20), color: tokens.colorNeutralForeground1 }}>{title}</span>}
      {displayText && <span style={{ ...metricText(read, 'DisplayText', 32, 600, 40), color: tokens.colorNeutralForeground1 }}>{displayText}</span>}
      {description && <span style={{ ...metricText(read, 'Description', 12, 400, 18), color: tokens.colorNeutralForeground2 }}>{description}</span>}
      {trendValue !== undefined && (
        <Badge
          appearance="outline"
          shape="rounded"
          role="img"
          aria-label={trendLabel(trendValue, trendType)}
          style={{ ...(TREND_PILL[trendType] ?? TREND_PILL.Neutral), alignSelf: 'flex-start', height: 'auto', padding: '3px 8px', borderRadius: 14, fontSize: 14, fontWeight: 600, lineHeight: '20px' }}
        >
          {`${trendValue > 0 ? '+' : ''}${trendValue.toLocaleString(locale())}`}
        </Badge>
      )}
      {trendText && <span style={{ fontSize: 14, lineHeight: '20px', color: tokens.colorNeutralForeground2 }}>{trendText}</span>}
    </Card>
  );
}

// ─── ModernAvatarGroup ───────────────────────────────────────────────────────────

// `ItemPresence` publié : statut Fluent déjà tel quel (« available »… du jeu de données) ou nom Power Apps (« Available »…)
// via la table PRESENCE de ModernPersona.
const presenceOf = (v: string | undefined): PresenceBadgeStatus | undefined =>
  v ? PRESENCE[v] ?? ((Object.values(PRESENCE) as string[]).includes(v) ? (v as PresenceBadgeStatus) : undefined) : undefined;

// `AvatarSize` → taille Fluent supportée la plus proche (préréglages).
const AVATAR_SIZES = [16, 20, 24, 28, 32, 36, 40, 48, 56, 64, 72, 96, 120, 128];
const groupSize = (read: Read): AvatarSize => {
  const n = num(read('AvatarSize')) ?? 32;
  return AVATAR_SIZES.reduce((a, b) => (Math.abs(b - n) < Math.abs(a - n) ? b : a)) as AvatarSize;
};

// Relevé en « Pile » (taille 32) : chaque avatar dans une case 44 × 44 (avatar en haut à gauche, décalé de 6 en
// hauteur), les cases suivantes à −16 px — pas de 28 px, recouvrement de 4 px. `Gap` est sans effet en pile.
const stackItem = (first: boolean): CSSProperties => ({ width: 44, height: 44, boxSizing: 'border-box', padding: '6px 12px 6px 0', marginLeft: first ? 0 : -16 });

// Relevé en « Spread » (taille 32) : bords gauches à 52 d'écart (avatar de 32 + 20), `Gap` sans effet (52 avec ou sans),
// le « +N » à la suite, pastille de 32 dans un bouton transparent de 44 centré sur la rangée.
const SPREAD_STEP = 52;
const spreadItem = (size: number, first: boolean): CSSProperties => ({ marginLeft: first ? 0 : SPREAD_STEP - size });

// Une ligne du groupe : ses champs Item* publiés par ligne (cible `id#ligne`), rendus en AvatarGroupItem.
function AvatarGroupRow({ target, shape, showPresence, appearance, style }: { target: string; shape: 'circular' | 'square'; showPresence: boolean; appearance: string; style?: CSSProperties }) {
  const { read } = useTarget(target);
  const name = textOf(read('ItemName')) || undefined;
  const image = read('ItemImage');
  const src = typeof image === 'string' && image ? image : undefined;
  const itemColor = word(read('ItemColor'));
  const color = (itemColor || (appearance === 'Brand' ? 'brand' : appearance === 'Anchor' ? 'neutral' : 'colorful')) as AvatarProps['color'];
  const presence = showPresence ? presenceOf(word(read('ItemPresence'))) : undefined;
  const initials = textOf(read('ItemInitials')) || undefined;
  const tooltip = textOf(read('ItemTooltip')) || undefined;
  return (
    <AvatarGroupItem
      title={tooltip}
      style={style}
      overflowLabel={{ style: { fontWeight: 600, color: tokens.colorNeutralForeground2 } }}
      avatar={{ name, image: src ? { src } : undefined, color, shape, initials, badge: presence ? { status: presence } : undefined }}
    />
  );
}

// Groupe d'avatars Fluent : une ligne de Items par AvatarGroupItem (champs Item* par ligne), `MaxInlineItems` en ligne,
// le reste en AvatarGroupPopover (OverflowIndicator) ; `Layout`, `AvatarSize`, `Shape`, `ShowPresence`, `Appearance`
// (couleur par défaut, ItemColor l'emporte par ligne).
export function ModernAvatarGroupView({ id, read, box, rowsOf }: ViewProps) {
  const { client } = useRuntime();
  const { view, inert } = interaction(read);
  const rows = rowsOf() ?? [];
  const appearance = word(read('Appearance')) ?? 'Brand';
  const shape = word(read('Shape')) === 'Square' ? 'square' : 'circular';
  const showPresence = bool(read('ShowPresence')) ?? true;
  const maxInline = num(read('MaxInlineItems')) ?? 5;
  const inline = rows.slice(0, maxInline);
  const overflow = rows.slice(maxInline);
  const indicator = word(read('OverflowIndicator'));
  const stack = word(read('Layout')) === 'Stack';
  const size = groupSize(read);
  const style: CSSProperties = { ...box, ...paddingStyle(read), ...valignStyle(read) };
  return (
    <AvatarGroup
      id={id}
      layout={stack ? 'stack' : 'spread'}
      size={size}
      style={style}
      aria-disabled={view || undefined}
      onClick={inert ? undefined : () => client.select(id)}
      {...nameProps(read)}
    >
      {inline.map((row, i) => <AvatarGroupRow key={row} target={`${id}#${row}`} shape={shape} showPresence={showPresence} appearance={appearance} style={stack ? stackItem(i === 0) : spreadItem(size, i === 0)} />)}
      {overflow.length > 0 && (
        // Relevé : bouton « +N » à la suite des avatars (44 × 44 transparent, pastille de 32 blanche, bordure #D1D1D1,
        // texte 14/600 #424242), nom accessible « Afficher 2 personnes supplémentaires » ; fenêtre 260 de large, 320 au
        // plus, une ligne de 44 par personne cachée, nom en 14/600.
        <AvatarGroupPopover
          indicator={indicator === 'Icon' ? 'icon' : indicator === 'Count' ? 'count' : undefined}
          count={overflow.length}
          tooltip={{ content: tr`Afficher ${overflow.length} personnes supplémentaires`, relationship: 'label' }}
          triggerButton={{
            style: {
              marginLeft: stack ? -16 : SPREAD_STEP - size,
              width: 44,
              height: 44,
              minWidth: 44,
              padding: 0,
              border: 'none',
              background: 'transparent',
              alignSelf: 'center',
            },
            children: (
              <span
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  width: 32,
                  height: 32,
                  boxSizing: 'border-box',
                  borderRadius: '50%',
                  background: tokens.colorNeutralBackground1,
                  border: `1px solid ${tokens.colorNeutralStroke1}`,
                  color: tokens.colorNeutralForeground2,
                  fontSize: 14,
                  fontWeight: 600,
                  lineHeight: '14px',
                }}
              >
                {`+${overflow.length}`}
              </span>
            ),
          }}
          content={{ style: { width: 260, maxHeight: 320, boxSizing: 'border-box', padding: 4, gap: 2 } }}
        >
          {overflow.map((row) => <AvatarGroupRow key={row} target={`${id}#${row}`} shape={shape} showPresence={showPresence} appearance={appearance} />)}
        </AvatarGroupPopover>
      )}
    </AvatarGroup>
  );
}

// ─── ModernCardGallery ───────────────────────────────────────────────────────────

// Une ligne de la galerie : ses champs Title/Subtitle/Description/Image/HeaderImage publiés par ligne, rendus en Card ;
// le style de carte (Card*…) et les couleurs/tailles de textes viennent du contrôle. Relevé (carte de 200) : aperçu de 134
// pleine largeur (−12 sous l'image), en-tête de 78 (padding 0 12, image 36 à 12 du titre), titre 16/700 sur 22, sous-titre
// 14/400 sur 20, tous deux #242424 ; fond #F5F5F5 au survol. Sélectionnée : anneau SelectedCardBorderColor (marque) de
// SelectedCardBorderThickness, fond SelectedCardFill. Sélecteur (ShowSelector) de 18 à 8 du coin haut droit : rond en
// sélection simple, rempli de la marque une fois choisi ; carré (radius 2) en multiple, coché d'une marque blanche.
type CardSelection = { selected: boolean; multiple: boolean; selector: boolean; pick?: () => void };

function CardSelector({ selected, multiple }: { selected: boolean; multiple: boolean }) {
  return (
    <span
      aria-hidden
      data-affordance={multiple ? 'checkbox' : 'radio'}
      style={{
        position: 'absolute', top: 8, right: 8, width: 18, height: 18, boxSizing: 'border-box',
        borderRadius: multiple ? 2 : '50%',
        border: `1px solid ${selected ? tokens.colorBrandBackground : tokens.colorNeutralStroke1}`,
        background: selected ? tokens.colorBrandBackground : tokens.colorNeutralBackground1,
      }}
    >
      {multiple && selected && (
        <span style={{ position: 'absolute', left: 5, top: 1, width: 5, height: 9, boxSizing: 'border-box', borderRight: '2px solid white', borderBottom: '2px solid white', transform: 'rotate(45deg)' }} />
      )}
    </span>
  );
}

function CardGalleryRow({ target, read, selection }: { target: string; read: Read; selection: CardSelection }) {
  const { read: rowRead } = useTarget(target);
  const [hover, setHover] = useState(false);
  const { selected, multiple, selector, pick } = selection;
  const title = textOf(rowRead('Title'));
  const subtitle = textOf(rowRead('Subtitle'));
  const description = textOf(rowRead('Description'));
  const image = textOf(rowRead('Image'));
  const headerImage = textOf(rowRead('HeaderImage'));
  const preview = image && (
    <CardPreview style={{ flex: '0 0 134px', marginBottom: -12 }}>
      <div
        role="img"
        aria-label={textOf(read('ImageAccessibleLabel')) || undefined}
        style={{ height: '100%', backgroundImage: `url("${image}")`, backgroundPosition: 'center', ...CARD_IMAGE[word(read('CardImagePosition')) ?? 'Fill'] }}
      />
    </CardPreview>
  );
  const after = word(read('CardImagePlacement')) === 'AfterHeader';
  const radius = num(read('CardBorderRadius')) ?? 16;
  const style: CSSProperties = {
    background: hover ? tokens.colorNeutralBackground1Hover : (selected && cssColor(read('SelectedCardFill'))) || cssColor(read('CardFill')),
    borderRadius: radius,
    boxShadow: SHADOWS[word(read('CardDropShadow')) ?? 'Regular'],
    overflow: 'hidden',
    width: '100%',
    height: num(read('CardHeight')) ?? 200,
    padding: 0,
    gap: 0,
  };
  const ring = cssColor(read('SelectedCardBorderColor')) ?? tokens.colorBrandBackground;
  return (
    <div
      role="gridcell"
      aria-selected={pick ? selected : undefined}
      style={{ position: 'relative', borderRadius: radius, boxShadow: selected ? `0 0 0 ${num(read('SelectedCardBorderThickness')) ?? 2}px ${ring}` : undefined }}
      onClick={pick}
    >
    <Card
      style={style}
      orientation={word(read('CardLayoutDirection')) === 'Horizontal' ? 'horizontal' : 'vertical'}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
    >
      {!after && preview}
      {(title || subtitle || headerImage) && (
        <CardHeader
          style={{ flex: '0 0 78px', padding: '0 12px', alignItems: 'center', alignContent: 'center' }}
          image={headerImage ? <img src={headerImage} alt={textOf(read('HeaderImageAccessibleLabel'))} style={{ width: 36, height: 36, marginRight: 12 }} /> : undefined}
          header={<span style={{ color: cssColor(read('TitleColor')) ?? tokens.colorNeutralForeground1, fontSize: num(read('TitleSize')) ?? 16, fontWeight: 700, lineHeight: '22px' }}>{title}</span>}
          description={<span style={{ color: cssColor(read('SubtitleColor')) ?? tokens.colorNeutralForeground1, fontSize: num(read('SubtitleSize')) ?? 14, lineHeight: '20px' }}>{subtitle}</span>}
        />
      )}
      {description && <span style={{ color: cssColor(read('DescriptionColor')), fontSize: num(read('DescriptionSize')) ?? 12, padding: '0 12px' }}>{description}</span>}
      {after && preview}
    </Card>
    {pick && selector && <CardSelector selected={selected} multiple={multiple} />}
    </div>
  );
}

// Galerie de cartes Fluent (relevé) : padding 8, puis la grille qui défile en vertical (role=grid) ; autant de colonnes de
// MinCardWidth au moins que la largeur en tient, au plus MaxColumns (0 : sans limite), écart Gap en ligne et en colonne.
// Sans ligne, EmptyStateText en 14/400 #616161. Sélection (Selectable) : un clic choisit la carte (re-clic : gardée) ; en
// SelectMultiple, il la bascule, et la sélection simple faite avant est gardée. L'ensemble choisi part au moteur (pick).
// GroupBy (une valeur par carte, "" : sans groupe) : un groupe par valeur, dans l'ordre de première apparition, les cartes
// dans leur ordre ; chaque groupe ouvre une rangée par son en-tête, repliable au clic.
export function ModernCardGalleryView({ id, read, box, rowsOf, selectedOf }: ViewProps) {
  const { client } = useRuntime();
  const { view, inert } = interaction(read);
  const rows = rowsOf() ?? [];
  const groupOf = useRowTexts(id, rows, 'GroupBy');
  const [collapsed, setCollapsed] = useState<ReadonlySet<string>>(new Set());
  const picked = selectedOf() ?? [];
  const selectable = !inert && bool(read('Selectable')) !== false;
  const multiple = bool(read('SelectMultiple')) === true;
  const selector = bool(read('ShowSelector')) !== false;
  const pick = (row: string) => client.pick(id, !multiple ? [row] : picked.includes(row) ? picked.filter((r) => r !== row) : [...picked, row]);
  const gap = num(read('Gap')) ?? 16;
  const minCardWidth = num(read('MinCardWidth')) ?? 240;
  const maxColumns = num(read('MaxColumns')) ?? 0;
  if (rows.length === 0) {
    return (
      <div
        id={id}
        role="status"
        style={{ ...box, boxSizing: 'border-box', padding: 8, display: 'flex', alignItems: 'center', justifyContent: 'center', overflow: 'hidden', fontSize: 14, color: tokens.colorNeutralForeground3 }}
        {...nameProps(read)}
      >
        {textOf(read('EmptyStateText'))}
      </div>
    );
  }
  // Colonne au moins MinCardWidth, et au moins la part d'une ligne de MaxColumns cartes : la grille n'en place pas plus
  const column = maxColumns > 0 ? `max(${minCardWidth}px, (100% - ${(maxColumns - 1) * gap}px) / ${maxColumns})` : `${minCardWidth}px`;
  return (
    <div id={id} style={{ ...box, boxSizing: 'border-box', padding: 8 }} aria-disabled={view || undefined} {...nameProps(read)}>
      <div
        role="grid"
        aria-label={tr`Galerie de cartes`}
        aria-multiselectable={selectable && multiple ? true : undefined}
        style={{ height: '100%', overflowX: 'hidden', overflowY: 'auto', display: 'grid', gridTemplateColumns: `repeat(auto-fill, minmax(${column}, 1fr))`, gap, alignContent: 'start' }}
      >
        {groups(rows, groupOf).map(({ label, rows: members }) => (
          <Fragment key={label ?? ''}>
            {label !== null && (
              <CardGroupHeader
                label={label}
                count={members.length}
                expanded={!collapsed.has(label)}
                toggle={() => setCollapsed((s) => (s.has(label) ? new Set([...s].filter((l) => l !== label)) : new Set([...s, label])))}
              />
            )}
            {(label === null || !collapsed.has(label)) && members.map((row) => (
              <CardGalleryRow
                key={row}
                target={`${id}#${row}`}
                read={read}
                selection={{ selected: picked.includes(row), multiple, selector, pick: selectable ? () => pick(row) : undefined }}
              />
            ))}
          </Fragment>
        ))}
      </div>
    </div>
  );
}

// Lignes par valeur de GroupBy, dans l'ordre de première apparition ; aucune valeur : un seul bloc sans en-tête (label null)
function groups(rows: readonly string[], values: readonly string[]): { label: string | null; rows: string[] }[] {
  if (values.every((v) => v === '')) return [{ label: null, rows: [...rows] }];
  const byLabel = new Map<string, string[]>();
  rows.forEach((row, i) => {
    const label = values[i] ?? '';
    byLabel.set(label, [...(byLabel.get(label) ?? []), row]);
  });
  return [...byLabel].map(([label, members]) => ({ label, rows: members }));
}

// En-tête d'un groupe (relevé) : rangée de 32 sur toute la largeur, bouton aria-expanded — chevron à droite (20, 1em)
// qui pivote de 90° en 0,12 s une fois déplié, écart 4, libellé 16/600 #242424 (heading de niveau 2), compte « (n) »
// 16/400 #616161.
function CardGroupHeader({ label, count, expanded, toggle }: { label: string; count: number; expanded: boolean; toggle: () => void }) {
  return (
    <div role="row" style={{ gridColumn: '1 / -1', height: 32, display: 'flex', alignItems: 'center' }}>
      <div role="columnheader">
        <button
          type="button"
          aria-expanded={expanded}
          onClick={toggle}
          style={{ display: 'flex', alignItems: 'center', gap: 4, padding: 0, border: 'none', background: 'none', cursor: 'pointer', color: tokens.colorNeutralForeground1, fontFamily: 'inherit' }}
        >
          <ChevronRight20Regular style={{ fontSize: 16, transform: expanded ? 'rotate(90deg)' : undefined, transition: 'transform 0.12s' }} />
          <span role="heading" aria-level={2} style={{ fontSize: 16, fontWeight: 600 }}>{label}</span>
          <span style={{ fontSize: 16, color: tokens.colorNeutralForeground3 }}>({count})</span>
        </button>
      </div>
    </div>
  );
}
