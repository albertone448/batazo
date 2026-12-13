import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TextField } from '../components/TextField';
import {
  useActiveCompetitions,
  useCreatePool,
  useMyPools,
} from '../pools/poolsApi';
import styles from './HomePage.module.css';

export function HomePage() {
  const navigate = useNavigate();
  const poolsQuery = useMyPools();
  const competitionsQuery = useActiveCompetitions();
  const createPool = useCreatePool();

  const [showCreate, setShowCreate] = useState(false);
  const [statusFilter, setStatusFilter] = useState<'active' | 'finalized'>(
    'active',
  );

  if (poolsQuery.isPending) {
    return <LoadingState label="Cargando tus quinielas..." />;
  }

  if (poolsQuery.isError || !poolsQuery.data) {
    return (
      <ErrorState
        error={
          poolsQuery.error ?? new Error('No pudimos cargar tus quinielas.')
        }
        onRetry={() => void poolsQuery.refetch()}
      />
    );
  }

  const pools = poolsQuery.data;
  const activeCount = pools.filter((p) => !p.isFinalized).length;
  const finalizedCount = pools.filter((p) => p.isFinalized).length;
  const visiblePools = pools.filter((p) =>
    statusFilter === 'finalized' ? p.isFinalized : !p.isFinalized,
  );

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <h1 className={styles.title}>Mis quinielas</h1>
        <div className={styles.headerActions}>
          <Link to="/unirse" className={styles.joinLink}>
            Unirme con código
          </Link>
          <Button
            variant="primary"
            onClick={() => setShowCreate((prev) => !prev)}
          >
            {showCreate ? 'Cerrar formulario' : 'Crear quiniela'}
          </Button>
        </div>
      </header>

      {showCreate && (
        <CreatePoolCard
          competitions={competitionsQuery.data ?? []}
          isLoadingCompetitions={competitionsQuery.isPending}
          createPool={createPool}
          onCancel={() => setShowCreate(false)}
          onCreated={(poolId) => {
            setShowCreate(false);
            void navigate(`/quinielas/${poolId}`);
          }}
        />
      )}

      {pools.length > 0 && (
        <div
          className={styles.filterBar}
          role="group"
          aria-label="Filtrar quinielas"
        >
          <button
            type="button"
            className={styles.filterButton}
            aria-pressed={statusFilter === 'active'}
            onClick={() => setStatusFilter('active')}
          >
            Activas ({activeCount})
          </button>
          <button
            type="button"
            className={styles.filterButton}
            aria-pressed={statusFilter === 'finalized'}
            onClick={() => setStatusFilter('finalized')}
          >
            Finalizadas ({finalizedCount})
          </button>
        </div>
      )}

      {pools.length === 0 ? (
        <EmptyState
          title="Todavía no estás en ninguna quiniela"
          description="Crea una quiniela privada para tu grupo o únete con un código de invitación de 8 dígitos."
        />
      ) : visiblePools.length === 0 ? (
        <EmptyState
          title={
            statusFilter === 'finalized'
              ? 'No tienes quinielas finalizadas'
              : 'No tienes quinielas activas'
          }
          description={
            statusFilter === 'finalized'
              ? 'Cuando el administrador finalice una quiniela, aparecerá aquí en solo lectura.'
              : 'Crea una nueva quiniela o revisa tus quinielas finalizadas.'
          }
        />
      ) : (
        <ul className={styles.grid}>
          {visiblePools.map((pool) => (
            <li key={pool.id}>
              <Link to={`/quinielas/${pool.id}`} className={styles.poolCard}>
                <div className={styles.poolHeader}>
                  <h2 className={styles.poolName}>{pool.name}</h2>
                  <div className={styles.badges}>
                    {pool.isFinalized && (
                      <span className={styles.finalizedBadge}>Finalizada</span>
                    )}
                    {pool.isAdmin && (
                      <span className={styles.adminBadge}>Admin</span>
                    )}
                  </div>
                </div>
                <p className={styles.poolMeta}>
                  {pool.competitionName} · {pool.competitionSeason}
                </p>
                <div className={styles.poolFooter}>
                  <span>
                    {pool.memberCount}{' '}
                    {pool.memberCount === 1 ? 'miembro' : 'miembros'}
                  </span>
                  <span>
                    Puntaje {pool.scoringRules.exactPoints}-
                    {pool.scoringRules.differencePoints}-
                    {pool.scoringRules.outcomePoints}
                  </span>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

type CreatePoolCardProps = {
  competitions: { id: string; name: string; season: string }[];
  isLoadingCompetitions: boolean;
  createPool: ReturnType<typeof useCreatePool>;
  onCancel: () => void;
  onCreated: (poolId: string) => void;
};

function CreatePoolCard({
  competitions,
  isLoadingCompetitions,
  createPool,
  onCancel,
  onCreated,
}: CreatePoolCardProps) {
  const [name, setName] = useState('');
  const [poolMode, setPoolMode] = useState<'official' | 'custom'>('official');
  const [competitionId, setCompetitionId] = useState(
    () => competitions[0]?.id ?? '',
  );
  const [customCompetitionName, setCustomCompetitionName] = useState('');
  const [exactPoints, setExactPoints] = useState('5');
  const [differencePoints, setDifferencePoints] = useState('3');
  const [outcomePoints, setOutcomePoints] = useState('1');
  const [validationError, setValidationError] = useState<string | null>(null);

  const selectedCompetitionId = competitionId || (competitions[0]?.id ?? '');

  const serverError = createPool.isError
    ? getErrorMessage(createPool.error)
    : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setValidationError(null);
    createPool.reset();

    const trimmedName = name.trim();
    if (!trimmedName) {
      setValidationError('Escribe un nombre para tu quiniela.');
      return;
    }
    if (poolMode === 'official' && !selectedCompetitionId) {
      setValidationError(
        'Selecciona una competición activa o elige quiniela libre.',
      );
      return;
    }

    const exact = Number.parseInt(exactPoints, 10);
    const diff = Number.parseInt(differencePoints, 10);
    const outcome = Number.parseInt(outcomePoints, 10);

    if (
      Number.isNaN(exact) ||
      Number.isNaN(diff) ||
      Number.isNaN(outcome) ||
      outcome < 0 ||
      diff < outcome ||
      exact < diff
    ) {
      setValidationError(
        'Las reglas deben cumplir: exacto ≥ diferencia ≥ resultado ≥ 0.',
      );
      return;
    }

    createPool.mutate(
      {
        name: trimmedName,
        competitionId: poolMode === 'official' ? selectedCompetitionId : null,
        isCustom: poolMode === 'custom',
        customCompetitionName:
          poolMode === 'custom'
            ? customCompetitionName.trim() || trimmedName
            : null,
        exactPoints: exact,
        differencePoints: diff,
        outcomePoints: outcome,
      },
      {
        onSuccess: (created) => onCreated(created.id),
      },
    );
  }

  return (
    <Card as="section" aria-labelledby="create-pool-title">
      <h2 id="create-pool-title" className={styles.formTitle}>
        Nueva quiniela
      </h2>

      {isLoadingCompetitions ? (
        <LoadingState label="Cargando competiciones activas..." />
      ) : (
        <form noValidate onSubmit={handleSubmit} className={styles.form}>
          {(validationError || serverError) && (
            <Alert
              tone="danger"
              title={serverError?.title ?? 'Revisa los datos'}
            >
              {validationError ?? serverError?.description}
            </Alert>
          )}

          <div className={styles.fieldGroup}>
            <label htmlFor="pool-mode" className={styles.label}>
              Tipo de quiniela
            </label>
            <select
              id="pool-mode"
              className={styles.select}
              value={poolMode}
              onChange={(event) =>
                setPoolMode(event.target.value as 'official' | 'custom')
              }
            >
              <option value="official">Competición oficial</option>
              <option value="custom">Quiniela libre (partidos propios)</option>
            </select>
          </div>

          <TextField
            label="Nombre de la quiniela"
            placeholder="Ej. Quiniela de la oficina"
            maxLength={100}
            value={name}
            onChange={(event) => setName(event.target.value)}
          />

          {poolMode === 'custom' ? (
            <TextField
              label="Nombre de tu competición privada (opcional)"
              placeholder="Ej. Torneo interno"
              maxLength={120}
              value={customCompetitionName}
              onChange={(event) => setCustomCompetitionName(event.target.value)}
            />
          ) : competitions.length === 0 ? (
            <Alert
              tone="warning"
              title="No hay competiciones oficiales activas"
            >
              Puedes cambiar a &ldquo;Quiniela libre&rdquo; para cargar tus
              propios equipos y partidos.
            </Alert>
          ) : (
            <div className={styles.fieldGroup}>
              <label htmlFor="pool-competition" className={styles.label}>
                Competición
              </label>
              <select
                id="pool-competition"
                className={styles.select}
                value={selectedCompetitionId}
                onChange={(event) => setCompetitionId(event.target.value)}
              >
                {competitions.map((comp) => (
                  <option key={comp.id} value={comp.id}>
                    {comp.name} · {comp.season}
                  </option>
                ))}
              </select>
            </div>
          )}

          <div className={styles.rulesRow}>
            <TextField
              label="Puntos por exacto"
              inputMode="numeric"
              value={exactPoints}
              onChange={(event) => setExactPoints(event.target.value)}
            />
            <TextField
              label="Puntos por diferencia"
              inputMode="numeric"
              value={differencePoints}
              onChange={(event) => setDifferencePoints(event.target.value)}
            />
            <TextField
              label="Puntos por resultado"
              inputMode="numeric"
              value={outcomePoints}
              onChange={(event) => setOutcomePoints(event.target.value)}
            />
          </div>

          <p className={styles.poolMeta}>
            Las reglas de puntaje quedan fijas después de crear la quiniela.
          </p>

          <div className={styles.formActions}>
            <Button
              type="submit"
              variant="secondary"
              isLoading={createPool.isPending}
            >
              Crear quiniela
            </Button>
            <Button
              type="button"
              variant="secondary"
              disabled={createPool.isPending}
              onClick={onCancel}
            >
              Cancelar
            </Button>
          </div>
        </form>
      )}
    </Card>
  );
}
