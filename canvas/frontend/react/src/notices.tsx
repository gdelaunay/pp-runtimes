// Bandeaux de `Notify`, comme ceux du player (MessageBar Fluent v8 de la page hôte, relevé) : un par appel, le premier en haut,
// par-dessus l'app ; fond et icône selon le type (Info, ErrorBadge, Completed) ; bouton « Fermer ».
import { CheckmarkCircle16Regular, Dismiss12Regular, ErrorCircle16Regular, Info16Regular } from '@fluentui/react-icons';
import { tr } from './i18n';
import type { NotificationType } from './protocol';
import { useRuntime, useStatus } from './runtime';

const icons: Record<NotificationType, typeof Info16Regular> = {
  Information: Info16Regular,
  Warning: Info16Regular,
  Error: ErrorCircle16Regular,
  Success: CheckmarkCircle16Regular,
};

export function Notices() {
  const { store } = useRuntime();
  const notices = useStatus((s) => s.notices);
  if (notices.length === 0) return null;
  return (
    <div className="notices">
      {notices.map((notice) => {
        const Icon = icons[notice.type];
        return (
          <div key={notice.id} className={`notice ${notice.type.toLowerCase()}`} role="region">
            <span className="notice-icon" aria-hidden="true">
              <Icon />
            </span>
            <span className="notice-text" aria-live="assertive">
              {notice.text}
            </span>
            <button type="button" className="notice-close" aria-label={tr`Fermer`} title={tr`Fermer`} onClick={() => store.dismissNotice(notice.id)}>
              <Dismiss12Regular />
            </button>
          </div>
        );
      })}
    </div>
  );
}
