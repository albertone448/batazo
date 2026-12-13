import { useState, type FormEvent } from 'react';
import type { MatchStatus } from '../admin/matchesApi';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TeamBadge } from '../components/TeamBadge';
import { Toast } from '../components/Toast';
import { formatMatchKickoff } from '../lib/formatDate';
import {
  useMatchPredictions,
  usePoolMatches,
  useSavePredictionsBatch,
  type PoolMatchItem,
  type PredictionInput,
} from './predictionsApi';
import styles from './PoolPredictionsSection.module.css';

const STATUS_META: Record<MatchStatus, { label: string; toneClass: string }> = {
  Scheduled: { label: 'Programado', toneClass: styles.statusInfo },
  InPlay: { label: 'En juego', toneClass: styles.statusWarning },
  Finished: { label: 'Finalizado', toneClass: styles.statusSuccess },
  Suspended: { label: 'Suspendido', toneClass: styles.statusWarning },
  Cancelled: { label: 'Cancelado', toneClass: styles.statusDanger },
};

type DraftGoals = {
  home: string;
  away: string;
};

type PoolPredictionsSectionProps = {
  poolId: string;
};

export function PoolPredictionsSection({
  poolId,
}: PoolPredictionsSectionProps) {
  const query = usePoolMatches(poolId);
  const saveBatch = useSavePredictionsBatch(poolId);

  const [selectedMatchdayId, setSelectedMatchdayId] = useState<string | null>(
    null,
  );
  const [drafts, setDrafts] = useState<Record<string, DraftGoals>>({});
  const [matchErrors, setMatchErrors] = useState<Record<string, string>>({});
  const [expandedMatchIds, setExpandedMatchIds] = useState<
    Record<string, boolean>
  >({});
  const [feedback, setFeedback] = useState<{
    tone: 'success' | 'warning' | 'danger';
    title: string;
    description: string;
  } | null>(null);

  if (query.isPending) {
    return <LoadingState label="Cargando partidos de la competición..." />;
  }

  if (query.isError || !query.data) {
    return (
      <ErrorState
        error={query.error ?? new Error('No pudimos cargar los partidos.')}
        onRetry={() => void query.refetch()}
      />
    );
  }

  const { matchdays, matches, defaultMatchdayId } = query.data;

  if (matchdays.length === 0) {
    return (
      <Card>
        <EmptyState
          title="Todavía no hay jornadas cargadas"
          description="Cuando el administrador cargue las jornadas y partidos de esta competición, aparecerán aquí para pronosticar."
        />
      </Card>
    );
  }

  const activeMatchdayId =
    selectedMatchdayId && matchdays.some((md) => md.id === selectedMatchdayId)
      ? selectedMatchdayId
      : (defaultMatchdayId ?? matchdays[0].id);

  const activeIndex = matchdays.findIndex((md) => md.id === activeMatchdayId);
  const activeMatchday = matchdays[activeIndex];
  const visibleMatches = matches.filter(
    (m) => m.matchdayId === activeMatchdayId,
  );
  const hasOpenMatches = visibleMatches.some((m) => m.isOpen);

  function getDraftFor(match: PoolMatchItem): DraftGoals {
    const existing = drafts[match.id];
    if (existing) {
      return existing;
    }
    if (match.myPrediction) {
      return {
        home: String(match.myPrediction.homeGoals),
        away: String(match.myPrediction.awayGoals),
      };
    }
    return { home: '', away: '' };
  }

  function updateGoal(
    match: PoolMatchItem,
    side: 'home' | 'away',
    rawValue: string,
  ) {
    const sanitized = rawValue.replace(/\D/g, '').slice(0, 2);
    const current = getDraftFor(match);
    setDrafts((prev) => ({
      ...prev,
      [match.id]: { ...current, [side]: sanitized },
    }));
    if (matchErrors[match.id]) {
      setMatchErrors((prev) => {
        const next = { ...prev };
        delete next[match.id];
        return next;
      });
    }
    if (feedback) {
      setFeedback(null);
    }
  }

  function handleSaveMatchday(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFeedback(null);

    const nextErrors: Record<string, string> = {};
    const payload: PredictionInput[] = [];

    for (const match of visibleMatches) {
      if (!match.isOpen) {
        continue;
      }

      const draft = getDraftFor(match);
      const hasHome = draft.home.trim().length > 0;
      const hasAway = draft.away.trim().length > 0;

      if (!hasHome && !hasAway) {
        continue;
      }

      if (!hasHome || !hasAway) {
        nextErrors[match.id] =
          'Completa los goles de ambos equipos para guardar este pronóstico.';
        continue;
      }

      const homeGoals = Number.parseInt(draft.home, 10);
      const awayGoals = Number.parseInt(draft.away, 10);
      if (
        Number.isNaN(homeGoals) ||
        Number.isNaN(awayGoals) ||
        homeGoals < 0 ||
        homeGoals > 20 ||
        awayGoals < 0 ||
        awayGoals > 20
      ) {
        nextErrors[match.id] = 'Los goles deben estar entre 0 y 20.';
        continue;
      }

      payload.push({ matchId: match.id, homeGoals, awayGoals });
    }

    setMatchErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      return;
    }

    if (payload.length === 0) {
      setFeedback({
        tone: 'warning',
        title: 'No hay pronósticos para guardar',
        description:
          'Completa al menos un marcador abierto en esta jornada antes de guardar.',
      });
      return;
    }

    const matchNameById = new Map(
      visibleMatches.map((m) => [
        m.id,
        `${m.homeTeamName} vs ${m.awayTeamName}`,
      ]),
    );

    saveBatch.mutate(payload, {
      onSuccess: (result) => {
        setDrafts((prev) => {
          const next = { ...prev };
          for (const item of result.saved) {
            delete next[item.matchId];
          }
          return next;
        });

        if (result.closedMatchIds.length > 0) {
          const closedNames = result.closedMatchIds
            .map((id) => matchNameById.get(id) ?? 'Partido cerrado')
            .join(', ');
          setFeedback({
            tone: 'warning',
            title: 'Algunos partidos cerraron antes de guardar',
            description: `Se guardaron ${result.saved.length} pronósticos. No se pudieron guardar porque ya cerraron: ${closedNames}.`,
          });
        } else {
          setFeedback({
            tone: 'success',
            title: 'Pronósticos guardados',
            description:
              result.saved.length === 1
                ? `Se guardó 1 pronóstico en ${activeMatchday.name}.`
                : `Se guardaron ${result.saved.length} pronósticos en ${activeMatchday.name}.`,
          });
        }
      },
      onError: (err) => {
        const parsed = getErrorMessage(err);
        setFeedback({
          tone: 'danger',
          title: parsed.title,
          description: parsed.description,
        });
      },
    });
  }

  return (
    <div className={styles.section}>
      <Card as="section" aria-label="Navegación de jornadas">
        <div className={styles.matchdayBar}>
          <button
            type="button"
            className={styles.arrowButton}
            aria-label="Jornada anterior"
            disabled={activeIndex <= 0}
            onClick={() => {
              setSelectedMatchdayId(matchdays[activeIndex - 1].id);
              setFeedback(null);
            }}
          >
            ←
          </button>

          <select
            aria-label="Seleccionar jornada"
            className={styles.select}
            value={activeMatchdayId}
            onChange={(event) => {
              setSelectedMatchdayId(event.target.value);
              setFeedback(null);
            }}
          >
            {matchdays.map((md) => (
              <option key={md.id} value={md.id}>
                {md.name} ({md.matchCount})
              </option>
            ))}
          </select>

          <button
            type="button"
            className={styles.arrowButton}
            aria-label="Jornada siguiente"
            disabled={activeIndex >= matchdays.length - 1}
            onClick={() => {
              setSelectedMatchdayId(matchdays[activeIndex + 1].id);
              setFeedback(null);
            }}
          >
            →
          </button>
        </div>
      </Card>

      {feedback && feedback.tone === 'success' && (
        <Toast
          title={feedback.title}
          description={feedback.description}
          onClose={() => setFeedback(null)}
        />
      )}

      {feedback && feedback.tone !== 'success' && (
        <Alert tone={feedback.tone} title={feedback.title}>
          {feedback.description}
        </Alert>
      )}

      {visibleMatches.length === 0 ? (
        <Card>
          <EmptyState
            title={`Sin partidos en ${activeMatchday.name}`}
            description="Todavía no hay partidos programados para esta jornada."
          />
        </Card>
      ) : (
        <form
          noValidate
          onSubmit={handleSaveMatchday}
          className={styles.section}
        >
          <ul className={styles.matchList}>
            {visibleMatches.map((match) => {
              const statusInfo = STATUS_META[match.status];
              const draft = getDraftFor(match);
              const errorText = matchErrors[match.id];
              const hasRealScore =
                match.homeScore !== null && match.awayScore !== null;

              return (
                <li key={match.id} className={styles.matchCard}>
                  <div className={styles.matchMeta}>
                    <span className={styles.kickoff}>
                      {formatMatchKickoff(match.kickoffAt)}
                    </span>
                    <span
                      className={[styles.statusBadge, statusInfo.toneClass]
                        .filter(Boolean)
                        .join(' ')}
                    >
                      {match.isOpen ? 'Abierto' : statusInfo.label}
                    </span>
                  </div>

                  <p className={styles.mobileMatchup}>
                    {match.homeTeamName} vs {match.awayTeamName}
                  </p>

                  <div className={styles.matchBody}>
                    <div className={styles.teamHome}>
                      <span className={styles.teamName}>
                        {match.homeTeamName}
                      </span>
                      <TeamBadge
                        code={match.homeTeamCode}
                        color={match.homeTeamColor}
                      />
                    </div>

                    {match.isOpen ? (
                      <div className={styles.scoreInputs}>
                        <input
                          type="text"
                          inputMode="numeric"
                          pattern="[0-9]*"
                          maxLength={2}
                          className={styles.goalInput}
                          aria-label={`Goles de ${match.homeTeamName}`}
                          value={draft.home}
                          onChange={(e) =>
                            updateGoal(match, 'home', e.target.value)
                          }
                        />
                        <span className={styles.separator} aria-hidden="true">
                          -
                        </span>
                        <input
                          type="text"
                          inputMode="numeric"
                          pattern="[0-9]*"
                          maxLength={2}
                          className={styles.goalInput}
                          aria-label={`Goles de ${match.awayTeamName}`}
                          value={draft.away}
                          onChange={(e) =>
                            updateGoal(match, 'away', e.target.value)
                          }
                        />
                      </div>
                    ) : (
                      <span className={styles.closedScore}>
                        {hasRealScore
                          ? `${match.homeScore} - ${match.awayScore}`
                          : 'Cerrado'}
                      </span>
                    )}

                    <div className={styles.teamAway}>
                      <TeamBadge
                        code={match.awayTeamCode}
                        color={match.awayTeamColor}
                      />
                      <span className={styles.teamName}>
                        {match.awayTeamName}
                      </span>
                    </div>
                  </div>

                  {errorText && (
                    <p className={styles.inlineError}>{errorText}</p>
                  )}

                  <div className={styles.matchFooter}>
                    {match.myPrediction ? (
                      <span>
                        Tu pronóstico: {match.myPrediction.homeGoals} -{' '}
                        {match.myPrediction.awayGoals}
                        {match.myPrediction.points !== null
                          ? ` · ${match.myPrediction.points} pts`
                          : ''}
                      </span>
                    ) : (
                      <span>
                        {match.isOpen
                          ? 'Sin pronóstico guardado'
                          : 'No registraste pronóstico'}
                      </span>
                    )}

                    {match.canViewOthers && (
                      <Button
                        type="button"
                        variant="secondary"
                        onClick={() =>
                          setExpandedMatchIds((prev) => ({
                            ...prev,
                            [match.id]: !prev[match.id],
                          }))
                        }
                      >
                        {expandedMatchIds[match.id]
                          ? 'Ocultar pronósticos'
                          : 'Ver pronósticos del grupo'}
                      </Button>
                    )}
                  </div>

                  {match.canViewOthers && expandedMatchIds[match.id] && (
                    <OthersPredictionsPanel
                      poolId={poolId}
                      matchId={match.id}
                    />
                  )}
                </li>
              );
            })}
          </ul>

          {hasOpenMatches && (
            <div className={styles.saveBar}>
              <Button
                type="submit"
                variant="primary"
                isLoading={saveBatch.isPending}
              >
                Guardar pronósticos
              </Button>
            </div>
          )}
        </form>
      )}
    </div>
  );
}

function OthersPredictionsPanel({
  poolId,
  matchId,
}: {
  poolId: string;
  matchId: string;
}) {
  const query = useMatchPredictions(poolId, matchId, true);

  if (query.isPending) {
    return (
      <div className={styles.othersPanel}>
        <LoadingState label="Cargando pronósticos del grupo..." />
      </div>
    );
  }

  if (query.isError || !query.data) {
    return (
      <div className={styles.othersPanel}>
        <ErrorState
          error={
            query.error ??
            new Error('No pudimos cargar los pronósticos del grupo.')
          }
          onRetry={() => void query.refetch()}
        />
      </div>
    );
  }

  if (query.data.length === 0) {
    return (
      <div className={styles.othersPanel}>
        <span className={styles.kickoff}>
          Nadie registró pronóstico para este partido.
        </span>
      </div>
    );
  }

  return (
    <div className={styles.othersPanel}>
      <ul className={styles.othersList}>
        {query.data.map((item) => (
          <li
            key={item.userId}
            className={[
              styles.othersRow,
              item.isCurrentUser && styles.othersRowSelf,
            ]
              .filter(Boolean)
              .join(' ')}
          >
            <span>
              {item.username}
              {item.isCurrentUser ? ' (Tú)' : ''}
            </span>
            <span className={styles.othersScore}>
              {item.homeGoals} - {item.awayGoals}
              {item.points !== null ? ` · ${item.points} pts` : ''}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
