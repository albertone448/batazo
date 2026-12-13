import { useEffect } from 'react';
import styles from './Toast.module.css';

type ToastProps = {
  title: string;
  description?: string;
  durationMs?: number;
  onClose: () => void;
};

export function Toast({
  title,
  description,
  durationMs = 3500,
  onClose,
}: ToastProps) {
  useEffect(() => {
    const timer = window.setTimeout(onClose, durationMs);
    return () => window.clearTimeout(timer);
  }, [durationMs, onClose, title, description]);

  return (
    <div className={styles.container} role="status" aria-live="polite">
      <div className={styles.toast}>
        <div className={styles.content}>
          <p className={styles.title}>{title}</p>
          {description && <p className={styles.description}>{description}</p>}
        </div>
        <button
          type="button"
          className={styles.closeButton}
          aria-label="Cerrar notificación"
          onClick={onClose}
        >
          ×
        </button>
      </div>
    </div>
  );
}
