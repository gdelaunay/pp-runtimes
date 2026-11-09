import { Badge, Button, FluentProvider, Spinner, Text } from '@fluentui/react-components';
import {
  ArrowClockwise20Regular,
  DarkTheme20Regular,
  FolderOpen20Regular,
  WeatherMoon20Regular,
  WeatherSunny20Regular,
  Window20Regular,
} from '@fluentui/react-icons';
import { useEffect, type ReactNode } from 'react';
import { ErrorBar } from './errorbar';
import { AppFrame } from './frame';
import { CurrentScreen } from './render';
import { useStatus } from './runtime';
import { THEME_LABEL, useAppTheme, useTheme, type ThemeMode } from './theme';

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
  /** Ce que l'hôte a à dire (moteur injoignable, rechargement refusé), à part de l'erreur du runtime. */
  notice: string | null;
  reload: () => void;
  change: () => void;
}

/** Contenu de la scène à la place de la sous-fenêtre : le sélecteur d'app, barre d'outils visible au-dessus. */
export function App({ host, picker }: { host?: HostActions; picker?: ReactNode } = {}) {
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
    if (error) console.error('runtime :', error);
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
        <div className="bar" role="toolbar" aria-label="État du runtime">
          <div className="zone left">
            {/* Les gestes de l'hôte avant l'identité de l'app : changer d'app, puis relire ses sources */}
            {host && (
              <>
                <Button
                  appearance="subtle"
                  icon={<FolderOpen20Regular />}
                  aria-label="Changer d'app"
                  title="Ouvrir une autre app"
                  onClick={host.change}
                />
                <Button
                  appearance="subtle"
                  icon={<ArrowClockwise20Regular />}
                  aria-label="Recharger l'app"
                  title={host.path ? `Relire les sources de ${host.path}` : 'Aucune app à recharger'}
                  disabled={!host.path}
                  onClick={host.reload}
                />
              </>
            )}
            <Text weight="semibold" title={host?.path ?? undefined}>
              {appName ?? 'Canvas'}
            </Text>
            <Badge appearance="tint" color={connected ? 'success' : 'danger'}>
              {connected ? 'Connectée' : 'Déconnectée'}
            </Badge>
            {busy && <Spinner size="extra-tiny" label="Occupée…" labelPosition="after" />}
          </div>
          <div className="zone center">
            {screen ? (
              <>
                <Window20Regular style={{ color: 'var(--colorNeutralForeground3)' }} />
                <Text weight="semibold">{`Écran ${screen}`}</Text>
              </>
            ) : (
              <Text>Aucun écran</Text>
            )}
          </div>
          <div className="zone right">
            <Button appearance="subtle" icon={<ThemeIcon />} aria-label={THEME_LABEL[mode]} title={THEME_LABEL[mode]} onClick={cycle} />
          </div>
        </div>
        {/* Sans app déjà, la boîte de l'app est là, vide et réglable : une seule barre d'outils, la même.
            Les messages d'erreur tombent sous la barre d'outils : ils ne la déplacent pas. */}
        <main className="stage">
          <AppFrame
            key={layout ? `${layout.width}x${layout.height}` : 'blank'}
            layout={layout}
            picker={picker}
            messages={
              <>
                {host?.notice && <ErrorBar message={host.notice} singleLine />}
                {error && <ErrorBar message={error} singleLine />}
              </>
            }
          >
            {layout ? (
              /* Les tokens de l'app (survol, anneau de focus, fonds) suivent son thème, pas celui du chrome */
              <FluentProvider theme={appTheme}>
                <CurrentScreen />
              </FluentProvider>
            ) : (
              <Text>{host && !host.path ? 'Aucune app ouverte' : 'En attente du runtime…'}</Text>
            )}
          </AppFrame>
        </main>
      </div>
    </FluentProvider>
  );
}
