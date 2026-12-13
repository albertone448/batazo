import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { Toast } from '../components/Toast';
import { PoolCustomSection } from '../pools/PoolCustomSection';
import { PoolMembersSection } from '../pools/PoolMembersSection';
import { PoolPredictionsSection } from '../pools/PoolPredictionsSection';
import { PoolStandingsSection } from '../pools/PoolStandingsSection';
import {
  useFinalizePool,
  usePoolDetail,
  useRegenerateInviteCode,
  useReopenPool,
} from '../pools/poolsApi';
import styles from './PoolDetailPage.module.css';

type TabKey = 'predictions' | 'standings' | 'members' | 'manage';

export function PoolDetailPage() {
  const { poolId } = useParams<{ poolId: string }>();
  const query = usePoolDetail(poolId);
  const regenerateCode = useRegenerateInviteCode(poolId ?? '');
  const finalizePool = useFinalizePool(poolId ?? '');
  const reopenPool = useReopenPool(poolId ?? '');
  const [activeTab, setActiveTab] = useState<TabKey>('predictions');
  const [showOptions, setShowOptions] = useState(false);
  const [copiedFeedback, setCopiedFeedback] = useState<string | null>(null);
  const [confirmRegenerate, setConfirmRegenerate] = useState(false);
  const [confirmFinalize, setConfirmFinalize] = useState(false);
  const [confirmReopen, setConfirmReopen] = useState(false);
  const [regenError, setRegenError] = useState<string | null>(null);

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
        {pool.isAdmin && (
          <div>
            <Button
              variant="secondary"
              aria-expanded={showOptions}
              onClick={() => setShowOptions((prev) => !prev)}
            >
              {showOptions ? 'Ocultar opciones' : 'Opciones'}
            </Button>
          </div>
        )}
      </header>

      {pool.isFinalized && (
        <Alert
          tone="success"
          title={
            pool.winners && pool.winners.length > 1
              ? `Quiniela finalizada · Empate en el primer lugar: ${pool.winners.join(', ')}`
              : pool.winners && pool.winners.length === 1
                ? `Quiniela finalizada · Ganador: ${pool.winners[0]}`
                : 'Quiniela finalizada'
          }
        >
          Esta quiniela está en solo lectura y su tabla final quedó congelada.
        </Alert>
      )}

      {copiedFeedback && (
        <Toast
          title={copiedFeedback}
          durationMs={2500}
          onClose={() => setCopiedFeedback(null)}
        />
      )}

      {pool.isAdmin && showOptions && (
        <Card as="section" aria-label="Opciones de la quiniela">
          <div className={styles.optionsPanel}>
            {pool.inviteCode && inviteUrl && (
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
                  <Button
                    variant="secondary"
                    onClick={() => setConfirmRegenerate(true)}
                  >
                    Regenerar código
                  </Button>
                </div>
              </div>
            )}

            <div className={styles.optionsFooter}>
              {pool.isFinalized ? (
                <Button
                  variant="secondary"
                  onClick={() => setConfirmReopen(true)}
                >
                  Reabrir quiniela
                </Button>
              ) : (
                <Button
                  variant="secondary"
                  onClick={() => setConfirmFinalize(true)}
                >
                  Finalizar quiniela
                </Button>
              )}
            </div>

            {regenError && (
              <Alert tone="danger" title="No pudimos completar la acción">
                {regenError}
              </Alert>
            )}
          </div>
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
          aria-selected={activeTab === 'standings'}
          className={styles.tab}
          onClick={() => setActiveTab('standings')}
        >
          Tabla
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
        {pool.isAdmin && pool.isCustomCompetition && (
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'manage'}
            className={styles.tab}
            onClick={() => setActiveTab('manage')}
          >
            Gestionar partidos
          </button>
        )}
      </div>

      {activeTab === 'predictions' ? (
        <PoolPredictionsSection poolId={pool.id} />
      ) : activeTab === 'standings' ? (
        <PoolStandingsSection poolId={pool.id} />
      ) : activeTab === 'manage' && pool.isAdmin && pool.isCustomCompetition ? (
        <PoolCustomSection poolId={pool.id} />
      ) : (
        <PoolMembersSection poolId={pool.id} isPoolAdmin={pool.isAdmin} />
      )}

      <ConfirmDialog
        open={confirmRegenerate}
        title="Regenerar código de invitación"
        description="El código y enlace anteriores dejarán de funcionar de inmediato. Los miembros actuales seguirán dentro de la quiniela."
        confirmLabel="Regenerar código"
        isConfirming={regenerateCode.isPending}
        onCancel={() => setConfirmRegenerate(false)}
        onConfirm={() => {
          setRegenError(null);
          regenerateCode.mutate(undefined, {
            onSuccess: () => {
              setConfirmRegenerate(false);
              setCopiedFeedback('Código regenerado');
            },
            onError: (err) => {
              setConfirmRegenerate(false);
              setRegenError(getErrorMessage(err).description);
            },
          });
        }}
      />

      <ConfirmDialog
        open={confirmFinalize}
        title="Finalizar quiniela"
        description="La quiniela pasará a solo lectura, el enlace de invitación dejará de aceptar miembros nuevos y se guardará una copia congelada de la tabla actual."
        confirmLabel="Finalizar quiniela"
        isConfirming={finalizePool.isPending}
        onCancel={() => setConfirmFinalize(false)}
        onConfirm={() => {
          setRegenError(null);
          finalizePool.mutate(undefined, {
            onSuccess: () => setConfirmFinalize(false),
            onError: (err) => {
              setConfirmFinalize(false);
              setRegenError(getErrorMessage(err).description);
            },
          });
        }}
      />

      <ConfirmDialog
        open={confirmReopen}
        title="Reabrir quiniela"
        description="Se eliminará la copia congelada de la tabla final y la quiniela volverá a calcularse en vivo."
        confirmLabel="Reabrir quiniela"
        isConfirming={reopenPool.isPending}
        onCancel={() => setConfirmReopen(false)}
        onConfirm={() => {
          setRegenError(null);
          reopenPool.mutate(undefined, {
            onSuccess: () => setConfirmReopen(false),
            onError: (err) => {
              setConfirmReopen(false);
              setRegenError(getErrorMessage(err).description);
            },
          });
        }}
      />
    </div>
  );
}
