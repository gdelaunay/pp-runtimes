import { Badge, Button, FluentProvider, Spinner, Text } from '@fluentui/react-components';
import { ArrowClockwise20Regular } from '@fluentui/react-icons/svg/arrow-clockwise';
import { DarkTheme20Regular } from '@fluentui/react-icons/svg/dark-theme';
import { FolderOpen20Regular } from '@fluentui/react-icons/svg/folder-open';
import { WeatherMoon20Regular } from '@fluentui/react-icons/svg/weather-moon';
import { WeatherSunny20Regular } from '@fluentui/react-icons/svg/weather-sunny';
import { Window20Regular } from '@fluentui/react-icons/svg/window';
import { useEffect, type ReactNode } from 'react';
import { ConfirmDialog } from './confirm';
import { ErrorBar } from './errorbar';
import { AppFrame } from './frame';
import { Notices } from './notices';
import { CurrentScreen } from './render';
import { ScreensPanel } from './screens';
import { useStatus } from './runtime';
import { themeLabel, useAppTheme, useTheme, type ThemeMode } from './theme';
import { tr } from './i18n';

const THEME_ICON: Record<ThemeMode, typeof DarkTheme20Regular> = {
  auto: DarkTheme20Regular,
  light: WeatherSunny20Regular,
  dark: WeatherMoon20Regular,
};

/**
 * Ce que la page peut faire de l'app ouverte : la recharger depuis le disque et en choisir une autre. Absent quand
 * `App` est monté seul (tests, bout d'essai) : le bandeau n'affiche alors que l'état du runtime.
 */
export interface HostActions {
  /** Le chemin de l'app branchée ; nul tant qu'aucune ne l'est (la scène le dit et propose d'en ouvrir une). */
  path: string | null;
  /** Ce que l'hôte a à dire (moteur injoignable, ouverture ou rechargement refusés), à part de l'erreur du runtime. */
  notice: string | null;
  reload: () => void;
  /** Ouvre et referme le panneau d'exploration des dossiers. */
  change: () => void;
}

/** `dropping` : un fichier est traîné sur la page, le panneau de dépôt se pose en bas à gauche. */
export function App({ host, explorer, dropping }: { host?: HostActions; explorer?: ReactNode; dropping?: boolean } = {}) {
  const connected = useStatus((s) => s.connected);
  const screen = useStatus((s) => s.screen?.name);
  const busy = useStatus((s) => s.busy);
  const error = useStatus((s) => s.error);
  const layout = useStatus((s) => s.layout);
  const focus = useStatus((s) => s.focus);
  const appName = useStatus((s) => s.layout?.name);
  const { mode, theme, cycle } = useTheme();
  const appTheme = useAppTheme();
  const ThemeIcon = THEME_ICON[mode];

  useEffect(() => {
    if (error) console.error('runtime:', error);
  }, [error]);

  useEffect(() => {
    document.title = `${appName ?? 'Canvas'} — Preview`;
  }, [appName]);

  // `SetFocus` : le moteur a choisi la cible (il n'envoie que les contrôles qui reçoivent le focus), le front la pose.
  // Effet après le rendu du lot : la cible existe, ou n'existe pas (contrôle invisible ou d'un autre écran : sans effet, relevé).
  useEffect(() => {
    if (focus) document.getElementById(focus.target)?.focus();
  }, [focus]);

  return (
    <FluentProvider theme={theme}>
      <div className="host">
        <div className="bar" role="toolbar" aria-label={tr`État du runtime`}>
          <div className="zone left">
            {/* Les gestes de l'hôte avant l'identité de l'app : changer d'app, puis relire ses sources */}
            {host && (
              <>
                <Button
                  appearance="subtle"
                  icon={<FolderOpen20Regular />}
                  aria-label={tr`Changer d'app`}
                  title={tr`Explorer les dossiers pour ouvrir une app`}
                  onClick={host.change}
                />
                <Button
                  appearance="subtle"
                  icon={<ArrowClockwise20Regular />}
                  aria-label={tr`Recharger l'app`}
                  title={host.path ? tr`Relire les sources de ${host.path}` : tr`Aucune app à recharger`}
                  disabled={!host.path}
                  onClick={host.reload}
                />
              </>
            )}
            <Text weight="semibold" title={host?.path ?? undefined}>
              {appName ?? 'Canvas'}
            </Text>
            <Badge appearance="tint" color={connected ? 'success' : 'danger'}>
              {connected ? tr`Connectée` : tr`Déconnectée`}
            </Badge>
            {busy && <Spinner size="extra-tiny" label={tr`Occupée…`} labelPosition="after" />}
          </div>
          <div className="zone center">
            {screen ? (
              <>
                <Window20Regular style={{ color: 'var(--colorNeutralForeground3)' }} />
                <Text weight="semibold">{tr`Écran ${screen}`}</Text>
              </>
            ) : (
              <Text>{tr`Aucun écran`}</Text>
            )}
          </div>
          <div className="zone right">
            <Button appearance="subtle" icon={<ThemeIcon />} aria-label={themeLabel(mode)} title={themeLabel(mode)} onClick={cycle} />
          </div>
        </div>
        {/* Clé sur le message : chaque message repart d'un bandeau neuf, visible même si le même texte revient */}
        {host?.notice && <ErrorBar key={host.notice} message={host.notice} singleLine />}
        {error && <ErrorBar key={error} message={error} singleLine />}
        {/* Sans app déjà, la boîte de l'app est là, vide et réglable ; réglages à droite, exploration à gauche */}
        <main className="stage">
          <Notices />
          {/* Le panneau d'exploration prend le même coin : les écrans s'effacent pendant qu'il est ouvert */}
          {layout && !explorer && <ScreensPanel />}
          <AppFrame
            key={layout ? `${layout.width}x${layout.height}` : 'blank'}
            layout={layout}
            explorer={explorer}
            dropping={dropping}
          >
            {layout ? (
              /* Les tokens de l'app (survol, anneau de focus, fonds) suivent son thème, pas celui du chrome */
              <FluentProvider theme={appTheme}>
                <CurrentScreen />
                <ConfirmDialog />
              </FluentProvider>
            ) : (
              <Text>{host && !host.path ? tr`Aucune app ouverte` : tr`En attente du runtime…`}</Text>
            )}
          </AppFrame>
        </main>
      </div>
    </FluentProvider>
  );
}
