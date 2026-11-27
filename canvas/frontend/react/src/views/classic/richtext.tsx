import { useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import { ChevronUp20Regular } from '@fluentui/react-icons/svg/chevron-up';
import { Highlight20Regular } from '@fluentui/react-icons/svg/highlight';
import { Link20Regular } from '@fluentui/react-icons/svg/link';
import { LinkDismiss20Regular } from '@fluentui/react-icons/svg/link-dismiss';
import { MoreHorizontal20Regular } from '@fluentui/react-icons/svg/more-horizontal';
import { TextAlignCenter20Regular } from '@fluentui/react-icons/svg/text-align-center';
import { TextAlignJustify20Regular } from '@fluentui/react-icons/svg/text-align-justify';
import { TextAlignLeft20Regular } from '@fluentui/react-icons/svg/text-align-left';
import { TextAlignRight20Regular } from '@fluentui/react-icons/svg/text-align-right';
import { TextBold20Regular } from '@fluentui/react-icons/svg/text-bold';
import { TextBulletListLtr20Regular } from '@fluentui/react-icons/svg/text-bullet-list-ltr';
import { TextClearFormatting20Regular } from '@fluentui/react-icons/svg/text-clear-formatting';
import { TextColor20Regular } from '@fluentui/react-icons/svg/text-color';
import { TextFontSize20Regular } from '@fluentui/react-icons/svg/text-font-size';
import { TextIndentDecreaseLtr20Regular } from '@fluentui/react-icons/svg/text-indent-decrease-ltr';
import { TextIndentIncreaseLtr20Regular } from '@fluentui/react-icons/svg/text-indent-increase-ltr';
import { TextItalic20Regular } from '@fluentui/react-icons/svg/text-italic';
import { TextNumberListLtr20Regular } from '@fluentui/react-icons/svg/text-number-list-ltr';
import { TextStrikethrough20Regular } from '@fluentui/react-icons/svg/text-strikethrough';
import { TextSubscript20Regular } from '@fluentui/react-icons/svg/text-subscript';
import { TextSuperscript20Regular } from '@fluentui/react-icons/svg/text-superscript';
import { TextUnderline20Regular } from '@fluentui/react-icons/svg/text-underline';
import { nameProps } from '../../a11y';
import { useField } from '../../field';
import { sanitizeHtml } from '../../html';
import { tr } from '../../i18n';
import { bool, cssColor, displayMode, num } from '../../style';
import { textOf, type ViewProps } from '../view';

// Formats de paragraphe (liste « Format de paragraphe ») : balise du bloc
const FORMATS: [string, () => string][] = [
  ['p', () => tr`Normal`], ['h1', () => tr`Titre 1`], ['h2', () => tr`Titre 2`], ['h3', () => tr`Titre 3`],
  ['h4', () => tr`Titre 4`], ['h5', () => tr`Titre 5`], ['h6', () => tr`Titre 6`], ['pre', () => tr`Formaté`],
];
// Tailles de police proposées (px)
const SIZES = [8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72];

// Balises de bloc : le reste, au premier niveau, va dans un paragraphe
const BLOCKS = new Set(['P', 'H1', 'H2', 'H3', 'H4', 'H5', 'H6', 'PRE', 'UL', 'OL', 'DIV', 'BLOCKQUOTE', 'TABLE', 'HR']);

// HTML de la zone d'édition → `HtmlText` : nettoyé, balises du navigateur ramenées à celles de CKEditor (relevé :
// « <p><strong>test</strong></p> »), `<font size>` de la taille de police en `span` stylé
export function editorHtml(root: HTMLElement): string {
  const copy = root.cloneNode(true) as HTMLElement;
  const rename = (from: string, to: string) => copy.querySelectorAll(from).forEach((el) => {
    const next = document.createElement(to);
    next.innerHTML = el.innerHTML;
    for (const a of el.attributes) if (a.name !== 'size') next.setAttribute(a.name, a.value);
    el.replaceWith(next);
  });
  rename('b', 'strong');
  rename('i', 'em');
  rename('strike', 's');
  copy.querySelectorAll('br:only-child').forEach((br) => { if (br.parentElement?.textContent === '') br.remove(); });
  paragraphs(copy);
  const html = sanitizeHtml(copy.innerHTML);
  return html === '<p></p>' || html === '<br>' ? '' : html;
}

// Texte hors bloc, au premier niveau, rangé dans un paragraphe, comme CKEditor (affichage et `HtmlText`)
function paragraphs(root: HTMLElement) {
  let paragraph: HTMLElement | null = null;
  for (const node of [...root.childNodes]) {
    if (node instanceof HTMLElement && BLOCKS.has(node.tagName)) { paragraph = null; continue; }
    if (!paragraph) {
      if (node.textContent === '' && !(node instanceof HTMLElement)) continue;
      paragraph = document.createElement('p');
      node.before(paragraph);
    }
    paragraph.append(node);
  }
}

// Une ligne hors bloc au premier niveau (frappe dans une zone vide) ?
const loose = (root: HTMLElement) =>
  [...root.childNodes].some((n) => !(n instanceof HTMLElement && BLOCKS.has(n.tagName)) && n.textContent !== '');

type Command = { icon: ReactNode; label: () => string; run: (exec: (cmd: string, value?: string) => void) => void; state?: string };

const BASIC: Command[][] = [
  [
    { icon: <TextBold20Regular />, label: () => tr`Gras (Ctrl+B)`, run: (x) => x('bold'), state: 'bold' },
    { icon: <TextItalic20Regular />, label: () => tr`Italique (Ctrl+I)`, run: (x) => x('italic'), state: 'italic' },
    { icon: <TextUnderline20Regular />, label: () => tr`Souligné (Ctrl+U)`, run: (x) => x('underline'), state: 'underline' },
  ],
  [
    { icon: <Link20Regular />, label: () => tr`Lien (Ctrl+K)`, run: link },
    { icon: <LinkDismiss20Regular />, label: () => tr`Supprimer le lien`, run: (x) => x('unlink') },
  ],
  [{ icon: <TextClearFormatting20Regular />, label: () => tr`Supprimer la mise en forme`, run: (x) => x('removeFormat') }],
  [
    { icon: <TextBulletListLtr20Regular />, label: () => tr`Insérer/Supprimer une liste à puces`, run: (x) => x('insertUnorderedList'), state: 'insertUnorderedList' },
    { icon: <TextNumberListLtr20Regular />, label: () => tr`Insérer/Supprimer une liste numérotée`, run: (x) => x('insertOrderedList'), state: 'insertOrderedList' },
  ],
];

const MORE: Command[][] = [
  [
    { icon: <TextStrikethrough20Regular />, label: () => tr`Barré`, run: (x) => x('strikeThrough'), state: 'strikeThrough' },
    { icon: <TextSuperscript20Regular />, label: () => tr`Exposant`, run: (x) => x('superscript'), state: 'superscript' },
    { icon: <TextSubscript20Regular />, label: () => tr`Indice`, run: (x) => x('subscript'), state: 'subscript' },
  ],
  [
    { icon: <TextAlignLeft20Regular />, label: () => tr`Aligner à gauche`, run: (x) => x('justifyLeft'), state: 'justifyLeft' },
    { icon: <TextAlignCenter20Regular />, label: () => tr`Centrer`, run: (x) => x('justifyCenter'), state: 'justifyCenter' },
    { icon: <TextAlignRight20Regular />, label: () => tr`Aligner à droite`, run: (x) => x('justifyRight'), state: 'justifyRight' },
    { icon: <TextAlignJustify20Regular />, label: () => tr`Justifier`, run: (x) => x('justifyFull'), state: 'justifyFull' },
  ],
  [
    { icon: <TextIndentIncreaseLtr20Regular />, label: () => tr`Augmenter le retrait`, run: (x) => x('indent') },
    { icon: <TextIndentDecreaseLtr20Regular />, label: () => tr`Diminuer le retrait`, run: (x) => x('outdent') },
  ],
];

// Lien : l'URL demandée par une invite (CKEditor ouvre une boîte de dialogue)
function link(exec: (cmd: string, value?: string) => void) {
  const url = window.prompt(tr`URL du lien`, 'https://');
  if (url && url !== 'https://') exec('createLink', url);
}

// Commandes dont la barre montre l'état
const STATES = [...BASIC, ...MORE].flat().flatMap((c) => (c.state ? [c.state] : []));

const button = (disabled: boolean, active: boolean): CSSProperties => ({
  display: 'flex', alignItems: 'center', justifyContent: 'center', width: 32, height: 36, padding: 0, border: 'none', borderRadius: 4,
  background: active ? 'rgb(225, 223, 221)' : 'transparent', color: 'rgb(51, 51, 51)', cursor: disabled ? 'default' : 'pointer',
  opacity: disabled ? 0.3 : 1, flex: 'none',
});
const separator: CSSProperties = { width: 1, height: 20, margin: '0 4px', background: 'rgb(209, 209, 209)', flex: 'none' };
const select: CSSProperties = { height: 28, border: '1px solid rgb(209, 209, 209)', borderRadius: 4, background: '#fff', color: 'rgb(51, 51, 51)', fontFamily: 'inherit', fontSize: 13 };

/**
 * Éditeur de texte enrichi (relevé du player ; éditeur maison à la place de CKEditor 4, icônes Fluent) : cadre
 * 2 px `BorderColor`, padding 2, fond blanc ; barre de 41 (fond rgb(248, 248, 248), bordure basse 5 px rgb(209, 209, 209)),
 * compacte : Format ‖ Gras, Italique, Souligné ‖ Lien, Supprimer le lien ‖ Supprimer la mise en forme ‖ listes ‖ « ⋯ », qui
 * déroule Barré, Exposant, Indice, couleurs, taille, alignements, retraits ; boutons 32 × 36. Zone d'édition : police
 * `sans-serif, Arial, Verdana, "Trebuchet MS"`, 14,67 px, rgb(51, 51, 51), interligne 1,6, padding 1 20, paragraphes à
 * marges 14,67. Le contenu part au moteur à chaque frappe (`HtmlText`, nettoyé), `OnChange` à la sortie du champ (supposé).
 * Disabled et View : non éditable, boutons à 0,3 d'opacité, barre affichée. Le texte est toujours dans un paragraphe, à l'écran comme dans `HtmlText`. Taille de police `Size` en points (relevé : 11, soit 14,67 px ; autres valeurs supposées).
 */
export function RichTextEditorView({ id, read, box, cell }: ViewProps) {
  const editable = displayMode(read) === 'Edit';
  const field = useField({ cell: cell('HtmlText'), target: id, remote: textOf(read('HtmlText')) });
  const body = useRef<HTMLDivElement>(null);
  const [more, setMore] = useState(false);
  // Commandes actives à la sélection (Gras…), relues après chaque frappe, clic ou commande
  const [states, setStates] = useState<ReadonlySet<string>>(new Set());
  const refresh = () => {
    const focused = document.activeElement === body.current;
    setStates(new Set(STATES.filter((s) => {
      try { return focused && document.queryCommandState(s); } catch { return false; }
    })));
  };

  // La valeur publiée entre dans la zone quand elle diffère de ce qu'elle montre (pas pendant la frappe : le brouillon l'emporte)
  useLayoutEffect(() => {
    const el = body.current;
    if (!el || editorHtml(el) === field.value) return;
    el.innerHTML = sanitizeHtml(field.value);
    paragraphs(el);
  }, [field.value]);

  const exec = (cmd: string, value?: string) => {
    body.current?.focus();
    document.execCommand?.('styleWithCSS', false, cmd === 'foreColor' || cmd === 'hiliteColor' ? 'true' : 'false');
    document.execCommand?.(cmd, false, value);
    changed();
  };
  const changed = () => {
    if (body.current) field.type(editorHtml(body.current), 0);
    refresh();
  };
  const active = (state?: string) => state !== undefined && states.has(state);
  const tool = (c: Command) => (
    <button
      key={c.label()} type="button" title={c.label()} aria-label={c.label()} disabled={!editable} aria-disabled={!editable || undefined}
      aria-pressed={c.state ? active(c.state) : undefined} style={button(!editable, active(c.state))}
      onMouseDown={(e) => e.preventDefault()} onClick={() => c.run(exec)}
    >
      {c.icon}
    </button>
  );
  const groups = (rows: Command[][]) => rows.map((g, i) => <span key={i} style={{ display: 'contents' }}><span style={separator} />{g.map(tool)}</span>);
  const formatBlock = (tag: string) => exec('formatBlock', `<${tag}>`);
  const fontSize = (px: string) => {
    exec('fontSize', '7');
    body.current?.querySelectorAll('font[size="7"]').forEach((f) => {
      const span = document.createElement('span');
      span.style.fontSize = `${px}px`;
      span.innerHTML = f.innerHTML;
      f.replaceWith(span);
    });
    changed();
  };
  const color = (cmd: string, icon: ReactNode, label: string) => (
    <label key={cmd} title={label} style={{ ...button(!editable, false), position: 'relative' }} onMouseDown={(e) => e.preventDefault()}>
      {icon}
      <input type="color" aria-label={label} disabled={!editable} onChange={(e) => exec(cmd, e.target.value)}
        style={{ position: 'absolute', inset: 0, opacity: 0, cursor: 'inherit' }} />
    </label>
  );

  const frame: CSSProperties = {
    ...box, boxSizing: 'border-box', display: 'flex', flexDirection: 'column', padding: 2, background: '#fff',
    border: `2px solid ${cssColor(read('BorderColor')) ?? 'rgb(0, 18, 107)'}`,
  };
  return (
    <div id={id} style={frame} title={textOf(read('Tooltip')) || undefined} lang={nameProps(read).lang}>
      <div role="toolbar" aria-label={tr`Barre d'outils de l'éditeur`} style={{
        flex: 'none', display: 'flex', flexWrap: 'wrap', alignItems: 'center', minHeight: 36, padding: '0 4px',
        background: 'rgb(248, 248, 248)', borderBottom: '5px solid rgb(209, 209, 209)',
      }}>
        <select aria-label={tr`Format de paragraphe`} disabled={!editable} style={{ ...select, width: 130, opacity: editable ? 1 : 0.3 }}
          value="" onChange={(e) => formatBlock(e.target.value)}>
          <option value="" disabled hidden>{tr`Format`}</option>
          {FORMATS.map(([tag, label]) => <option key={tag} value={tag}>{label()}</option>)}
        </select>
        {groups(BASIC)}
        {more && groups(MORE)}
        {more && (
          <span style={{ display: 'contents' }}>
            <span style={separator} />
            {color('foreColor', <TextColor20Regular />, tr`Couleur du texte`)}
            {color('hiliteColor', <Highlight20Regular />, tr`Couleur d'arrière-plan`)}
            <span title={tr`Taille de police`} style={{ display: 'flex', alignItems: 'center', gap: 2, opacity: editable ? 1 : 0.3 }}>
              <TextFontSize20Regular />
              <select aria-label={tr`Taille de police`} disabled={!editable} style={{ ...select, width: 56 }} value="" onChange={(e) => fontSize(e.target.value)}>
                <option value="" disabled hidden>—</option>
                {SIZES.map((s) => <option key={s} value={s}>{s}</option>)}
              </select>
            </span>
          </span>
        )}
        <span style={separator} />
        {tool({
          icon: more ? <ChevronUp20Regular /> : <MoreHorizontal20Regular />,
          label: () => (more ? tr`Enrouler la barre d'outils` : tr`Dérouler la barre d'outils`),
          run: () => setMore(!more),
        })}
      </div>
      <div
        ref={body}
        className="rte-body"
        role="textbox"
        aria-multiline="true"
        {...nameProps(read)}
        contentEditable={editable}
        suppressContentEditableWarning
        spellCheck={bool(read('EnableSpellCheck')) !== false}
        tabIndex={num(read('TabIndex')) ?? 0}
        onInput={() => {
          // Frappe hors bloc : la ligne passe dans un paragraphe, curseur gardé
          if (body.current && loose(body.current)) document.execCommand?.('formatBlock', false, 'p');
          changed();
        }}
        onKeyUp={refresh}
        onMouseUp={refresh}
        onKeyDown={(e) => {
          if (e.ctrlKey && e.key.toLowerCase() === 'k') { e.preventDefault(); link(exec); }
        }}
        // Retour à la ligne : un nouveau paragraphe <p>, comme CKEditor
        onFocus={() => document.execCommand?.('defaultParagraphSeparator', false, 'p')}
        onBlur={() => field.commit()}
        style={{
          flex: 1, minHeight: 0, overflow: 'auto', outline: 'none', background: '#fff', padding: '1px 20px',
          fontFamily: 'sans-serif, Arial, Verdana, "Trebuchet MS"', fontSize: `${num(read('Size')) ?? 11}pt`, color: 'rgb(51, 51, 51)', lineHeight: 1.6,
        }}
      />
    </div>
  );
}
