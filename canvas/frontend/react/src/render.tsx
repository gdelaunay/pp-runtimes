import type { CSSProperties, ReactElement, ReactNode } from 'react';
import { ButtonView, IconView, LabelView, RectangleView, ScreenView, TextView, type ViewProps } from './controls';
import { cellKey, targetKey } from './keys';
import type { ScreenElement } from './protocol';
import { useSnapshot } from './runtime';
import { bool, num, type Read } from './style';

/**
 * Type de contrôle du catalogue → composant. Le registre se complète aux étapes 4 à 6 ; les
 * classiques (Label, Button, TextInput, Rectangle, Icon) se rendent avec les propriétés publiées,
 * qui portent déjà tout le style — les contrôles modernes iront chercher un composant Fluent.
 */
const REGISTRY: Record<string, (props: ViewProps) => ReactElement | null> = {
  Screen: ScreenView,
  Label: LabelView,
  'Classic/Button': ButtonView,
  'Classic/TextInput': TextView,
  'Classic/Icon': IconView,
  Rectangle: RectangleView,
};

function lookup(control: string | null): ((props: ViewProps) => ReactElement | null) | undefined {
  if (!control) return undefined;
  const lower = control.toLowerCase();
  return REGISTRY[lower] ?? Object.entries(REGISTRY).find(([name]) => name.toLowerCase() === lower)?.[1];
}

export function ControlNode({ el, instance, rows }: { el: ScreenElement; instance: string | null; rows: string[] }): ReactNode {
  const snapshot = useSnapshot();
  const read: Read = (property) => snapshot.props.get(cellKey({ instance, control: el.name, property, rows }));

  if (bool(read('Visible')) === false) return null;

  const id = targetKey({ instance, control: el.name, rows });
  const box: CSSProperties = {
    position: 'absolute',
    left: num(read('X')) ?? 0,
    top: num(read('Y')) ?? 0,
    width: num(read('Width')),
    height: num(read('Height')),
    boxSizing: 'border-box',
  };

  if (el.control === 'CanvasComponent') {
    const definition = el.component ? (snapshot.screen?.components[el.component] ?? []) : [];
    const path = instance ? `${instance}/${el.name}` : el.name;
    return (
      <div id={id} style={{ ...box, overflow: 'hidden' }}>
        {definition.filter((child) => child.parent === el.component).map((child) => (
          <ControlNode key={child.name} el={child} instance={path} rows={rows} />
        ))}
      </div>
    );
  }

  const View = lookup(el.control);
  if (!View) return <NotRendered el={el} id={id} box={box} />;

  const children = (snapshot.screen?.elements ?? [])
    .filter((child) => child.parent === el.name)
    .map((child) => <ControlNode key={child.name} el={child} instance={instance} rows={rows} />);

  return <View id={id} name={el.name} instance={instance} rows={rows} read={read} box={box} children={children} />;
}

/** Le contrôle existe mais n'est pas encore rendu (galeries, formulaires : étapes 4 et 5). */
function NotRendered({ el, id, box }: { el: ScreenElement; id: string; box: CSSProperties }): ReactElement {
  return (
    <div
      id={id}
      style={{
        ...box,
        border: '1px dashed #a0a0a0',
        color: '#7a7a7a',
        background: '#fafafa',
        fontFamily: 'sans-serif',
        fontSize: 11,
        padding: 2,
        overflow: 'hidden',
      }}
      title={`${el.component ?? ''}`}
    >
      {el.name} · {el.control ?? 'type inconnu'}
    </div>
  );
}

/** Écran courant : racine de l'arbre publié par le runtime. */
export function CurrentScreen(): ReactNode {
  const screen = useSnapshot().screen;
  const root = screen?.elements.find((el) => el.parent === null) ?? screen?.elements[0];
  return root ? <ControlNode el={root} instance={null} rows={[]} /> : null;
}
