import { useId, useState, type FormEvent } from 'react';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TeamBadge } from '../components/TeamBadge';
import { TextField } from '../components/TextField';
import { Toast } from '../components/Toast';
import {
  formatMatchKickoff,
  fromDateTimeLocalToUtcIso,
} from '../lib/formatDate';
import {
  useAttachGlobalTeam,
  useChangeCustomMatchStatus,
  useCreateCustomMatch,
  useCreateCustomMatchday,
  useCreatePrivateTeam,
  useCustomPoolCatalog,
  useDeleteCustomMatch,
  useSetCustomMatchResult,
} from './poolsApi';
import styles from './PoolCustomSection.module.css';

type PoolCustomSectionProps = {
  poolId: string;
};

export function PoolCustomSection({ poolId }: PoolCustomSectionProps) {
  const catalogQuery = useCustomPoolCatalog(poolId);
  const attachGlobal = useAttachGlobalTeam(poolId);
  const createPrivate = useCreatePrivateTeam(poolId);
  const createMatchday = useCreateCustomMatchday(poolId);
  const createMatch = useCreateCustomMatch(poolId);
  const deleteMatch = useDeleteCustomMatch(poolId);
  const setCustomResult = useSetCustomMatchResult(poolId);
  const changeCustomStatus = useChangeCustomMatchStatus(poolId);

  const globalSelectId = useId();
  const matchdaySelectId = useId();
  const homeSelectId = useId();
  const awaySelectId = useId();
  const kickoffId = useId();

  const [selectedGlobalTeamId, setSelectedGlobalTeamId] = useState('');
  const [privateName, setPrivateName] = useState('');
  const [privateCode, setPrivateCode] = useState('');
  const [privateColor, setPrivateColor] = useState('#0C2256');
  const [matchdayId, setMatchdayId] = useState('');
  const [homeTeamId, setHomeTeamId] = useState('');
  const [awayTeamId, setAwayTeamId] = useState('');
  const [kickoffLocal, setKickoffLocal] = useState('');
  const [editingResultId, setEditingResultId] = useState<string | null>(null);
  const [homeScoreInput, setHomeScoreInput] = useState('0');
  const [awayScoreInput, setAwayScoreInput] = useState('0');
  const [feedback, setFeedback] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  if (catalogQuery.isPending) {
    return <LoadingState label="Cargando equipos y partidos propios..." />;
  }

  if (catalogQuery.isError || !catalogQuery.data) {
    return (
      <ErrorState
        error={
          catalogQuery.error ??
          new Error('No pudimos cargar la gestión de la quiniela libre.')
        }
        onRetry={() => void catalogQuery.refetch()}
      />
    );
  }

  const { enrolledTeams, availableGlobalTeams, matchdays, matches } =
    catalogQuery.data;

  const activeGlobalTeamId =
    selectedGlobalTeamId || (availableGlobalTeams[0]?.id ?? '');
  const activeMatchdayId = matchdayId || (matchdays[0]?.id ?? '');

  function handleAttachGlobal() {
    if (!activeGlobalTeamId) {
      return;
    }
    setFeedback(null);
    setErrorMessage(null);
    attachGlobal.mutate(activeGlobalTeamId, {
      onSuccess: (team) => {
        setSelectedGlobalTeamId('');
        setFeedback(`Se agregó "${team.name}" del catálogo global.`);
      },
      onError: (err) => setErrorMessage(getErrorMessage(err).description),
    });
  }

  function handleCreatePrivateTeam(e: FormEvent) {
    e.preventDefault();
    setFeedback(null);
    setErrorMessage(null);
    createPrivate.mutate(
      {
        name: privateName.trim(),
        code: privateCode.trim().toUpperCase(),
        color: privateColor.trim().toUpperCase(),
      },
      {
        onSuccess: (team) => {
          setPrivateName('');
          setPrivateCode('');
          setFeedback(
            `Equipo privado "${team.name}" creado solo para esta quiniela.`,
          );
        },
        onError: (err) => setErrorMessage(getErrorMessage(err).description),
      },
    );
  }

  function handleCreateMatch(e: FormEvent) {
    e.preventDefault();
    setFeedback(null);
    setErrorMessage(null);
    const kickoffIso = fromDateTimeLocalToUtcIso(kickoffLocal);
    if (!activeMatchdayId || !homeTeamId || !awayTeamId || !kickoffIso) {
      setErrorMessage('Completa jornada, local, visitante y fecha/hora.');
      return;
    }
    createMatch.mutate(
      {
        matchdayId: activeMatchdayId,
        homeTeamId,
        awayTeamId,
        kickoffAt: kickoffIso,
      },
      {
        onSuccess: () => {
          setHomeTeamId('');
          setAwayTeamId('');
          setKickoffLocal('');
          setFeedback('Partido agregado a la quiniela libre.');
        },
        onError: (err) => setErrorMessage(getErrorMessage(err).description),
      },
    );
  }

  return (
    <div className={styles.section}>
      {feedback && (
        <Toast
          title="Listo"
          description={feedback}
          onClose={() => setFeedback(null)}
        />
      )}
      {errorMessage && (
        <Alert tone="danger" title="No pudimos completar la acción">
          {errorMessage}
        </Alert>
      )}

      <Card as="section" aria-label="Equipos de la quiniela libre">
        <div className={styles.cardBody}>
          <h2 className={styles.title}>
            Equipos de esta quiniela ({enrolledTeams.length})
          </h2>

          {enrolledTeams.length > 0 && (
            <ul className={styles.teamChips}>
              {enrolledTeams.map((team) => (
                <li key={team.id} className={styles.teamChip}>
                  <TeamBadge
                    code={team.code}
                    color={team.color}
                    crestUrl={team.crestUrl}
                  />
                  <span>
                    {team.name} ({team.code})
                  </span>
                  {team.isPrivate && (
                    <span className={styles.privateBadge}>Propio</span>
                  )}
                </li>
              ))}
            </ul>
          )}

          {availableGlobalTeams.length > 0 && (
            <div className={styles.inlineRow}>
              <div className={styles.field}>
                <label htmlFor={globalSelectId} className={styles.label}>
                  Usar equipo existente del catálogo global
                </label>
                <select
                  id={globalSelectId}
                  className={styles.select}
                  value={activeGlobalTeamId}
                  onChange={(e) => setSelectedGlobalTeamId(e.target.value)}
                >
                  {availableGlobalTeams.map((team) => (
                    <option key={team.id} value={team.id}>
                      {team.name} ({team.code})
                    </option>
                  ))}
                </select>
              </div>
              <Button
                variant="secondary"
                isLoading={attachGlobal.isPending}
                onClick={handleAttachGlobal}
              >
                Agregar equipo existente
              </Button>
            </div>
          )}

          <form onSubmit={handleCreatePrivateTeam} className={styles.inlineRow}>
            <div className={styles.field}>
              <TextField
                label="O crear equipo privado"
                placeholder="Ej. Equipo Oficina A"
                value={privateName}
                onChange={(e) => setPrivateName(e.target.value)}
              />
            </div>
            <div className={styles.codeField}>
              <TextField
                label="Código"
                placeholder="OFA"
                maxLength={5}
                value={privateCode}
                onChange={(e) => setPrivateCode(e.target.value.toUpperCase())}
              />
            </div>
            <div className={styles.codeField}>
              <TextField
                label="Color"
                placeholder="#0C2256"
                maxLength={7}
                value={privateColor}
                onChange={(e) => setPrivateColor(e.target.value)}
              />
            </div>
            <Button
              type="submit"
              variant="secondary"
              isLoading={createPrivate.isPending}
            >
              Crear equipo propio
            </Button>
          </form>
        </div>
      </Card>

      <Card as="section" aria-label="Jornadas y partidos propios">
        <div className={styles.cardBody}>
          <div className={styles.headerRow}>
            <h2 className={styles.title}>
              Jornadas ({matchdays.length}) y partidos ({matches.length})
            </h2>
            <Button
              variant="secondary"
              isLoading={createMatchday.isPending}
              onClick={() => {
                setFeedback(null);
                setErrorMessage(null);
                createMatchday.mutate(
                  { isSpecial: false },
                  {
                    onSuccess: () => setFeedback('Nueva jornada creada.'),
                    onError: (err) =>
                      setErrorMessage(getErrorMessage(err).description),
                  },
                );
              }}
            >
              Agregar jornada
            </Button>
          </div>

          {matchdays.length > 0 && enrolledTeams.length >= 2 && (
            <form onSubmit={handleCreateMatch} className={styles.inlineRow}>
              <div className={styles.field}>
                <label htmlFor={matchdaySelectId} className={styles.label}>
                  Jornada
                </label>
                <select
                  id={matchdaySelectId}
                  className={styles.select}
                  value={activeMatchdayId}
                  onChange={(e) => setMatchdayId(e.target.value)}
                >
                  {matchdays.map((md) => (
                    <option key={md.id} value={md.id}>
                      {md.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className={styles.field}>
                <label htmlFor={homeSelectId} className={styles.label}>
                  Local
                </label>
                <select
                  id={homeSelectId}
                  className={styles.select}
                  value={homeTeamId}
                  onChange={(e) => setHomeTeamId(e.target.value)}
                >
                  <option value="">Selecciona local</option>
                  {enrolledTeams.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.name} ({t.code})
                    </option>
                  ))}
                </select>
              </div>
              <div className={styles.field}>
                <label htmlFor={awaySelectId} className={styles.label}>
                  Visitante
                </label>
                <select
                  id={awaySelectId}
                  className={styles.select}
                  value={awayTeamId}
                  onChange={(e) => setAwayTeamId(e.target.value)}
                >
                  <option value="">Selecciona visitante</option>
                  {enrolledTeams.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.name} ({t.code})
                    </option>
                  ))}
                </select>
              </div>
              <div className={styles.field}>
                <label htmlFor={kickoffId} className={styles.label}>
                  Fecha y hora
                </label>
                <input
                  id={kickoffId}
                  type="datetime-local"
                  className={styles.select}
                  value={kickoffLocal}
                  onChange={(e) => setKickoffLocal(e.target.value)}
                />
              </div>
              <Button
                type="submit"
                variant="primary"
                isLoading={createMatch.isPending}
              >
                Agregar partido
              </Button>
            </form>
          )}

          {matches.length === 0 ? (
            <EmptyState
              title="Sin partidos todavía"
              description="Agrega al menos dos equipos, crea una jornada y carga tus primeros partidos."
            />
          ) : (
            <ul className={styles.matchList}>
              {matches.map((m) => (
                <li key={m.id} className={styles.matchRow}>
                  <div className={styles.matchInfo}>
                    <strong>
                      {m.homeTeamName} vs {m.awayTeamName}
                    </strong>
                    <span className={styles.matchMeta}>
                      {formatMatchKickoff(m.kickoffAt)} · {m.status}
                      {m.homeScore !== null && m.awayScore !== null
                        ? ` · ${m.homeScore}-${m.awayScore}`
                        : ''}
                    </span>
                  </div>
                  <div className={styles.rowActions}>
                    {m.status !== 'Cancelled' && (
                      <Button
                        variant="secondary"
                        onClick={() => {
                          setEditingResultId(
                            editingResultId === m.id ? null : m.id,
                          );
                          setHomeScoreInput(String(m.homeScore ?? 0));
                          setAwayScoreInput(String(m.awayScore ?? 0));
                        }}
                      >
                        {m.homeScore !== null
                          ? 'Corregir marcador'
                          : 'Resultado'}
                      </Button>
                    )}
                    {m.status !== 'Cancelled' && m.status !== 'Finished' && (
                      <Button
                        variant="secondary"
                        isLoading={changeCustomStatus.isPending}
                        onClick={() => {
                          setFeedback(null);
                          setErrorMessage(null);
                          changeCustomStatus.mutate(
                            {
                              matchId: m.id,
                              action: 'Cancel',
                              version: m.version,
                            },
                            {
                              onSuccess: () =>
                                setFeedback('Partido marcado como cancelado.'),
                              onError: (err) =>
                                setErrorMessage(
                                  getErrorMessage(err).description,
                                ),
                            },
                          );
                        }}
                      >
                        Cancelar
                      </Button>
                    )}
                    {m.canEditTeamsOrDelete && (
                      <Button
                        variant="secondary"
                        isLoading={deleteMatch.isPending}
                        onClick={() => deleteMatch.mutate(m.id)}
                      >
                        Eliminar
                      </Button>
                    )}
                  </div>
                  {editingResultId === m.id && (
                    <form
                      className={styles.resultForm}
                      onSubmit={(e) => {
                        e.preventDefault();
                        setFeedback(null);
                        setErrorMessage(null);
                        setCustomResult.mutate(
                          {
                            matchId: m.id,
                            homeScore: Number.parseInt(homeScoreInput, 10) || 0,
                            awayScore: Number.parseInt(awayScoreInput, 10) || 0,
                            version: m.version,
                          },
                          {
                            onSuccess: () => {
                              setEditingResultId(null);
                              setFeedback(
                                'Resultado guardado y puntos recalculados.',
                              );
                            },
                            onError: (err) =>
                              setErrorMessage(getErrorMessage(err).description),
                          },
                        );
                      }}
                    >
                      <input
                        type="number"
                        min={0}
                        max={20}
                        className={styles.scoreInput}
                        aria-label={`Goles de ${m.homeTeamName}`}
                        value={homeScoreInput}
                        onChange={(e) => setHomeScoreInput(e.target.value)}
                      />
                      <span>-</span>
                      <input
                        type="number"
                        min={0}
                        max={20}
                        className={styles.scoreInput}
                        aria-label={`Goles de ${m.awayTeamName}`}
                        value={awayScoreInput}
                        onChange={(e) => setAwayScoreInput(e.target.value)}
                      />
                      <Button
                        type="submit"
                        variant="primary"
                        isLoading={setCustomResult.isPending}
                      >
                        Guardar
                      </Button>
                    </form>
                  )}
                </li>
              ))}
            </ul>
          )}
        </div>
      </Card>
    </div>
  );
}
