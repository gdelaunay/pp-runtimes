// Panneau de l'app : flottant en haut à gauche de la scène. Replié, un bouton icône ; déplié, le même bouton au même endroit,
// puis l'arbre des écrans (un écran par racine ; leurs éléments pourront s'y ranger dessous). Un clic sur un écran l'ouvre.
import { Button, Text, Tree, TreeItem, TreeItemLayout } from '@fluentui/react-components';
import { AppGeneric20Regular } from '@fluentui/react-icons/svg/app-generic';
import { Window20Regular } from '@fluentui/react-icons/svg/window';
import { useState } from 'react';
import { tr } from './i18n';
import { useRuntime, useStatus } from './runtime';

export function ScreensPanel() {
  const { client } = useRuntime();
  const screens = useStatus((s) => s.layout?.screens);
  const current = useStatus((s) => s.screen?.name);
  const [open, setOpen] = useState(false);
  if (!screens?.length) return null;
  return (
    <div className={`explorerpanel screenspanel${open ? ' open' : ''}`}>
      <div className="screenspanel-head">
        <Button
          appearance="subtle"
          icon={<AppGeneric20Regular />}
          aria-label={open ? tr`Replier le panneau` : tr`Déplier le panneau`}
          title={open ? tr`Replier le panneau` : tr`Déplier le panneau`}
          aria-expanded={open}
          onClick={() => setOpen(!open)}
        />
        {open && <Text weight="semibold">{tr`Écrans`}</Text>}
      </div>
      {open && (
        <Tree className="screenstree" aria-label={tr`Écrans de l'app`} size="small">
          {screens.map((name) => (
            <TreeItem key={name} itemType="leaf" value={name} aria-current={name === current ? 'page' : undefined} onClick={() => name !== current && client.navigate(name)}>
              <TreeItemLayout iconBefore={<Window20Regular />} style={name === current ? { fontWeight: 600 } : undefined}>
                {name}
              </TreeItemLayout>
            </TreeItem>
          ))}
        </Tree>
      )}
    </div>
  );
}
