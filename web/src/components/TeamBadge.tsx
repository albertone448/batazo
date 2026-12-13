import { useState } from 'react';
import { isHexColor, readableTextTone } from '../lib/color';
import styles from './TeamBadge.module.css';

type TeamBadgeProps = {
  code: string;
  color: string;
  crestUrl?: string | null;
  className?: string;
};

export function TeamBadge({
  code,
  color,
  crestUrl,
  className,
}: TeamBadgeProps) {
  const [failedUrl, setFailedUrl] = useState<string | null>(null);
  const showCrest = Boolean(crestUrl) && failedUrl !== crestUrl;

  if (showCrest && crestUrl) {
    const imgWrapperClasses = [styles.crestWrapper, className]
      .filter(Boolean)
      .join(' ');
    return (
      <span className={imgWrapperClasses} aria-hidden="true">
        <img
          src={crestUrl}
          alt=""
          className={styles.crestImage}
          loading="lazy"
          onError={() => setFailedUrl(crestUrl)}
        />
      </span>
    );
  }

  const hasValidColor = isHexColor(color);
  const toneClass = hasValidColor
    ? readableTextTone(color) === 'light'
      ? styles.lightText
      : styles.darkText
    : undefined;
  const classes = [styles.badge, toneClass, className]
    .filter(Boolean)
    .join(' ');

  return (
    <span
      className={classes}
      style={hasValidColor ? { backgroundColor: color } : undefined}
      aria-hidden="true"
    >
      {code}
    </span>
  );
}
