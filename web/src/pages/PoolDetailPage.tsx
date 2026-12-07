import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { usePoolDetail } from '../pools/poolsApi';
import styles from './PoolDetailPage.module.css';

type TabKey = 'predictions' | 'members';

export function PoolDetailPage() {
  const { poolId } = useParams<{ poolId: string }>();
  const query = usePoolDetail(poolId);
  const [activeTab, setActiveTab] = useState<TabKey>('predictions');
  const [copiedFeedback, setCopiedFeedback] = useState<string | null>(null);

  if (query.isPending) {
    return <LoadingState label="Cargando quiniela..." />;
  }

  if (query.isError || !query.data || !poolId) {
    return (
      <ErrorState
        error={query.error ?? new Error('No encontramos esta quiniela.')}
        onRetry={() => void query.refetch()}
      />
    );
  }

  const pool = query.data;
  const inviteUrl = pool.inviteCode
    ? `${window.location.origin}/unirse/${pool.inviteCode}`
    : null;

  async function copyText(text: string, label: string) {
    try {
      await navigator.clipboard.writeText(text);
      setCopiedFeedback(label);
      window.setTimeout(() => setCopiedFeedback(null), 2500);
    } catch {
      setCopiedFeedback('No pudimos copiar al portapapeles');
    }
  }

  return (
    <div className={styles.page}>
      <Link to="/" className={styles.backLink}>
        ← Volver a mis quinielas
      </Link>

      <header className={styles.header}>
        <div>
          <div className={styles.titleRow}>
            <h1 className={styles.title}>{pool.name}</h1>
            {pool.isAdmin && (
              <span className={styles.adminBadge}>Administrador</span>
            )}
          </div>
          <p className={styles.subtitle}>
            {pool.competitionName} · {pool.competitionSeason} ·{' '}
            {pool.memberCount} {pool.memberCount === 1 ? 'miembro' : 'miembros'}{' '}
            · Puntaje {pool.scoringRules.exactPoints}-
            {pool.scoringRules.differencePoints}-
            {pool.scoringRules.outcomePoints}
          </p>
        </div>
      </header>

      {pool.isAdmin && pool.inviteCode && inviteUrl && (
        <Card as="section" aria-label="Invitar amigos">
          <div className={styles.inviteBox}>
            <div className={styles.inviteInfo}>
              <p className={styles.inviteLabel}>
                Código de invitación (solo visible para ti)
              </p>
              <span className={styles.inviteCode}>{pool.inviteCode}</span>
            </div>
            <div className={styles.inviteActions}>
              <Button
                variant="secondary"
                onClick={() =>
                  void copyText(pool.inviteCode!, 'Código copiado')
                }
              >
                Copiar código
              </Button>
              <Button
                variant="secondary"
                onClick={() => void copyText(inviteUrl, 'Enlace copiado')}
              >
                Copiar enlace
              </Button>
            </div>
          </div>
          {copiedFeedback && (
            <p className={styles.subtitle} role="status" aria-live="polite">
              {copiedFeedback}
            </p>
          )}
        </Card>
      )}

      <div
        className={styles.tabs}
        role="tablist"
        aria-label="Secciones de la quiniela"
      >
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'predictions'}
          className={styles.tab}
          onClick={() => setActiveTab('predictions')}
        >
          Pronósticos
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'members'}
          className={styles.tab}
          onClick={() => setActiveTab('members')}
        >
          Miembros ({pool.memberCount})
        </button>
      </div>

      {activeTab === 'predictions' ? (
        <Card>
          <EmptyState
            title="Pronósticos por jornada"
            description="Aquí aparecerán los partidos de la competición para registrar tus marcadores."
          />
        </Card>
      ) : (
        <Card>
          <EmptyState
            title="Miembros de la quiniela"
            description="Aquí podrás ver y gestionar a los integrantes de esta quiniela."
          />
        </Card>
      )}
    </div>
  );
}
