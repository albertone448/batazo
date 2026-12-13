import { useState, type FormEvent } from 'react';
import { ApiError } from '../api/client';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { Table } from '../components/Table';
import { TeamBadge } from '../components/TeamBadge';
import { TextField } from '../components/TextField';
import { Toast } from '../components/Toast';
import { isHexColor } from '../lib/color';
import { useFormValidation } from '../lib/useFormValidation';
import {
  useAdminTeams,
  useCreateTeam,
  useDeleteTeam,
  useDeleteTeamCrest,
  useUnarchiveTeam,
  useUpdateTeam,
  useUploadTeamCrest,
  type AdminTeam,
  type SaveTeamInput,
} from './teamsApi';
import styles from './TeamsSection.module.css';

const TEAM_CODE_REGEX = /^[A-Za-z0-9]{2,5}$/;

const EMPTY_VALUES: SaveTeamInput = {
  name: '',
  code: '',
  color: '#0C2256',
};

function validateTeam(values: SaveTeamInput): FieldErrors {
  const errors: FieldErrors = {};

  if (!values.name.trim()) {
    errors.name = 'El nombre del equipo es obligatorio.';
  } else if (values.name.trim().length > 100) {
    errors.name = 'El nombre no puede tener más de 100 caracteres.';
  }

  const code = values.code.trim();
  if (!code) {
    errors.code = 'El código del equipo es obligatorio.';
  } else if (!TEAM_CODE_REGEX.test(code)) {
    errors.code = 'Usa entre 2 y 5 letras o números sin tildes.';
  }

  if (!isHexColor(values.color.trim())) {
    errors.color = 'Usa el formato hexadecimal #RRGGBB.';
  }

  return errors;
}

function getBusinessError(error: unknown): {
  title: string;
  description: string;
} {
  if (error instanceof ApiError && error.problem?.detail) {
    return {
      title: 'No pudimos guardar el equipo',
      description: error.problem.detail,
    };
  }
  return getErrorMessage(error);
}

type TeamFormProps = {
  editingTeam: AdminTeam | null;
  onDone: (message: string) => void;
  onCancelEdit: () => void;
};

function TeamForm({ editingTeam, onDone, onCancelEdit }: TeamFormProps) {
  const createTeam = useCreateTeam();
  const updateTeam = useUpdateTeam();
  const mutation = editingTeam ? updateTeam : createTeam;

  const initialValues: SaveTeamInput = editingTeam
    ? {
        name: editingTeam.name,
        code: editingTeam.code,
        color: editingTeam.color,
      }
    : EMPTY_VALUES;

  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(initialValues, validateTeam);

  const isFieldError =
    mutation.isError && Object.keys(getFieldErrors(mutation.error)).length > 0;
  const formError = errors['']
    ? { title: 'No pudimos guardar el equipo', description: errors[''] }
    : mutation.isError && !isFieldError
      ? getBusinessError(mutation.error)
      : null;

  const colorField = field('color');

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.reset();

    if (!validateAll()) {
      return;
    }

    const payload: SaveTeamInput = {
      name: values.name.trim(),
      code: values.code.trim().toUpperCase(),
      color: values.color.trim().toUpperCase(),
    };

    if (editingTeam) {
      updateTeam.mutate(
        { id: editingTeam.id, input: payload },
        {
          onSuccess: () => onDone(`Equipo "${payload.name}" actualizado.`),
          onError: (error) => setServerErrors(getFieldErrors(error)),
        },
      );
    } else {
      createTeam.mutate(payload, {
        onSuccess: () =>
          onDone(`Equipo "${payload.name}" agregado al catálogo.`),
        onError: (error) => setServerErrors(getFieldErrors(error)),
      });
    }
  }

  return (
    <Card as="section" aria-labelledby="admin-team-form">
      <h2 id="admin-team-form" className={styles.sectionTitle}>
        {editingTeam ? 'Editar equipo' : 'Nuevo equipo'}
      </h2>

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

        <div className={styles.preview}>
          <TeamBadge
            code={values.code.trim().toUpperCase() || 'EQP'}
            color={values.color.trim()}
          />
          <span className={styles.previewName}>
            {values.name.trim() || 'Vista previa del distintivo'}
          </span>
        </div>

        <TextField label="Nombre" {...field('name')} />
        <TextField
          label="Código corto (2 a 5 caracteres)"
          autoCapitalize="characters"
          spellCheck={false}
          {...field('code')}
        />

        <div className={styles.colorRow}>
          <div className={styles.colorField}>
            <TextField
              label="Color (#RRGGBB)"
              spellCheck={false}
              {...colorField}
            />
          </div>
          <input
            type="color"
            aria-label="Elegir color del equipo"
            className={styles.colorPicker}
            value={isHexColor(values.color) ? values.color : '#0C2256'}
            onChange={colorField.onChange}
          />
        </div>

        <div className={styles.actions}>
          <Button
            type="submit"
            variant="primary"
            isLoading={mutation.isPending}
          >
            {editingTeam ? 'Guardar cambios' : 'Crear equipo'}
          </Button>
          {editingTeam && (
            <Button
              variant="secondary"
              onClick={onCancelEdit}
              disabled={mutation.isPending}
            >
              Cancelar
            </Button>
          )}
        </div>
      </form>
    </Card>
  );
}

export function TeamsSection() {
  const { data: teams, isPending, isError, error, refetch } = useAdminTeams();
  const deleteTeam = useDeleteTeam();
  const unarchiveTeam = useUnarchiveTeam();
  const uploadCrest = useUploadTeamCrest();
  const deleteCrest = useDeleteTeamCrest();

  const [editingTeam, setEditingTeam] = useState<AdminTeam | null>(null);
  const [formKey, setFormKey] = useState(0);
  const [notice, setNotice] = useState<string | null>(null);
  const [crestError, setCrestError] = useState<string | null>(null);
  const [teamToDelete, setTeamToDelete] = useState<AdminTeam | null>(null);

  if (isPending) {
    return <LoadingState label="Cargando catálogo de equipos…" />;
  }

  if (isError || !teams) {
    return <ErrorState error={error} onRetry={() => void refetch()} />;
  }

  function handleConfirmDelete() {
    if (!teamToDelete) {
      return;
    }

    const target = teamToDelete;
    deleteTeam.mutate(target.id, {
      onSuccess: (result) => {
        setTeamToDelete(null);
        if (editingTeam?.id === target.id) {
          setEditingTeam(null);
        }
        setNotice(
          result.archived
            ? `"${target.name}" tiene partidos registrados y pasó a archivado.`
            : `"${target.name}" se eliminó del catálogo.`,
        );
      },
    });
  }

  return (
    <div className={styles.layout}>
      <TeamForm
        key={editingTeam ? editingTeam.id : `new-${formKey}`}
        editingTeam={editingTeam}
        onDone={(message) => {
          setNotice(message);
          setEditingTeam(null);
          setFormKey((k) => k + 1);
        }}
        onCancelEdit={() => setEditingTeam(null)}
      />

      <Card as="section" aria-labelledby="admin-teams-list">
        <h2 id="admin-teams-list" className={styles.sectionTitle}>
          Catálogo ({teams.length})
        </h2>

        {notice && (
          <Toast
            title="Listo"
            description={notice}
            onClose={() => setNotice(null)}
          />
        )}

        {crestError && (
          <Alert tone="danger" title="No pudimos actualizar el escudo">
            {crestError}
          </Alert>
        )}

        {teams.length === 0 ? (
          <EmptyState
            title="Todavía no hay equipos"
            description="Crea el primer equipo desde el formulario para usarlo en tus competiciones."
          />
        ) : (
          <Table caption="Equipos registrados en Batazo">
            <thead>
              <tr>
                <th scope="col">Equipo</th>
                <th scope="col">Código</th>
                <th scope="col">Estado</th>
                <th scope="col">Acciones</th>
              </tr>
            </thead>
            <tbody>
              {teams.map((team) => (
                <tr key={team.id}>
                  <td>
                    <div className={styles.teamCell}>
                      <TeamBadge
                        code={team.code}
                        color={team.color}
                        crestUrl={team.crestUrl}
                      />
                      <span>{team.name}</span>
                    </div>
                  </td>
                  <td>{team.code}</td>
                  <td>
                    <span
                      className={[
                        styles.statusBadge,
                        !team.isArchived && styles.statusActive,
                      ]
                        .filter(Boolean)
                        .join(' ')}
                    >
                      {team.isArchived ? 'Archivado' : 'Activo'}
                    </span>
                  </td>
                  <td>
                    <div className={styles.rowActions}>
                      <Button
                        variant="secondary"
                        onClick={() => {
                          setNotice(null);
                          setEditingTeam(team);
                        }}
                      >
                        Editar
                      </Button>
                      <label className={styles.uploadLabel}>
                        <span>
                          {team.crestUrl ? 'Cambiar escudo' : 'Escudo'}
                        </span>
                        <input
                          type="file"
                          accept="image/png,image/jpeg,image/webp"
                          className={styles.hiddenFileInput}
                          aria-label={`Subir escudo de ${team.name}`}
                          onChange={(e) => {
                            const file = e.target.files?.[0];
                            e.target.value = '';
                            if (!file) {
                              return;
                            }
                            setNotice(null);
                            setCrestError(null);
                            uploadCrest.mutate(
                              { id: team.id, file },
                              {
                                onSuccess: () =>
                                  setNotice(
                                    `Escudo de "${team.name}" actualizado.`,
                                  ),
                                onError: (err) =>
                                  setCrestError(
                                    getErrorMessage(err).description,
                                  ),
                              },
                            );
                          }}
                        />
                      </label>
                      {team.crestUrl && (
                        <Button
                          variant="secondary"
                          isLoading={deleteCrest.isPending}
                          onClick={() => {
                            setNotice(null);
                            setCrestError(null);
                            deleteCrest.mutate(team.id, {
                              onSuccess: () =>
                                setNotice(
                                  `Se quitó el escudo de "${team.name}".`,
                                ),
                              onError: (err) =>
                                setCrestError(getErrorMessage(err).description),
                            });
                          }}
                        >
                          Quitar escudo
                        </Button>
                      )}
                      {team.isArchived ? (
                        <Button
                          variant="secondary"
                          isLoading={unarchiveTeam.isPending}
                          onClick={() =>
                            unarchiveTeam.mutate(team.id, {
                              onSuccess: () =>
                                setNotice(
                                  `"${team.name}" volvió a estar activo.`,
                                ),
                            })
                          }
                        >
                          Reactivar
                        </Button>
                      ) : (
                        <Button
                          variant="secondary"
                          onClick={() => setTeamToDelete(team)}
                        >
                          {team.hasMatches ? 'Archivar' : 'Eliminar'}
                        </Button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </Card>

      <ConfirmDialog
        open={teamToDelete !== null}
        title={teamToDelete?.hasMatches ? 'Archivar equipo' : 'Eliminar equipo'}
        description={
          teamToDelete?.hasMatches
            ? `"${teamToDelete.name}" ya tiene partidos. Se archivará para que no aparezca en competiciones nuevas, pero sus partidos anteriores se conservan.`
            : `¿Seguro que quieres eliminar a "${teamToDelete?.name ?? ''}" del catálogo? Esta acción no se puede deshacer.`
        }
        confirmLabel={
          teamToDelete?.hasMatches ? 'Sí, archivar' : 'Sí, eliminar'
        }
        isConfirming={deleteTeam.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => setTeamToDelete(null)}
      />
    </div>
  );
}
