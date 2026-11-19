import { useRef, useState, type CSSProperties, type DragEvent } from 'react';
import { Document24Regular, DocumentPdf24Regular, DocumentText24Regular, Image24Regular } from '@fluentui/react-icons';
import { classicHover, focusRing, tabIndex, visuallyHidden } from '../../a11y';
import { tr } from '../../i18n';
import { useRuntime } from '../../runtime';
import { boxStyle, cssColor, displayMode, hoverStyle, isDisabled, num, paddingStyle, textStyle, tone, valignStyle, word } from '../../style';
import { textOf, type ViewProps } from '../view';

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
      className={classicHover}
      style={{ ...style, ...hoverStyle(read, style) }}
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

// Pièce jointe publiée par le moteur (sortie `Attachments`) : son nom et son URI `appres://blobmanager/…`
interface Attachment {
  Name: string;
  Value: string;
}

const attachmentsOf = (value: unknown): Attachment[] =>
  Array.isArray(value) ? value.filter((a): a is Attachment => !!a && typeof a === 'object' && typeof (a as Attachment).Value === 'string') : [];

const ROW = 40;
// Rouge de la ligne d'erreur (relevé DOM : rgb(168, 0, 0))
const REFUSED = '#a80000';

// Icône d'une pièce selon son type (relevé : une icône par type, pdf, document, image) : icônes Fluent de 24, en retrait de 12
const IMAGE = /\.(png|jpe?g|gif|bmp|webp|svg|ico|tiff?)$/i;
const TEXT = /\.(docx?|txt|rtf|odt|md)$/i;
function FileIcon({ name }: { name: string }) {
  const Icon = /\.pdf$/i.test(name) ? DocumentPdf24Regular : IMAGE.test(name) ? Image24Regular : TEXT.test(name) ? DocumentText24Regular : Document24Regular;
  return <Icon aria-hidden="true" style={{ flex: 'none', width: 24, height: 24, marginLeft: 12 }} />;
}

/**
 * Pièces jointes (relevé DOM du player) : une ligne de 40 par fichier — bouton du nom (inactif tant que non enregistré) avec
 * l'icône 24 × 24 en retrait de 12, le nom (`title`) et « Non enregistré » en 13 px italique, puis le × de 40 × 40
 * (« Supprimer <nom> ») — sur `AddedItemFill` en `AddedItemColor`. Sans fichier, `NoAttachmentsText`. Dessous, à 6, la ligne
 * « Joindre un fichier » (trombone 24 × 24, `AddAttachmentText`) et son `<input type="file" multiple>` ; `MaxAttachments`
 * atteint : `MaxAttachmentsText` à la place. Un dépôt envoie la liste entière (`files`, puis `OnAddFile`) ; le × retire la pièce
 * sans confirmation (`OnRemoveFile`) et rend le focus à « Joindre un fichier ». Fichier plus lourd que `MaxAttachmentSize` (Mo) :
 * ligne rouge « Fichier trop volumineux. 10 Mo maximum », non comptée (relevé).
 */
export function AttachmentsView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const inert = displayMode(read) !== 'Edit';
  const items = attachmentsOf(read('Attachments'));
  const max = num(read('MaxAttachments')) ?? Infinity;
  const maxSize = (num(read('MaxAttachmentSize')) ?? Infinity) * 1024 * 1024;
  const add = useRef<HTMLInputElement>(null);
  // Fichiers refusés (trop lourds) : une ligne d'erreur chacun, hors `Attachments`
  const [refused, setRefused] = useState<string[]>([]);
  // Focus sur « Joindre un fichier » (relevé : fond bleu, contour pointillé blanc ; bordure du contrôle épaissie)
  const [focused, setFocused] = useState(false);
  // Fichiers glissés au-dessus du contrôle : « Déposez vos fichiers ici » ; annonce des fichiers joints (relevé)
  const [dragging, setDragging] = useState(false);
  const [announced, setAnnounced] = useState('');
  const style: CSSProperties = {
    ...box,
    ...boxStyle(read),
    ...textStyle(read),
    ...focusRing(read),
    color: tone(read, 'Color', 'DisabledColor'),
    boxSizing: 'border-box',
    overflowY: 'auto',
  };
  const send = (next: Attachment[]) => client.files(id, next.map((a) => ({ name: a.Name, value: a.Value })));
  const attach = async (files: FileList | null) => {
    const room = Math.max(0, max - items.length);
    const all = [...(files ?? [])];
    setRefused(all.filter((f) => f.size > maxSize).map((f) => f.name));
    const chosen = all.filter((f) => f.size <= maxSize).slice(0, room);
    if (chosen.length === 0) return;
    const added = await Promise.all(chosen.map(async (f) => ({ Name: f.name, Value: await client.upload(f) })));
    send([...items, ...added]);
    setAnnounced(added.map((a) => tr`${a.Name} attaché`).join('. '));
  };
  const drop = inert || items.length >= max ? {} : {
    onDragEnter: (e: DragEvent) => { e.preventDefault(); setDragging(true); },
    onDragOver: (e: DragEvent) => e.preventDefault(),
    onDragLeave: (e: DragEvent) => { if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setDragging(false); },
    onDrop: (e: DragEvent) => { e.preventDefault(); setDragging(false); void attach(e.dataTransfer.files); },
  };
  const plain: CSSProperties = { border: 0, background: 'transparent', color: 'inherit', font: 'inherit', padding: 0, margin: 0 };
  const full = items.length >= max;
  return (
    // L'anneau de focus du contrôle suit aussi le focus de ses boutons (bordure épaissie, relevé)
    <div id={id} className="pp-classic-within pp-hover" style={{ ...style, ...hoverStyle(read, style) }} title={textOf(read('Tooltip')) || undefined} tabIndex={tabIndex(read)} aria-label={word(read('AccessibleLabel')) || undefined} lang={word(read('ContentLanguage')) || undefined} {...drop}>
      <span aria-live="assertive" aria-atomic="true" style={visuallyHidden}>{announced}</span>
      {dragging && (
        <div style={{ position: 'absolute', inset: 0, zIndex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', background: 'rgba(255, 255, 255, 0.9)', pointerEvents: 'none' }}>
          <p>{tr`Déposez vos fichiers ici`}</p>
        </div>
      )}
      {items.length === 0 ? (
        <div style={{ color: cssColor(read('NoAttachmentsColor')) }}>{textOf(read('NoAttachmentsText'))}</div>
      ) : (
        <ul style={{ listStyle: 'none', margin: 0, padding: 0 }}>
          {items.map((a) => (
            <li key={a.Value} style={{ display: 'flex', height: ROW, background: cssColor(read('AddedItemFill')), color: cssColor(read('AddedItemColor')) }}>
              <button type="button" disabled style={{ ...plain, flex: 1, minWidth: 0, height: ROW, display: 'flex', alignItems: 'center' }}>
                <FileIcon name={a.Name} />
                <span title={a.Name} style={{ paddingLeft: 12, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{a.Name}</span>
                <span style={{ paddingLeft: 12, fontSize: 13, fontStyle: 'italic', whiteSpace: 'nowrap' }}>{tr`Non enregistré`}</span>
              </button>
              <button
                type="button"
                aria-label={tr`Supprimer ${a.Name}`}
                title={tr`Supprimer ${a.Name}`}
                disabled={inert}
                style={{ ...plain, flex: 'none', width: ROW, height: ROW, padding: '0 12px', cursor: inert ? 'default' : 'pointer' }}
                onClick={() => {
                  send(items.filter((other) => other !== a));
                  add.current?.focus();
                }}
              >
                <svg viewBox="0 0 12 12" width="16" height="16" aria-hidden="true">
                  <polygon points="1,2 2,1 6,5 10,1 11,2 7,6 11,10 10,11 6,7 2,11 1,10 5,6" fill="currentColor" />
                </svg>
              </button>
            </li>
          ))}
        </ul>
      )}
      {refused.map((name) => (
        <div key={name} title={name} style={{ height: ROW, display: 'flex', alignItems: 'center', paddingLeft: 12, color: REFUSED }}>
          {tr`Fichier trop volumineux. ${num(read('MaxAttachmentSize'))} Mo maximum`}
        </div>
      ))}
      {full ? (
        <div style={{ marginTop: 6, color: cssColor(read('MaxAttachmentsColor')) }}>{textOf(read('MaxAttachmentsText'))}</div>
      ) : (
        <label
          style={{
            position: 'relative', marginTop: 6, height: ROW, display: 'flex', alignItems: 'center', cursor: inert ? 'default' : 'pointer',
            color: cssColor(read(focused ? 'ItemColor' : 'AddAttachmentColor')),
            ...(focused ? { background: cssColor(read('ItemFill')), outline: `1px dotted ${cssColor(read('ItemColor')) ?? 'currentColor'}`, outlineOffset: -2 } : {}),
          }}
        >
          <svg viewBox="0 0 24 24" width="24" height="24" aria-hidden="true" style={{ flex: 'none' }}>
            <path d="M16.5 6.5v10a4.5 4.5 0 0 1-9 0V5a3 3 0 0 1 6 0v10.5a1.5 1.5 0 0 1-3 0V6.5" fill="none" stroke="currentColor" strokeWidth="1.5" />
          </svg>
          <span>{textOf(read('AddAttachmentText'))}</span>
          <input
            ref={add}
            type="file"
            multiple
            aria-label={textOf(read('AddAttachmentText'))}
            disabled={inert}
            style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'inherit' }}
            onFocus={() => setFocused(true)}
            onBlur={() => setFocused(false)}
            onChange={(e) => {
              void attach(e.target.files);
              e.target.value = '';
            }}
          />
        </label>
      )}
    </div>
  );
}

/**
 * Ajout d'image : le cadre (`Fill`, bordure) et `Text` aligné par `Align` et `VerticalAlign` (« Appuyer ou cliquer pour ajouter
 * une image ») ; un clic ouvre le choix d'une image, déposée chez l'hôte puis envoyée au moteur (`files` : `Media`, `FileName`,
 * `OnChange`). Avec une image, le contrôle l'affiche et le texte devient `ChangePictureText` (relevé) ; ajustement de l'image
 * supposé (contenue, centrée).
 */
export function AddMediaView({ id, read, box }: ViewProps) {
  const { client } = useRuntime();
  const inert = displayMode(read) !== 'Edit';
  const media = textOf(read('Media'));
  const src = media ? client.blobUrl(media) : undefined;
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
    cursor: inert ? 'default' : 'pointer',
    position: 'absolute',
    ...(src ? { backgroundImage: `url("${src}")`, backgroundSize: 'contain', backgroundPosition: 'center', backgroundRepeat: 'no-repeat' } : {}),
  };
  const pick = async (file: File | undefined) => {
    if (!file) return;
    client.files(id, [{ name: file.name, value: await client.upload(file) }]);
  };
  return (
    <label id={id} className={classicHover} style={{ ...style, ...hoverStyle(read, style) }} title={textOf(read('Tooltip')) || undefined} tabIndex={tabIndex(read)} aria-label={word(read('AccessibleLabel')) || undefined} lang={word(read('ContentLanguage')) || undefined}>
      {textOf(read(media ? 'ChangePictureText' : 'Text'))}
      <input
        type="file"
        accept="image/*"
        tabIndex={-1}
        disabled={inert}
        style={{ display: 'none' }}
        onChange={(e) => {
          void pick(e.target.files?.[0]);
          e.target.value = '';
        }}
      />
    </label>
  );
}
