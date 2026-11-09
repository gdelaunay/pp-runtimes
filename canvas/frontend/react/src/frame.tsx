import { Badge, Divider, Label, Input, Text, ToggleButton } from '@fluentui/react-components';
import { AppGeneric20Regular, Desktop20Regular, Phone20Regular, Tablet20Regular } from '@fluentui/react-icons';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import type { Layout } from './protocol';
import { useRuntime } from './runtime';
import { center, clamp, fit, type Size } from './scale';

const DEVICES: { label: string; size: Size; icon: typeof Phone20Regular }[] = [
  { label: 'Téléphone', size: { width: 375, height: 667 }, icon: Phone20Regular },
  { label: 'Tablette', size: { width: 1024, height: 768 }, icon: Tablet20Regular },
  { label: 'Bureau', size: { width: 1280, height: 800 }, icon: Desktop20Regular },
];

/**
 * Sous-fenêtre de l'app : redimensionnable à la souris (poignées natives) ou en px, avec des presets d'appareils.
 * Fixe : le canvas de conception est mis à l'échelle dedans. Réactif : le canvas prend la taille de la sous-fenêtre,
 * qui est envoyée au moteur (`resize`) — c'est lui qui tient `App.Width/Height`, dont `Screen.Width/Height` dérivent.
 * La taille part de celle de conception : à monter avec une clé sur ces dimensions. Sans conception (aucune app
 * branchée), la boîte existe quand même, vide et réglable — la barre d'outils est la seule, toujours active.
 */
export function AppFrame({ layout: design, picker, children }: { layout?: Layout | null; picker?: ReactNode; children: ReactNode }) {
  const responsive = design?.mode === 'Responsive';
  const { client } = useRuntime();
  const [frame, setFrame] = useState<Size>({ width: design?.width ?? 1280, height: design?.height ?? 800 });
  const box = useRef<HTMLDivElement>(null);
  const seen = useRef<Size>({ width: 0, height: 0 });

  // Les poignées natives écrivent dans le DOM sans passer par React : on remet la taille observée dans l'état
  useEffect(() => {
    const element = box.current;
    if (!element || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(([entry]) => {
      if (!entry) return;
      const size = { width: clamp(entry.contentRect.width), height: clamp(entry.contentRect.height) };
      if (size.width === seen.current.width && size.height === seen.current.height) return;
      seen.current = size;
      setFrame(size);
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // En Réactif, la taille de la sous-fenêtre est l'affaire du moteur : rapportée à chaque changement — le player suit
  // `App.Width` en continu pendant le geste (relevé), et `ResizeObserver` ne tire déjà qu'une fois par image.
  // Un nouveau layout (runtime relancé) part de la taille de conception : la taille est renvoyée.
  useEffect(() => {
    if (!responsive) return;
    client.resize(frame.width, frame.height);
  }, [design, responsive, frame.width, frame.height, client]);

  const logical = responsive || !design ? frame : { width: design.width, height: design.height };
  const scale = responsive || !design ? { x: 1, y: 1 } : fit(frame, design, design.maintainAspectRatio);
  const drawn = { width: logical.width * scale.x, height: logical.height * scale.y };
  const offset = center(frame, drawn);
  const scaled = scale.x !== 1 || scale.y !== 1;
  const presets = [
    ...(design ? [{ label: 'Conception', size: { width: design.width, height: design.height }, icon: AppGeneric20Regular }] : []),
    ...DEVICES,
  ];

  return (
    <div className="frame">
      {/* Panneau de réglages flottant en haut à droite : dimensions, presets, largeur/hauteur. Il ne bouge pas
          quand le sélecteur d'app prend la place de la sous-fenêtre. */}
      <div className="devpanel" role="group" aria-label="Réglages de la sous-fenêtre">
        <div className="dims">
          {design && <Badge appearance="tint" color="informative">{responsive ? 'Réactif' : 'Fixe'}</Badge>}
          <Text weight="semibold">{`${frame.width} × ${frame.height} px`}</Text>
          {scaled && <Text>{`Échelle ${percent(scale.x)}${scale.y === scale.x ? '' : ` × ${percent(scale.y)}`}`}</Text>}
        </div>
        <Divider />
        <div className="presets">
          {presets.map((preset) => {
            const Icon = preset.icon;
            return (
              <ToggleButton
                key={preset.label}
                size="small"
                appearance="subtle"
                icon={<Icon />}
                aria-label={preset.label}
                title={preset.label}
                checked={frame.width === preset.size.width && frame.height === preset.size.height}
                onClick={() => setFrame(preset.size)}
              />
            );
          })}
        </div>
        <Divider />
        <div className="sizes">
          <span className="pair">
            <Label size="small">Largeur</Label>
            <Input size="small" type="number" min={120} value={String(frame.width)} style={{ width: 72 }} onChange={(_, data) => setFrame({ ...frame, width: clamp(Number(data.value)) })} />
          </span>
          <span className="pair">
            <Label size="small">Hauteur</Label>
            <Input size="small" type="number" min={120} value={String(frame.height)} style={{ width: 72 }} onChange={(_, data) => setFrame({ ...frame, height: clamp(Number(data.value)) })} />
          </span>
        </div>
      </div>
      {picker ?? (
      <div className="boxwrap">
        <div ref={box} className="box" style={{ width: frame.width, height: frame.height }}>
          {design ? (
            <div
              className="canvas"
              style={{
                left: offset.x,
                top: offset.y,
                width: logical.width,
                height: logical.height,
                transform: scaled ? `scale(${scale.x},${scale.y})` : undefined,
              }}
            >
              {children}
            </div>
          ) : (
            <div className="blank">{children}</div>
          )}
        </div>
      </div>
      )}
    </div>
  );
}


const percent = (value: number) => `${Math.round(value * 100)} %`;
