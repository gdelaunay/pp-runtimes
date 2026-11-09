import { Badge, Button, FluentProvider, MessageBar, MessageBarBody, Spinner, Text } from '@fluentui/react-components';
import { DarkTheme20Regular, WeatherMoon20Regular, WeatherSunny20Regular, Window20Regular } from '@fluentui/react-icons';
import { useEffect } from 'react';
import { AppFrame } from './frame';
import { CurrentScreen } from './render';
import { useStatus } from './runtime';
import { THEME_LABEL, useAppTheme, useTheme, type ThemeMode } from './theme';

const THEME_ICON: Record<ThemeMode, typeof DarkTheme20Regular> = {
  auto: DarkTheme20Regular,
  light: WeatherSunny20Regular,
  dark: WeatherMoon20Regular,
};

export function App() {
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
            <Text weight="semibold">{appName ?? 'Canvas'}</Text>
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
        {error && (
          <MessageBar intent="error">
            <MessageBarBody className="error" title={error}>
              {error}
            </MessageBarBody>
          </MessageBar>
        )}
        <main className="stage">
          {layout ? (
            <AppFrame key={`${layout.width}x${layout.height}`} layout={layout}>
              {/* Les tokens de l'app (survol, anneau de focus, fonds) suivent son thème, pas celui du chrome */}
              <FluentProvider theme={appTheme}>
                <CurrentScreen />
              </FluentProvider>
            </AppFrame>
          ) : (
            <div className="boxwrap">
              <Text>En attente du runtime…</Text>
            </div>
          )}
        </main>
      </div>
    </FluentProvider>
  );
}
