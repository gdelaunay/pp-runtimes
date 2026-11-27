import type { CSSProperties } from 'react';
import { Link } from '@fluentui/react-components';
import { Attach12Regular, Attach24Regular } from '@fluentui/react-icons/svg/attach';
import { Document32Regular } from '@fluentui/react-icons/svg/document';
import { interaction, nameProps } from '../a11y';
import { tr } from '../i18n';
import { bool, cssColor, num, word } from '../style';
import { SHADOWS } from './modern';
import { textOf, type ViewProps } from './view';

const radius = (read: ViewProps['read']) =>
  `${num(read('RadiusTopLeft')) ?? 12}px ${num(read('RadiusTopRight')) ?? 12}px ${num(read('RadiusBottomRight')) ?? 12}px ${num(read('RadiusBottomLeft')) ?? 12}px`;

const padding = (read: ViewProps['read']) =>
  `${num(read('PaddingTop')) ?? 8}px ${num(read('PaddingRight')) ?? 8}px ${num(read('PaddingBottom')) ?? 8}px ${num(read('PaddingLeft')) ?? 8}px`;

/**
 * Pièces jointes modernes, à vide (relevé du player, rapport 1 §6) : carte `Fill` (blanc), rayon 12, padding 8, ombre
 * `DropShadow` (relevé : Regular, le défaut, est shadow8) ; zone de dépôt (bouton en pointillés `#D1D1D1` sur `#FAFAFA`, pastille au trombone, `DropZoneText` et
 * « Max `MaxAttachmentSize` Mo par fichier ») ; état vide (icône document et `NoAttachmentsText` en `#707070`) ; pied
 * `ShowFooter` (« 0 pièces jointes », lien « Joindre un fichier »). Le dépôt et le choix de fichiers ne sont pas rendus :
 * comportement non relevé (zone et lien inertes) ; `Items`, `AcceptedFileTypes`, `MaxAttachments`, `DropZoneVisibility`
 * de même. Disabled et View supposés : zone et lien désactivés.
 */
export function ModernAttachmentsView({ id, read, box }: ViewProps) {
  const { inert } = interaction(read);
  const thickness = num(read('BorderThickness')) ?? 0;
  const font = textOf(read('Font')) || undefined;
  const style: CSSProperties = {
    ...box, boxSizing: 'border-box', display: 'flex', flexDirection: 'column', overflow: 'hidden', fontFamily: font,
    padding: padding(read), borderRadius: radius(read), background: cssColor(read('Fill')) ?? '#fff',
    boxShadow: SHADOWS[word(read('DropShadow')) ?? 'Regular'] ?? SHADOWS.Regular,
    border: thickness > 0 ? `${thickness}px ${(word(read('BorderStyle')) || 'Solid').toLowerCase()} ${cssColor(read('BorderColor')) ?? '#d1d1d1'}` : undefined,
  };
  const zone: CSSProperties = {
    flex: 'none', display: 'flex', flexDirection: 'column', alignItems: 'center', padding: 12, marginBottom: 8, boxSizing: 'border-box',
    background: '#FAFAFA', border: '2px dashed #D1D1D1', borderRadius: 4, fontFamily: 'inherit', cursor: inert ? 'default' : 'pointer',
  };
  return (
    <div id={id} style={style} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)}>
      <button type="button" disabled={inert} style={zone}>
        <span style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', width: 34, height: 34, marginBottom: 3, borderRadius: '50%', background: '#F0F0F0', color: '#0F6CBD' }}>
          <Attach24Regular />
        </span>
        <span style={{ fontSize: 14, fontWeight: 400, lineHeight: '20px', color: '#242424' }}>{textOf(read('DropZoneText'))}</span>
        <span style={{ marginTop: 2, fontSize: 12, fontWeight: 400, lineHeight: '16px', color: '#616161' }}>{tr`Max ${num(read('MaxAttachmentSize')) ?? 10} Mo par fichier`}</span>
      </button>
      <div style={{ flex: 1, minHeight: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 4, padding: 16, color: '#707070' }}>
        <Document32Regular />
        <span style={{ fontSize: 14, fontWeight: 400, lineHeight: '20px' }}>{textOf(read('NoAttachmentsText'))}</span>
      </div>
      {bool(read('ShowFooter')) !== false && (
        <div style={{ flex: 'none', display: 'flex', alignItems: 'center', justifyContent: 'space-between', paddingTop: 8, borderTop: '1px solid #E0E0E0', fontSize: 12, lineHeight: '16px' }}>
          <span style={{ fontWeight: 400, color: '#242424' }}>{tr`${0} pièces jointes`}</span>
          <Link as="button" disabled={inert} style={{ display: 'inline-flex', alignItems: 'center', gap: 2, fontSize: 12, fontWeight: 600, lineHeight: '16px', color: '#0F6CBD' }}>
            <Attach12Regular />
            {tr`Joindre un fichier`}
          </Link>
        </div>
      )}
    </div>
  );
}
