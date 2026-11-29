import { useRef, useState, type CSSProperties, type DragEvent } from 'react';
import { Link } from '@fluentui/react-components';
import { Attach12Regular, Attach24Regular } from '@fluentui/react-icons/svg/attach';
import { Document20Regular } from '@fluentui/react-icons/svg/document';
import { DocumentPdf20Regular } from '@fluentui/react-icons/svg/document-pdf';
import { DocumentText20Regular } from '@fluentui/react-icons/svg/document-text';
import { Image20Regular } from '@fluentui/react-icons/svg/image';
import { Dismiss12Regular } from '@fluentui/react-icons/svg/dismiss';
import { interaction, nameProps } from '../a11y';
import { locale, tr } from '../i18n';
import { useRuntime } from '../runtime';
import { bool, cssColor, num, word } from '../style';
import { SHADOWS } from './modern';
import { textOf, type ViewProps } from './view';

const radius = (read: ViewProps['read']) =>
  `${num(read('RadiusTopLeft')) ?? 12}px ${num(read('RadiusTopRight')) ?? 12}px ${num(read('RadiusBottomRight')) ?? 12}px ${num(read('RadiusBottomLeft')) ?? 12}px`;

const padding = (read: ViewProps['read']) =>
  `${num(read('PaddingTop')) ?? 8}px ${num(read('PaddingRight')) ?? 8}px ${num(read('PaddingBottom')) ?? 8}px ${num(read('PaddingLeft')) ?? 8}px`;

// Texte de l'état d'une pièce : jamais enregistrée (aucune pièce vue au player ne l'était)
const UNSAVED = () => tr`Non enregistré`;

// Taille en octets, comme au player pour ce qui est relevé (« 1 B », « 70 B ») ; bornes testées dans render.test.tsx
export function sizeText(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  const units = [tr`Ko`, tr`Mo`, tr`Go`];
  const n = Math.min(units.length - 1, Math.floor(Math.log(bytes) / Math.log(1024)) - 1);
  return `${(bytes / 1024 ** (n + 1)).toLocaleString(locale(), { maximumFractionDigits: 1 })} ${units[n]}`;
}

// Icône de la pièce selon l'extension, 18 px au bleu du player ; type inconnu (« Fichier inconnu ») : document générique
const IMAGE = /\.(png|jpe?g|gif|bmp|webp|svg|ico|tiff?)$/i;
const TEXT = /\.(docx?|txt|rtf|odt|md)$/i;
function PieceIcon({ name }: { name: string | undefined }) {
  const Icon = name && /\.pdf$/i.test(name) ? DocumentPdf20Regular : name && IMAGE.test(name) ? Image20Regular : name && TEXT.test(name) ? DocumentText20Regular : Document20Regular;
  return <Icon aria-hidden="true" style={{ flex: 'none', width: 18, height: 18, color: '#0F6CBD' }} />;
}

// Nom en deux morceaux, base puis extension (relevé : « a » + « .txt ») ; sans extension, un seul morceau
function splitName(name: string): [string, string] {
  const dot = name.lastIndexOf('.');
  return dot > 0 ? [name.slice(0, dot), name.slice(dot)] : [name, ''];
}

type Piece = { value: string; name?: string; size?: number };

/**
 * Pièces jointes modernes (relevé du player) : carte `Fill` (blanc), rayon 12, padding 8, ombre `DropShadow` ; zone de
 * dépôt (bouton en pointillés) ou à la place, sur un fichier glissé, une superposition blanche (`DropZoneVisibility.Hover`) ;
 * une ligne de 52 par pièce (icône selon l'extension, nom en bouton, taille et état, bouton « Supprimer », 24) ; ligne
 * d'erreur en tête de liste quand le maximum est atteint ; pied `ShowFooter` (compte et lien « Joindre un fichier »).
 *
 * Le contrôle affiche le nom et la taille des fichiers déposés depuis cette page : `Attachments` ne les publie pas
 * (`Name` vide, relevé : `{"Value":"appres://blobmanager/…"}`) ; une pièce venue d'`Items` s'affiche « Fichier inconnu »,
 * 0 B, comme au player. `AcceptedFileTypes` ne filtre pas (relevé : un PDF accepté), ni la taille des fichiers.
 */
export function ModernAttachmentsView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const { disabled, inert } = interaction(read);
  const published = read('Attachments');
  const rows = Array.isArray(published) ? (published as { Name?: string; Value?: unknown }[]).filter((r) => !!r && typeof r.Value === 'string') : [];
  // Nom et taille des fichiers déposés ici, par URI (le moteur ne les garde pas) ; perdus au rechargement
  const [meta, setMeta] = useState<Record<string, { name: string; size: number }>>({});
  const pieces: Piece[] = rows.map((r) => ({ value: r.Value as string, ...meta[r.Value as string] }));
  const [error, setError] = useState<{ name: string; message: string } | null>(null);
  const [announced, setAnnounced] = useState('');
  const [dragging, setDragging] = useState(false);
  const [hover, setHover] = useState(false);
  const input = useRef<HTMLInputElement>(null);

  const max = num(read('MaxAttachments')) ?? 10;
  const full = pieces.length >= max;
  const zone = word(read('DropZoneVisibility')) ?? 'Auto';
  const editable = !inert && !disabled;
  const dropped = editable && !full;

  const style: CSSProperties = {
    ...box, boxSizing: 'border-box', position: 'relative', display: 'flex', flexDirection: 'column', overflow: 'hidden', fontFamily: textOf(read('Font')) || undefined,
    padding: padding(read), borderRadius: radius(read), background: cssColor(read('Fill')) ?? '#fff',
    boxShadow: SHADOWS[word(read('DropShadow')) ?? 'Regular'] ?? SHADOWS.Regular,
    border: (num(read('BorderThickness')) ?? 0) > 0
      ? `${num(read('BorderThickness'))}px ${(word(read('BorderStyle')) || 'Solid').toLowerCase()} ${cssColor(read('BorderColor')) ?? '#d1d1d1'}`
      : undefined,
  };

  const send = (next: Piece[]) => client.files(id, next.map((p) => ({ name: '', value: p.value })));

  const add = async (files: FileList | null) => {
    const all = [...(files ?? [])];
    if (all.length === 0) return;
    const message = tr`Le nombre maximal de pièces jointes a été atteint.`;
    const room = Math.max(0, max - pieces.length);
    const accepted = all.slice(0, room);
    const refused = all[accepted.length];
    if (refused) {
      setError({ name: refused.name, message });
      setAnnounced(tr`Échec du chargement pour ${refused.name} : ${message}`);
    }
    if (accepted.length === 0) return;
    const added = await Promise.all(accepted.map(async (f) => ({ value: await client.upload(f), name: f.name, size: f.size })));
    setMeta((m) => ({ ...m, ...Object.fromEntries(added.map((a) => [a.value, { name: a.name, size: a.size }])) }));
    send([...pieces, ...added]);
    setError(null);
    setAnnounced(added.map((a) => tr`${a.name} téléversé`).join('. '));
  };

  const drop = dropped ? {
    onDragEnter: (e: DragEvent) => { e.preventDefault(); setDragging(true); },
    onDragOver: (e: DragEvent) => e.preventDefault(),
    onDragLeave: (e: DragEvent) => { if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setDragging(false); },
    onDrop: (e: DragEvent) => { e.preventDefault(); setDragging(false); void add(e.dataTransfer.files); },
  } : {};

  const zoneStyle: CSSProperties = {
    flex: 'none', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 0, padding: 12, marginBottom: 8, boxSizing: 'border-box',
    background: hover && dropped ? '#F0F0F0' : '#FAFAFA', border: `2px dashed ${hover && dropped ? '#0F6CBD' : '#D1D1D1'}`, borderRadius: 4, fontFamily: 'inherit',
    cursor: full || !editable ? 'default' : 'pointer', transition: 'background-color 0.2s, border-color 0.2s, transform 0.2s, box-shadow 0.2s',
    opacity: full ? 0.5 : 1, ...(dragging && dropped ? { transform: 'scale(1.01)', boxShadow: '0 0 0 2px #B4D6FA' } : {}),
  };
  const dropZone = (
    <button
      type="button"
      disabled={!dropped}
      onClick={() => input.current?.click()}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      style={zoneStyle}
    >
      <span style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', width: 34, height: 34, marginBottom: 4, borderRadius: '50%', background: '#F0F0F0', color: '#0F6CBD' }}>
        <Attach24Regular />
      </span>
      <span style={{ fontSize: 14, fontWeight: 400, lineHeight: '20px', color: '#242424' }}>
        {full ? tr`Nombre maximal de pièces jointes atteint` : textOf(read('DropZoneText'))}
      </span>
      <span style={{ marginTop: 2, fontSize: 12, fontWeight: 400, lineHeight: '16px', color: '#616161' }}>
        {full ? tr`Max ${max} fichiers` : tr`Max ${num(read('MaxAttachmentSize')) ?? 10} Mo par fichier`}
      </span>
    </button>
  );
  // Superposition du glisser (relevé, DropZoneVisibility.Hover) : toute la carte, blanche, la zone de dépôt dedans
  const overlay = dragging && dropped && zone === 'Hover' && (
    <div style={{ position: 'absolute', inset: 0, boxSizing: 'border-box', padding: 8, background: '#fff', borderRadius: 12, boxShadow: SHADOWS.Regular, display: 'flex' }}>
      <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center', background: '#FAFAFA', border: '2px dashed #D1D1D1', borderRadius: 4 }}>
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
          <span style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', width: 34, height: 34, marginBottom: 4, borderRadius: '50%', background: '#F0F0F0', color: '#0F6CBD' }}>
            <Attach24Regular />
          </span>
          <span style={{ fontSize: 14, lineHeight: '20px', color: '#242424' }}>{textOf(read('DropZoneText'))}</span>
          <span style={{ marginTop: 2, fontSize: 12, lineHeight: '16px', color: '#616161' }}>{tr`Max ${num(read('MaxAttachmentSize')) ?? 10} Mo par fichier`}</span>
        </div>
      </div>
    </div>
  );

  const pieces_ = (
    <div role="list" style={{ flex: 1, minHeight: 0, overflowY: 'auto' }}>
      {error && (
        <div role="listitem" style={{ display: 'flex', alignItems: 'center', gap: 8, height: 52, padding: '0 4px', background: '#FDF6F6' }}>
          <span style={{ flex: 'none', width: 18, height: 18, display: 'flex', color: '#B10E1C' }}><PieceIcon name={error.name} /></span>
          <div style={{ flex: 1, minWidth: 0 }}>
            <div style={{ display: 'flex', fontSize: 14, color: '#242424' }}>
              {splitName(error.name).map((part) => <span key={part}>{part}</span>)}
            </div>
            <div style={{ fontSize: 12, lineHeight: '16px', color: '#616161' }}>{error.message}</div>
          </div>
          {editable && (
            <button
              type="button"
              aria-label={tr`Ignorer l’erreur pour ${error.name}`}
              onClick={() => setError(null)}
              style={{ flex: 'none', width: 24, height: 24, display: 'flex', alignItems: 'center', justifyContent: 'center', border: 'none', background: 'transparent', cursor: 'pointer', color: '#242424' }}
            >
              <Dismiss12Regular />
            </button>
          )}
        </div>
      )}
      {pieces.map((piece) => {
        const name = piece.name ?? tr`Fichier inconnu`;
        const state = UNSAVED();
        const label = tr`${name}, ${sizeText(piece.size ?? 0)}, ${state}`;
        const open = () => client.select(id);
        return (
          <div key={piece.value} role="listitem" style={{ display: 'flex', alignItems: 'center', gap: 8, height: 52, padding: '0 4px' }}>
            <PieceIcon name={piece.name} />
            <div style={{ flex: 1, minWidth: 0, display: 'flex', flexDirection: 'column', alignItems: 'flex-start' }}>
              {disabled ? (
                <span style={{ fontSize: 14, color: '#242424', cursor: 'default' }}>{name}</span>
              ) : (
                <button
                  type="button"
                  title={piece.name}
                  aria-label={label}
                  onClick={open}
                  style={{ display: 'flex', padding: 0, border: 'none', background: 'transparent', cursor: 'pointer', fontFamily: 'inherit', fontSize: 14, color: '#242424' }}
                >
                  {splitName(name).map((part) => <span key={part}>{part}</span>)}
                </button>
              )}
              <span style={{ fontSize: 12, lineHeight: '16px', color: '#616161' }}>{piece.name ? `${sizeText(piece.size ?? 0)} - ${state}` : state}</span>
            </div>
            {editable && (
              <button
                type="button"
                aria-label={tr`Supprimer ${name}`}
                onClick={() => send(pieces.filter((p) => p.value !== piece.value))}
                style={{ flex: 'none', width: 24, height: 24, display: 'flex', alignItems: 'center', justifyContent: 'center', border: 'none', background: 'transparent', cursor: 'pointer', color: '#242424' }}
              >
                <Dismiss12Regular />
              </button>
            )}
          </div>
        );
      })}
    </div>
  );

  return (
    <div id={id} style={style} title={textOf(read('Tooltip')) || undefined} {...nameProps(read)} {...drop}>
      <span role="status" aria-live="polite" style={{ position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)' }}>{announced}</span>
      <input
        ref={input}
        type="file"
        multiple
        accept=""
        tabIndex={-1}
        style={{ display: 'none' }}
        onChange={(e) => { void add(e.target.files); e.target.value = ''; }}
      />
      {pieces.length === 0 && (
        <div style={{ flex: 1, minHeight: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 4, padding: 16, color: '#707070' }}>
          <Document20Regular aria-hidden="true" style={{ fontSize: 32, width: 32, height: 32 }} />
          <span style={{ fontSize: 14, fontWeight: 400, lineHeight: '20px' }}>{textOf(read('NoAttachmentsText'))}</span>
        </div>
      )}
      {!inert && zone !== 'Hidden' && zone !== 'Hover' && dropZone}
      {pieces.length > 0 && pieces_}
      {overlay}
      {bool(read('ShowFooter')) !== false && (
        <div style={{ flex: 'none', display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8, paddingTop: 8, borderTop: '1px solid #E0E0E0', fontSize: 12, lineHeight: '16px' }}>
          <span style={{ fontWeight: 400, color: '#242424' }}>
            {pieces.length === 1 ? tr`1 pièce jointe` : tr`${pieces.length} pièces jointes`} - {pieces.length === 1 ? tr`1 non enregistré` : tr`${pieces.length} non enregistrés`}
          </span>
          {!inert && (
            <Link
              as="button"
              disabled={inert || full}
              aria-disabled={full || undefined}
              onClick={() => input.current?.click()}
              style={{ display: 'inline-flex', alignItems: 'center', gap: 2, fontSize: 12, fontWeight: 600, lineHeight: '16px', color: full ? 'rgb(189, 189, 189)' : '#0F6CBD' }}
            >
              <Attach12Regular />
              {tr`Joindre un fichier`}
            </Link>
          )}
        </div>
      )}
    </div>
  );
}
