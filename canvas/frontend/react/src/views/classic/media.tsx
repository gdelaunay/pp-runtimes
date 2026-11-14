import type { CSSProperties } from 'react';
import { classicFocus, focusRing, tabIndex } from '../../a11y';
import { boxStyle, cssColor, displayMode, isDisabled, paddingStyle, textStyle, tone, valignStyle, word } from '../../style';
import { textOf, type ViewProps } from '../view';

// `Lookup`, `Attachments` et `AddMedia` à l'état relevé (relevé Studio « posés seuls ») : sans fichier déposé ni ligne source.
// Le moteur ne porte pas leur logique (`Attachments`, `Media`, `Items` vides) : aucun dépôt de fichier n'est rendu.

/**
 * Liste de recherche (`Lookup`) : une liste déroulante à chevron, vide — son `Items` n'est pas initialisé et sa liste ouverte
 * affiche « 0 résultat » (relevé) ; elle n'ouvre rien ici. Studio ne la génère jamais (une colonne lookup donne un `Classic/ComboBox`).
 */
export function LookupView({ id, read, box }: ViewProps) {
  const disabled = isDisabled(read);
  const height = typeof box.height === 'number' ? box.height : 0;
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...paddingStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    display: 'flex',
    alignItems: 'center',
    boxSizing: 'border-box',
    cursor: disabled ? 'default' : 'pointer',
  };
  return (
    <div
      id={id}
      role="button"
      className={classicFocus}
      style={style}
      aria-haspopup="listbox"
      aria-expanded={false}
      aria-disabled={disabled || undefined}
      lang={word(read('ContentLanguage')) || undefined}
      aria-label={word(read('AccessibleLabel')) || undefined}
      title={textOf(read('Tooltip')) || undefined}
      tabIndex={disabled ? undefined : tabIndex(read)}
    >
      <span style={{ flex: 1 }} />
      <span aria-hidden="true" style={{ flex: 'none', alignSelf: 'stretch', width: height, display: 'flex', alignItems: 'center', justifyContent: 'center', background: tone(read, 'ChevronBackground', 'ChevronDisabledBackground') }}>
        <svg viewBox="0 0 12 12" width="12" height="12">
          <polygon points="1,3 11,3 6,9" fill={tone(read, 'ChevronFill', 'ChevronDisabledFill')} />
        </svg>
      </span>
    </div>
  );
}

/**
 * Pièces jointes, sans pièce : le texte `NoAttachmentsText` et le lien `AddAttachmentText` dessous (relevé : le lien reste en
 * dernière ligne). Les couleurs sont `NoAttachmentsColor` et `AddAttachmentColor`. Rien ne s'attache : le lien est inerte.
 */
export function AttachmentsView({ id, read, box }: ViewProps) {
  const inert = displayMode(read) !== 'Edit';
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    boxSizing: 'border-box',
    overflowY: 'auto',
  };
  return (
    <div id={id} className={classicFocus} style={style} title={textOf(read('Tooltip')) || undefined} tabIndex={tabIndex(read)} aria-label={word(read('AccessibleLabel')) || undefined} lang={word(read('ContentLanguage')) || undefined}>
      <div style={{ color: cssColor(read('NoAttachmentsColor')) }}>{textOf(read('NoAttachmentsText'))}</div>
      <div>
        <span style={{ color: cssColor(read('AddAttachmentColor')), textDecoration: 'underline', cursor: inert ? 'default' : 'pointer' }}>{textOf(read('AddAttachmentText'))}</span>
      </div>
    </div>
  );
}

/**
 * Ajout d'image, sans image : le cadre (`Fill`, bordure) et `Text` aligné par `Align` et `VerticalAlign` (relevé : « Appuyer ou
 * cliquer pour ajouter une image »). Rien ne se dépose, et `AddMedia` n'affiche pas l'image choisie (relevé).
 */
export function AddMediaView({ id, read, box }: ViewProps) {
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...paddingStyle(read),
    ...valignStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    display: 'flex',
    flexDirection: 'column',
    boxSizing: 'border-box',
    cursor: displayMode(read) === 'Edit' ? 'pointer' : 'default',
  };
  return (
    <div id={id} className={classicFocus} style={style} title={textOf(read('Tooltip')) || undefined} tabIndex={tabIndex(read)} aria-label={word(read('AccessibleLabel')) || undefined} lang={word(read('ContentLanguage')) || undefined}>
      {textOf(read('Text'))}
    </div>
  );
}
