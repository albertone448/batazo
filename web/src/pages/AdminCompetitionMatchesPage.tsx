import { useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router';
import {
  useAdminCompetitionMatches,
  useChangeMatchStatus,
  useCreateMatch,
  useCreateMatchday,
  useDeleteMatch,
  useSetMatchResult,
  useUpdateMatch,
  type AdminCompetitionTeamOption,
  type AdminMatchItem,
  type AdminMatchdayItem,
  type MatchStatus,
} from '../admin/matchesApi';
import { MatchCsvImportPanel } from '../admin/MatchCsvImportPanel';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TeamBadge } from '../components/TeamBadge';
import { TextField } from '../components/TextField';
import {
  formatMatchKickoff,
  fromDateTimeLocalToUtcIso,
  toDateTimeLocalValue,
} from '../lib/formatDate';
import styles from './AdminCompetitionMatchesPage.module.css';

const STATUS_META: Record<MatchStatus, { label: string; toneClass: string }> = {
  Scheduled: { label: 'Programado', toneClass: styles.statusInfo },
  InPlay: { label: 'En juego', toneClass: styles.statusWarning },
  Finished: { label: 'Finalizado', toneClass: styles.statusSuccess },
  Suspended: { label: 'Suspendido', toneClass: styles.statusWarning },
  Cancelled: { label: 'Cancelado', toneClass: styles.statusDanger },
};

type MatchFormState = {
  matchdayId: string;
  homeTeamId: string;
  awayTeamId: string;
  kickoffLocal: string;
};

type MatchFormErrors = Partial<Record<keyof MatchFormState, string>>;

function validateMatchForm(values: MatchFormState): MatchFormErrors {
  const errors: MatchFormErrors = {};
  if (!values.matchdayId) {
    errors.matchdayId = 'Selecciona una jornada.';
  }
  if (!values.homeTeamId) {
    errors.homeTeamId = 'Selecciona el equipo local.';
  }
  if (!values.awayTeamId) {
    errors.awayTeamId = 'Selecciona el equipo visitante.';
  } else if (values.homeTeamId && values.homeTeamId === values.awayTeamId) {
    errors.awayTeamId = 'El equipo visitante debe ser distinto al local.';
  }
  if (!values.kickoffLocal || !fromDateTimeLocalToUtcIso(values.kickoffLocal)) {
    errors.kickoffLocal = 'Indica una fecha y hora válidas.';
  }
  return errors;
}

export function AdminCompetitionMatchesPage() {
  const { competitionId } = useParams<{ competitionId: string }>();
  const query = useAdminCompetitionMatches(competitionId);
  const createMatchday = useCreateMatchday(competitionId ?? '');
  const createMatch = useCreateMatch(competitionId ?? '');
  const updateMatch = useUpdateMatch(competitionId ?? '');
  const deleteMatch = useDeleteMatch(competitionId ?? '');
  const setMatchResult = useSetMatchResult(competitionId ?? '');
  const changeMatchStatus = useChangeMatchStatus(competitionId ?? '');

  const [selectedMatchdayId, setSelectedMatchdayId] = useState<string | null>(
    null,
  );
  const [showSpecialForm, setShowSpecialForm] = useState(false);
  const [specialName, setSpecialName] = useState('');
  const [specialError, setSpecialError] = useState<string | null>(null);

  const [formMode, setFormMode] = useState<'closed' | 'create' | 'edit'>(
    'closed',
  );
  const [showCsvImport, setShowCsvImport] = useState(false);
  const [editingMatch, setEditingMatch] = useState<AdminMatchItem | null>(null);
  const [resultMatch, setResultMatch] = useState<AdminMatchItem | null>(null);
  const [statusMatch, setStatusMatch] = useState<AdminMatchItem | null>(null);
  const [deletingMatch, setDeletingMatch] = useState<AdminMatchItem | null>(
    null,
  );
  const [actionError, setActionError] = useState<string | null>(null);

  if (query.isPending) {
    return <LoadingState label="Cargando partidos de la competición..." />;
  }

  if (query.isError || !query.data || !competitionId) {
    return (
      <ErrorState
        error={query.error ?? new Error('No pudimos cargar la competición.')}
        onRetry={() => void query.refetch()}
      />
    );
  }

  const { competition, teams, matchdays, matches, defaultMatchdayId } =
    query.data;

  const activeMatchdayId =
    selectedMatchdayId && matchdays.some((m) => m.id === selectedMatchdayId)
      ? selectedMatchdayId
      : (defaultMatchdayId ?? matchdays[0]?.id ?? null);

  const activeIndex = matchdays.findIndex((m) => m.id === activeMatchdayId);
  const activeMatchday = activeIndex >= 0 ? matchdays[activeIndex] : null;
  const visibleMatches = activeMatchdayId
    ? matches.filter((m) => m.matchdayId === activeMatchdayId)
    : [];

  const hasEnoughTeams = teams.length >= 2;

  function handleAddNumberedMatchday() {
    setActionError(null);
    createMatchday.mutate(
      { isSpecial: false },
      {
        onSuccess: (created) => {
          setSelectedMatchdayId(created.id);
        },
        onError: (err) => setActionError(getErrorMessage(err).description),
      },
    );
  }

  function handleAddSpecialMatchday(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmed = specialName.trim();
    if (!trimmed) {
      setSpecialError('Escribe el nombre de la jornada especial.');
      return;
    }
    if (trimmed.length > 60) {
      setSpecialError('El nombre no puede tener más de 60 caracteres.');
      return;
    }

    setSpecialError(null);
    setActionError(null);
    createMatchday.mutate(
      { isSpecial: true, name: trimmed },
      {
        onSuccess: (created) => {
          setSelectedMatchdayId(created.id);
          setSpecialName('');
          setShowSpecialForm(false);
        },
        onError: (err) => setSpecialError(getErrorMessage(err).description),
      },
    );
  }

  function handleOpenCreateMatch() {
    setActionError(null);
    setEditingMatch(null);
    setFormMode('create');
  }

  function handleOpenEditMatch(match: AdminMatchItem) {
    setActionError(null);
    setEditingMatch(match);
    setFormMode('edit');
  }

  function handleConfirmDelete() {
    if (!deletingMatch) {
      return;
    }
    setActionError(null);
    deleteMatch.mutate(deletingMatch.id, {
      onSuccess: () => setDeletingMatch(null),
      onError: (err) => {
        setDeletingMatch(null);
        setActionError(getErrorMessage(err).description);
      },
    });
  }

  const deleteDescription =
    deletingMatch && deletingMatch.predictionCount > 0
      ? `Este partido tiene ${deletingMatch.predictionCount} pronósticos registrados que también se eliminarán. ¿Seguro que quieres eliminarlo?`
      : 'El partido se eliminará de forma permanente de esta jornada.';

  return (
    <div className={styles.page}>
      <Link to="/administracion" className={styles.backLink}>
        ← Volver a competiciones
      </Link>

      <header className={styles.header}>
        <div className={styles.headerInfo}>
          <h1 className={styles.title}>{competition.name}</h1>
          <p className={styles.subtitle}>
            {competition.season} ·{' '}
            {competition.source === 'Manual' ? 'Manual' : 'Automática'} ·{' '}
            {teams.length} equipos · {matchdays.length} jornadas
          </p>
        </div>

        <div className={styles.headerActions}>
          {competition.source === 'Manual' && !competition.isArchived && (
            <Button
              variant="secondary"
              disabled={!hasEnoughTeams}
              onClick={() => {
                setShowCsvImport((prev) => !prev);
                setFormMode('closed');
              }}
            >
              Importar CSV
            </Button>
          )}
          {matchdays.length > 0 ? (
            <Button
              variant="primary"
              disabled={!hasEnoughTeams}
              onClick={handleOpenCreateMatch}
            >
              Agregar partido
            </Button>
          ) : (
            <Button
              variant="primary"
              isLoading={createMatchday.isPending}
              onClick={handleAddNumberedMatchday}
            >
              Crear Jornada 1
            </Button>
          )}
        </div>
      </header>

      {showCsvImport && competitionId && (
        <MatchCsvImportPanel
          competitionId={competitionId}
          matchdays={matchdays}
          defaultMatchdayId={activeMatchdayId}
          onImported={(newMatchdayId) => {
            setSelectedMatchdayId(newMatchdayId);
            setShowCsvImport(false);
          }}
          onClose={() => setShowCsvImport(false)}
        />
      )}

      {!hasEnoughTeams && (
        <Alert tone="warning" title="Faltan equipos en esta competición">
          Necesitas al menos dos equipos inscritos para crear partidos.
          Agrégalos desde la pestaña de competiciones.
        </Alert>
      )}

      {actionError && (
        <Alert tone="danger" title="No pudimos completar la acción">
          {actionError}
        </Alert>
      )}

      <Card as="section" aria-label="Navegación de jornadas">
        <div className={styles.matchdayBar}>
          {matchdays.length > 0 ? (
            <div className={styles.matchdayNav}>
              <button
                type="button"
                className={styles.arrowButton}
                aria-label="Jornada anterior"
                disabled={activeIndex <= 0}
                onClick={() =>
                  setSelectedMatchdayId(matchdays[activeIndex - 1].id)
                }
              >
                ←
              </button>

              <select
                aria-label="Seleccionar jornada"
                className={styles.select}
                value={activeMatchdayId ?? ''}
                onChange={(event) => setSelectedMatchdayId(event.target.value)}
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
                disabled={
                  activeIndex < 0 || activeIndex >= matchdays.length - 1
                }
                onClick={() =>
                  setSelectedMatchdayId(matchdays[activeIndex + 1].id)
                }
              >
                →
              </button>
            </div>
          ) : (
            <p className={styles.subtitle}>
              Todavía no hay jornadas en esta competición.
            </p>
          )}

          <div className={styles.matchdayActions}>
            <Button
              variant="secondary"
              isLoading={createMatchday.isPending}
              onClick={handleAddNumberedMatchday}
            >
              + Siguiente jornada
            </Button>
            <Button
              variant="secondary"
              onClick={() => {
                setSpecialError(null);
                setShowSpecialForm((prev) => !prev);
              }}
            >
              + Jornada especial
            </Button>
          </div>
        </div>

        {showSpecialForm && (
          <form
            noValidate
            onSubmit={handleAddSpecialMatchday}
            className={styles.inlineForm}
          >
            <div className={styles.inlineField}>
              <TextField
                label="Nombre de la jornada especial"
                placeholder="Ej. Cuartos de final, Semifinal, Final"
                value={specialName}
                error={specialError ?? undefined}
                onChange={(event) => {
                  setSpecialName(event.target.value);
                  if (specialError) {
                    setSpecialError(null);
                  }
                }}
              />
            </div>
            <Button
              type="submit"
              variant="secondary"
              isLoading={createMatchday.isPending}
            >
              Guardar jornada
            </Button>
          </form>
        )}
      </Card>

      {formMode !== 'closed' && activeMatchdayId && hasEnoughTeams && (
        <MatchFormCard
          key={editingMatch ? editingMatch.id : `new-${activeMatchdayId}`}
          mode={formMode}
          matchdays={matchdays}
          teams={teams}
          defaultMatchdayId={activeMatchdayId}
          editingMatch={editingMatch}
          isSubmitting={createMatch.isPending || updateMatch.isPending}
          onCancel={() => {
            setFormMode('closed');
            setEditingMatch(null);
          }}
          onSaveCreate={(payload, onError) => {
            createMatch.mutate(payload, {
              onSuccess: (created) => {
                setSelectedMatchdayId(created.matchdayId);
                setFormMode('closed');
              },
              onError: (err) => onError(getErrorMessage(err).description),
            });
          }}
          onSaveEdit={(matchId, payload, onError) => {
            updateMatch.mutate(
              { matchId, payload },
              {
                onSuccess: (updated) => {
                  setSelectedMatchdayId(updated.matchdayId);
                  setFormMode('closed');
                  setEditingMatch(null);
                },
                onError: (err) => onError(getErrorMessage(err).description),
              },
            );
          }}
        />
      )}

      {activeMatchday && (
        <section aria-label={`Partidos de ${activeMatchday.name}`}>
          {visibleMatches.length === 0 ? (
            <Card>
              <EmptyState
                title={`Sin partidos en ${activeMatchday.name}`}
                description={
                  hasEnoughTeams
                    ? 'Agrega el primer partido de esta jornada para definir el calendario.'
                    : 'Agrega al menos dos equipos a la competición para cargar partidos.'
                }
              />
            </Card>
          ) : (
            <ul className={styles.matchList}>
              {visibleMatches.map((match) => {
                const statusInfo = STATUS_META[match.status];
                const hasScore =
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
                        {statusInfo.label}
                      </span>
                    </div>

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

                      {hasScore ? (
                        <span className={styles.score}>
                          {match.homeScore} - {match.awayScore}
                        </span>
                      ) : (
                        <span className={styles.vs}>vs</span>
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

                    <div className={styles.matchActions}>
                      {match.status !== 'Cancelled' && (
                        <Button
                          variant="secondary"
                          onClick={() => {
                            setActionError(null);
                            setStatusMatch(null);
                            setResultMatch(match);
                          }}
                        >
                          {match.status === 'Finished'
                            ? 'Corregir resultado'
                            : 'Ingresar resultado'}
                        </Button>
                      )}
                      {match.status !== 'Finished' &&
                        match.status !== 'Cancelled' && (
                          <Button
                            variant="secondary"
                            onClick={() => {
                              setActionError(null);
                              setResultMatch(null);
                              setStatusMatch(match);
                            }}
                          >
                            Estado / Reprogramar
                          </Button>
                        )}
                      {match.canEditOrDelete ? (
                        <>
                          <Button
                            variant="secondary"
                            onClick={() => handleOpenEditMatch(match)}
                          >
                            Editar
                          </Button>
                          <Button
                            variant="secondary"
                            onClick={() => setDeletingMatch(match)}
                          >
                            Eliminar
                          </Button>
                        </>
                      ) : (
                        <span className={styles.lockedNote}>
                          Equipos y eliminación bloqueados porque el partido ya
                          inició
                        </span>
                      )}
                    </div>

                    {resultMatch?.id === match.id && (
                      <MatchResultForm
                        key={`${match.id}-${match.version}`}
                        match={match}
                        isSaving={setMatchResult.isPending}
                        onCancel={() => setResultMatch(null)}
                        onSave={(homeScore, awayScore, onError) => {
                          setMatchResult.mutate(
                            {
                              matchId: match.id,
                              payload: {
                                homeScore,
                                awayScore,
                                version: match.version,
                              },
                            },
                            {
                              onSuccess: () => setResultMatch(null),
                              onError: (err) =>
                                onError(getErrorMessage(err).description),
                            },
                          );
                        }}
                      />
                    )}

                    {statusMatch?.id === match.id && (
                      <MatchStatusPanel
                        key={`status-${match.id}-${match.version}`}
                        match={match}
                        isBusy={changeMatchStatus.isPending}
                        onClose={() => setStatusMatch(null)}
                        onAction={(action, newKickoffIso, onError) => {
                          changeMatchStatus.mutate(
                            {
                              matchId: match.id,
                              payload: {
                                action,
                                newKickoffAt: newKickoffIso,
                                version: match.version,
                              },
                            },
                            {
                              onSuccess: () => setStatusMatch(null),
                              onError: (err) =>
                                onError(getErrorMessage(err).description),
                            },
                          );
                        }}
                      />
                    )}
                  </li>
                );
              })}
            </ul>
          )}
        </section>
      )}

      <ConfirmDialog
        open={deletingMatch !== null}
        title="Eliminar partido"
        description={deleteDescription}
        confirmLabel="Eliminar partido"
        isConfirming={deleteMatch.isPending}
        onCancel={() => setDeletingMatch(null)}
        onConfirm={handleConfirmDelete}
      />
    </div>
  );
}

type MatchFormCardProps = {
  mode: 'create' | 'edit';
  matchdays: AdminMatchdayItem[];
  teams: AdminCompetitionTeamOption[];
  defaultMatchdayId: string;
  editingMatch: AdminMatchItem | null;
  isSubmitting: boolean;
  onCancel: () => void;
  onSaveCreate: (
    payload: {
      matchdayId: string;
      homeTeamId: string;
      awayTeamId: string;
      kickoffAt: string;
    },
    onError: (msg: string) => void,
  ) => void;
  onSaveEdit: (
    matchId: string,
    payload: {
      matchdayId: string;
      homeTeamId: string;
      awayTeamId: string;
      kickoffAt: string;
      version: number;
    },
    onError: (msg: string) => void,
  ) => void;
};

function MatchFormCard({
  mode,
  matchdays,
  teams,
  defaultMatchdayId,
  editingMatch,
  isSubmitting,
  onCancel,
  onSaveCreate,
  onSaveEdit,
}: MatchFormCardProps) {
  const [values, setValues] = useState<MatchFormState>(() => {
    if (mode === 'edit' && editingMatch) {
      return {
        matchdayId: editingMatch.matchdayId,
        homeTeamId: editingMatch.homeTeamId,
        awayTeamId: editingMatch.awayTeamId,
        kickoffLocal: toDateTimeLocalValue(editingMatch.kickoffAt),
      };
    }
    return {
      matchdayId: defaultMatchdayId,
      homeTeamId: teams[0]?.id ?? '',
      awayTeamId: teams[1]?.id ?? '',
      kickoffLocal: '',
    };
  });

  const [touched, setTouched] = useState<
    Partial<Record<keyof MatchFormState, boolean>>
  >({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [confirmTeamChange, setConfirmTeamChange] = useState(false);

  const allErrors = validateMatchForm(values);

  function updateField<K extends keyof MatchFormState>(
    name: K,
    value: MatchFormState[K],
  ) {
    setValues((prev) => ({ ...prev, [name]: value }));
    if (serverError) {
      setServerError(null);
    }
  }

  function markTouched(name: keyof MatchFormState) {
    setTouched((prev) => ({ ...prev, [name]: true }));
  }

  function submitValidated() {
    const kickoffIso = fromDateTimeLocalToUtcIso(values.kickoffLocal);
    if (!kickoffIso) {
      return;
    }

    if (mode === 'create') {
      onSaveCreate(
        {
          matchdayId: values.matchdayId,
          homeTeamId: values.homeTeamId,
          awayTeamId: values.awayTeamId,
          kickoffAt: kickoffIso,
        },
        setServerError,
      );
      return;
    }

    if (editingMatch) {
      onSaveEdit(
        editingMatch.id,
        {
          matchdayId: values.matchdayId,
          homeTeamId: values.homeTeamId,
          awayTeamId: values.awayTeamId,
          kickoffAt: kickoffIso,
          version: editingMatch.version,
        },
        setServerError,
      );
    }
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setTouched({
      matchdayId: true,
      homeTeamId: true,
      awayTeamId: true,
      kickoffLocal: true,
    });
    setServerError(null);

    if (Object.keys(allErrors).length > 0) {
      return;
    }

    if (
      mode === 'edit' &&
      editingMatch &&
      editingMatch.predictionCount > 0 &&
      (values.homeTeamId !== editingMatch.homeTeamId ||
        values.awayTeamId !== editingMatch.awayTeamId)
    ) {
      setConfirmTeamChange(true);
      return;
    }

    submitValidated();
  }

  return (
    <Card as="section" aria-labelledby="match-form-title">
      <h2 id="match-form-title" className={styles.formTitle}>
        {mode === 'create' ? 'Nuevo partido' : 'Editar partido'}
      </h2>

      <form noValidate onSubmit={handleSubmit} className={styles.form}>
        {serverError && (
          <Alert tone="danger" title="No pudimos guardar el partido">
            {serverError}
          </Alert>
        )}

        <div className={styles.formGrid}>
          <div className={styles.fieldGroup}>
            <label htmlFor="match-matchday" className={styles.label}>
              Jornada
            </label>
            <select
              id="match-matchday"
              className={styles.select}
              value={values.matchdayId}
              onBlur={() => markTouched('matchdayId')}
              onChange={(e) => updateField('matchdayId', e.target.value)}
            >
              {matchdays.map((md) => (
                <option key={md.id} value={md.id}>
                  {md.name}
                </option>
              ))}
            </select>
            {touched.matchdayId && allErrors.matchdayId && (
              <p className={styles.fieldError}>{allErrors.matchdayId}</p>
            )}
          </div>

          <div className={styles.fieldGroup}>
            <label htmlFor="match-home" className={styles.label}>
              Equipo local
            </label>
            <select
              id="match-home"
              className={styles.select}
              value={values.homeTeamId}
              onBlur={() => markTouched('homeTeamId')}
              onChange={(e) => updateField('homeTeamId', e.target.value)}
            >
              {teams.map((team) => (
                <option key={team.id} value={team.id}>
                  {team.name} ({team.code})
                </option>
              ))}
            </select>
            {touched.homeTeamId && allErrors.homeTeamId && (
              <p className={styles.fieldError}>{allErrors.homeTeamId}</p>
            )}
          </div>

          <div className={styles.fieldGroup}>
            <label htmlFor="match-away" className={styles.label}>
              Equipo visitante
            </label>
            <select
              id="match-away"
              className={styles.select}
              value={values.awayTeamId}
              onBlur={() => markTouched('awayTeamId')}
              onChange={(e) => updateField('awayTeamId', e.target.value)}
            >
              {teams.map((team) => (
                <option key={team.id} value={team.id}>
                  {team.name} ({team.code})
                </option>
              ))}
            </select>
            {touched.awayTeamId && allErrors.awayTeamId && (
              <p className={styles.fieldError}>{allErrors.awayTeamId}</p>
            )}
          </div>

          <div className={styles.fieldGroup}>
            <label htmlFor="match-kickoff" className={styles.label}>
              Fecha y hora (tu zona horaria)
            </label>
            <input
              id="match-kickoff"
              type="datetime-local"
              className={styles.select}
              value={values.kickoffLocal}
              onBlur={() => markTouched('kickoffLocal')}
              onChange={(e) => updateField('kickoffLocal', e.target.value)}
            />
            {touched.kickoffLocal && allErrors.kickoffLocal && (
              <p className={styles.fieldError}>{allErrors.kickoffLocal}</p>
            )}
          </div>
        </div>

        <div className={styles.formActions}>
          <Button type="submit" variant="secondary" isLoading={isSubmitting}>
            {mode === 'create' ? 'Guardar partido' : 'Guardar cambios'}
          </Button>
          <Button
            type="button"
            variant="secondary"
            disabled={isSubmitting}
            onClick={onCancel}
          >
            Cancelar
          </Button>
        </div>
      </form>

      <ConfirmDialog
        open={confirmTeamChange}
        title="Cambiar equipos del partido"
        description={`Este partido ya tiene ${editingMatch?.predictionCount ?? 0} pronósticos registrados que se eliminarán si cambias los equipos. ¿Quieres continuar?`}
        confirmLabel="Guardar cambios"
        isConfirming={isSubmitting}
        onCancel={() => setConfirmTeamChange(false)}
        onConfirm={() => {
          setConfirmTeamChange(false);
          submitValidated();
        }}
      />
    </Card>
  );
}

function MatchResultForm({
  match,
  isSaving,
  onCancel,
  onSave,
}: {
  match: AdminMatchItem;
  isSaving: boolean;
  onCancel: () => void;
  onSave: (
    homeScore: number,
    awayScore: number,
    onError: (msg: string) => void,
  ) => void;
}) {
  const [home, setHome] = useState(
    match.homeScore !== null ? String(match.homeScore) : '',
  );
  const [away, setAway] = useState(
    match.awayScore !== null ? String(match.awayScore) : '',
  );
  const [error, setError] = useState<string | null>(null);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    const h = Number.parseInt(home, 10);
    const a = Number.parseInt(away, 10);
    if (
      Number.isNaN(h) ||
      Number.isNaN(a) ||
      h < 0 ||
      a < 0 ||
      h > 99 ||
      a > 99
    ) {
      setError('Ingresa marcadores válidos entre 0 y 99.');
      return;
    }
    onSave(h, a, setError);
  }

  return (
    <form noValidate onSubmit={handleSubmit} className={styles.inlineForm}>
      {error && (
        <Alert tone="danger" title="No pudimos guardar el resultado">
          {error}
        </Alert>
      )}
      <div className={styles.inlineField}>
        <TextField
          label={`Goles ${match.homeTeamName}`}
          inputMode="numeric"
          value={home}
          onChange={(e) =>
            setHome(e.target.value.replace(/\D/g, '').slice(0, 2))
          }
        />
      </div>
      <div className={styles.inlineField}>
        <TextField
          label={`Goles ${match.awayTeamName}`}
          inputMode="numeric"
          value={away}
          onChange={(e) =>
            setAway(e.target.value.replace(/\D/g, '').slice(0, 2))
          }
        />
      </div>
      <Button type="submit" variant="secondary" isLoading={isSaving}>
        Guardar resultado
      </Button>
      <Button
        type="button"
        variant="secondary"
        disabled={isSaving}
        onClick={onCancel}
      >
        Cancelar
      </Button>
    </form>
  );
}

function MatchStatusPanel({
  match,
  isBusy,
  onClose,
  onAction,
}: {
  match: AdminMatchItem;
  isBusy: boolean;
  onClose: () => void;
  onAction: (
    action: 'Start' | 'Suspend' | 'Cancel' | 'Reschedule',
    newKickoffIso: string | undefined,
    onError: (msg: string) => void,
  ) => void;
}) {
  const [kickoffLocal, setKickoffLocal] = useState(() =>
    toDateTimeLocalValue(match.kickoffAt),
  );
  const [confirmCancel, setConfirmCancel] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function handleReschedule(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    const iso = fromDateTimeLocalToUtcIso(kickoffLocal);
    if (!iso) {
      setError('Indica una fecha y hora válidas.');
      return;
    }
    onAction('Reschedule', iso, setError);
  }

  return (
    <div className={styles.inlineForm}>
      {error && (
        <Alert tone="danger" title="No pudimos actualizar el partido">
          {error}
        </Alert>
      )}

      {(match.status === 'Scheduled' || match.status === 'Suspended') && (
        <Button
          type="button"
          variant="secondary"
          disabled={isBusy}
          onClick={() => onAction('Start', undefined, setError)}
        >
          {match.status === 'Suspended' ? 'Reanudar' : 'Marcar en juego'}
        </Button>
      )}

      {(match.status === 'Scheduled' || match.status === 'InPlay') && (
        <Button
          type="button"
          variant="secondary"
          disabled={isBusy}
          onClick={() => onAction('Suspend', undefined, setError)}
        >
          Suspender
        </Button>
      )}

      <Button
        type="button"
        variant="secondary"
        disabled={isBusy}
        onClick={() => setConfirmCancel(true)}
      >
        Cancelar partido
      </Button>

      <form
        noValidate
        onSubmit={handleReschedule}
        className={styles.inlineForm}
      >
        <div className={styles.fieldGroup}>
          <label htmlFor={`resched-${match.id}`} className={styles.label}>
            Nueva fecha y hora
          </label>
          <input
            id={`resched-${match.id}`}
            type="datetime-local"
            className={styles.select}
            value={kickoffLocal}
            onChange={(e) => setKickoffLocal(e.target.value)}
          />
        </div>
        <Button type="submit" variant="secondary" isLoading={isBusy}>
          Reprogramar
        </Button>
        <Button
          type="button"
          variant="secondary"
          disabled={isBusy}
          onClick={onClose}
        >
          Cerrar
        </Button>
      </form>

      <ConfirmDialog
        open={confirmCancel}
        title="Cancelar partido"
        description="Un partido cancelado nunca otorga puntos y no puede reactivarse. ¿Seguro que quieres cancelarlo?"
        confirmLabel="Cancelar partido"
        isConfirming={isBusy}
        onCancel={() => setConfirmCancel(false)}
        onConfirm={() => {
          setConfirmCancel(false);
          onAction('Cancel', undefined, setError);
        }}
      />
    </div>
  );
}
