import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';
import { ApiError } from '../api/client';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TeamBadge } from '../components/TeamBadge';
import { TextField } from '../components/TextField';
import { isHexColor } from '../lib/color';
import { useFormValidation } from '../lib/useFormValidation';
import {
  useAddCompetitionTeam,
  useAdminCompetitionDetail,
  useAdminCompetitions,
  useArchiveCompetition,
  useCreateCompetition,
  useRemoveCompetitionTeam,
  type SaveCompetitionInput,
} from './competitionsApi';
import { useAdminTeams, useCreateTeam, type SaveTeamInput } from './teamsApi';
import styles from './CompetitionsSection.module.css';

const TEAM_CODE_REGEX = /^[A-Za-z0-9]{2,5}$/;

const INITIAL_COMP_VALUES: SaveCompetitionInput = {
  name: '',
  season: '',
};

const INITIAL_INLINE_TEAM: SaveTeamInput = {
  name: '',
  code: '',
  color: '#0C2256',
};

function validateCompetition(values: SaveCompetitionInput): FieldErrors {
  const errors: FieldErrors = {};
  if (!values.name.trim()) {
    errors.name = 'El nombre de la competición es obligatorio.';
  }
  if (!values.season.trim()) {
    errors.season = 'La temporada es obligatoria.';
  }
  return errors;
}

function validateInlineTeam(values: SaveTeamInput): FieldErrors {
  const errors: FieldErrors = {};
  if (!values.name.trim()) {
    errors.name = 'El nombre es obligatorio.';
  }
  if (!TEAM_CODE_REGEX.test(values.code.trim())) {
    errors.code = '2 a 5 letras o números.';
  }
  if (!isHexColor(values.color.trim())) {
    errors.color = 'Formato #RRGGBB.';
  }
  return errors;
}

function getActionError(error: unknown): {
  title: string;
  description: string;
} {
  if (error instanceof ApiError && error.problem?.detail) {
    return { title: 'No se pudo completar', description: error.problem.detail };
  }
  return getErrorMessage(error);
}

type CompetitionTeamsManagerProps = {
  competitionId: string;
};

function CompetitionTeamsManager({
  competitionId,
}: CompetitionTeamsManagerProps) {
  const {
    data: detail,
    isPending,
    isError,
    error,
    refetch,
  } = useAdminCompetitionDetail(competitionId);
  const { data: allTeams } = useAdminTeams();
  const addTeam = useAddCompetitionTeam();
  const removeTeam = useRemoveCompetitionTeam();
  const createTeam = useCreateTeam();

  const [inlineKey, setInlineKey] = useState(0);
  const [actionError, setActionError] = useState<{
    title: string;
    description: string;
  } | null>(null);

  if (isPending) {
    return <LoadingState label="Cargando equipos de la competición…" />;
  }

  if (isError || !detail) {
    return <ErrorState error={error} onRetry={() => void refetch()} />;
  }

  const assignedIds = new Set(detail.teams.map((t) => t.teamId));
  const availableTeams = (allTeams ?? []).filter(
    (t) => !t.isArchived && !assignedIds.has(t.id),
  );

  function handleAdd(teamId: string) {
    setActionError(null);
    addTeam.mutate(
      { competitionId, teamId },
      { onError: (err) => setActionError(getActionError(err)) },
    );
  }

  function handleRemove(teamId: string) {
    setActionError(null);
    removeTeam.mutate(
      { competitionId, teamId },
      { onError: (err) => setActionError(getActionError(err)) },
    );
  }

  return (
    <Card as="section" aria-labelledby="comp-teams-heading">
      <h2 id="comp-teams-heading" className={styles.sectionTitle}>
        Paso 2 · Equipos de {detail.name} ({detail.season})
      </h2>
      <p className={styles.subtitle}>
        Elige equipos del catálogo o crea los que falten aquí mismo. No puede
        haber dos equipos con el mismo código en la misma competición.
      </p>

      {actionError && (
        <Alert tone="danger" title={actionError.title}>
          {actionError.description}
        </Alert>
      )}

      <h3>Participantes ({detail.teams.length})</h3>
      {detail.teams.length === 0 ? (
        <p className={styles.subtitle}>
          Todavía no hay equipos en esta competición.
        </p>
      ) : (
        <ul className={styles.teamChipList}>
          {detail.teams.map((team) => (
            <li key={team.teamId} className={styles.teamRow}>
              <div className={styles.teamInfo}>
                <TeamBadge code={team.code} color={team.color} />
                <span>{team.name}</span>
              </div>
              <Button
                variant="secondary"
                disabled={team.hasMatches || removeTeam.isPending}
                onClick={() => handleRemove(team.teamId)}
              >
                {team.hasMatches ? 'Con partidos' : 'Quitar'}
              </Button>
            </li>
          ))}
        </ul>
      )}

      <h3>Agregar desde el catálogo</h3>
      {availableTeams.length === 0 ? (
        <p className={styles.subtitle}>
          No hay más equipos activos disponibles en el catálogo.
        </p>
      ) : (
        <ul className={styles.teamChipList}>
          {availableTeams.map((team) => (
            <li key={team.id} className={styles.teamRow}>
              <div className={styles.teamInfo}>
                <TeamBadge code={team.code} color={team.color} />
                <span>{team.name}</span>
              </div>
              <Button
                variant="secondary"
                disabled={addTeam.isPending}
                onClick={() => handleAdd(team.id)}
              >
                Agregar
              </Button>
            </li>
          ))}
        </ul>
      )}

      <InlineTeamCreator
        key={inlineKey}
        isBusy={createTeam.isPending || addTeam.isPending}
        onCreateAndAdd={(input) => {
          setActionError(null);
          createTeam.mutate(input, {
            onSuccess: (created) => {
              addTeam.mutate(
                { competitionId, teamId: created.id },
                {
                  onSuccess: () => setInlineKey((k) => k + 1),
                  onError: (err) => setActionError(getActionError(err)),
                },
              );
            },
            onError: (err) => setActionError(getActionError(err)),
          });
        }}
      />
    </Card>
  );
}

type InlineTeamCreatorProps = {
  isBusy: boolean;
  onCreateAndAdd: (input: SaveTeamInput) => void;
};

function InlineTeamCreator({ isBusy, onCreateAndAdd }: InlineTeamCreatorProps) {
  const { values, field, validateAll, formRef } = useFormValidation(
    INITIAL_INLINE_TEAM,
    validateInlineTeam,
  );

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!validateAll()) {
      return;
    }
    onCreateAndAdd({
      name: values.name.trim(),
      code: values.code.trim().toUpperCase(),
      color: values.color.trim().toUpperCase(),
    });
  }

  return (
    <form
      ref={formRef}
      noValidate
      onSubmit={handleSubmit}
      className={styles.inlineForm}
    >
      <h3>¿Falta algún equipo? Créalo y agrégalo aquí</h3>
      <div className={styles.inlineRow}>
        <TextField label="Nombre" {...field('name')} />
        <TextField
          label="Código"
          autoCapitalize="characters"
          spellCheck={false}
          {...field('code')}
        />
        <TextField
          label="Color (#RRGGBB)"
          spellCheck={false}
          {...field('color')}
        />
      </div>
      <div className={styles.actions}>
        <Button type="submit" variant="secondary" isLoading={isBusy}>
          Crear y agregar equipo
        </Button>
      </div>
    </form>
  );
}

export function CompetitionsSection() {
  const navigate = useNavigate();
  const {
    data: competitions,
    isPending,
    isError,
    error,
    refetch,
  } = useAdminCompetitions();
  const createCompetition = useCreateCompetition();
  const archiveCompetition = useArchiveCompetition();

  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [formKey, setFormKey] = useState(0);

  if (isPending) {
    return <LoadingState label="Cargando competiciones…" />;
  }

  if (isError || !competitions) {
    return <ErrorState error={error} onRetry={() => void refetch()} />;
  }

  const activeSelection = selectedId ?? competitions[0]?.id ?? null;

  return (
    <div className={styles.layout}>
      <div className={styles.stack}>
        <CreateCompetitionCard
          key={formKey}
          createCompetition={createCompetition}
          onCreated={(id) => {
            setSelectedId(id);
            setFormKey((k) => k + 1);
          }}
        />

        <Card as="section" aria-labelledby="comp-list-heading">
          <h2 id="comp-list-heading" className={styles.sectionTitle}>
            Competiciones ({competitions.length})
          </h2>

          {competitions.length === 0 ? (
            <EmptyState
              title="Sin competiciones todavía"
              description="Crea tu primera competición para elegir sus equipos y cargar las jornadas."
            />
          ) : (
            <ul className={styles.list}>
              {competitions.map((comp) => (
                <li
                  key={comp.id}
                  className={[
                    styles.item,
                    activeSelection === comp.id && styles.itemSelected,
                  ]
                    .filter(Boolean)
                    .join(' ')}
                >
                  <div className={styles.itemInfo}>
                    <span className={styles.itemName}>{comp.name}</span>
                    <span className={styles.itemMeta}>
                      {comp.season} · {comp.teamCount} equipos ·{' '}
                      {comp.matchdayCount} jornadas
                      {comp.isArchived ? ' · Archivada' : ''}
                    </span>
                  </div>
                  <div className={styles.actions}>
                    <Button
                      variant="secondary"
                      onClick={() =>
                        void navigate(
                          `/administracion/competiciones/${comp.id}`,
                        )
                      }
                    >
                      Partidos
                    </Button>
                    <Button
                      variant="secondary"
                      onClick={() => setSelectedId(comp.id)}
                    >
                      Equipos
                    </Button>
                    <Button
                      variant="secondary"
                      disabled={archiveCompetition.isPending}
                      onClick={() =>
                        archiveCompetition.mutate({
                          id: comp.id,
                          archive: !comp.isArchived,
                        })
                      }
                    >
                      {comp.isArchived ? 'Reactivar' : 'Archivar'}
                    </Button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>

      {activeSelection ? (
        <CompetitionTeamsManager competitionId={activeSelection} />
      ) : (
        <Card>
          <EmptyState
            title="Selecciona o crea una competición"
            description="Después de crear una competición podrás elegir sus equipos participantes aquí."
          />
        </Card>
      )}
    </div>
  );
}

type CreateCompetitionCardProps = {
  createCompetition: ReturnType<typeof useCreateCompetition>;
  onCreated: (id: string) => void;
};

function CreateCompetitionCard({
  createCompetition,
  onCreated,
}: CreateCompetitionCardProps) {
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(INITIAL_COMP_VALUES, validateCompetition);

  const isFieldError =
    createCompetition.isError &&
    Object.keys(getFieldErrors(createCompetition.error)).length > 0;
  const formError = errors['']
    ? { title: 'No pudimos crear la competición', description: errors[''] }
    : createCompetition.isError && !isFieldError
      ? getActionError(createCompetition.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createCompetition.reset();

    if (!validateAll()) {
      return;
    }

    createCompetition.mutate(
      { name: values.name.trim(), season: values.season.trim() },
      {
        onSuccess: (created) => onCreated(created.id),
        onError: (err) => setServerErrors(getFieldErrors(err)),
      },
    );
  }

  return (
    <Card as="section" aria-labelledby="create-comp-heading">
      <h2 id="create-comp-heading" className={styles.sectionTitle}>
        Paso 1 · Nueva competición
      </h2>
      <p className={styles.subtitle}>
        Fuente manual. Al crearla pasarás directamente a elegir sus equipos.
      </p>

      <form
        ref={formRef}
        noValidate
        onSubmit={handleSubmit}
        className={styles.form}
      >
        {formError && (
          <Alert tone="danger" title={formError.title}>
            {formError.description}
          </Alert>
        )}

        <TextField label="Nombre (ej. Primera División)" {...field('name')} />
        <TextField label="Temporada (ej. Apertura 2026)" {...field('season')} />

        <Button
          type="submit"
          variant="primary"
          isLoading={createCompetition.isPending}
        >
          Crear competición
        </Button>
      </form>
    </Card>
  );
}
