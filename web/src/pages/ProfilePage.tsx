import { useState, type FormEvent } from 'react';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import {
  getPasswordProblems,
  isValidUsername,
  USERNAME_FORMAT_MESSAGE,
} from '../auth/accountRules';
import {
  useChangePassword,
  type ChangePasswordInput,
} from '../auth/useChangePassword';
import { useCurrentUser } from '../auth/useCurrentUser';
import {
  useUpdateUsername,
  type UpdateUsernameInput,
} from '../auth/useUpdateUsername';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { TextField } from '../components/TextField';
import { useFormValidation } from '../lib/useFormValidation';
import styles from './ProfilePage.module.css';

function validateUsername(values: UpdateUsernameInput): FieldErrors {
  const errors: FieldErrors = {};

  if (!values.username.trim()) {
    errors.username = 'El nombre de usuario es obligatorio.';
  } else if (!isValidUsername(values.username)) {
    errors.username = USERNAME_FORMAT_MESSAGE;
  }

  return errors;
}

const INITIAL_PASSWORD_VALUES: ChangePasswordInput = {
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
};

function validatePassword(values: ChangePasswordInput): FieldErrors {
  const errors: FieldErrors = {};

  if (!values.currentPassword.trim()) {
    errors.currentPassword = 'La contraseña actual es obligatoria.';
  }

  const passwordProblems = getPasswordProblems(values.newPassword);
  if (!values.newPassword.trim()) {
    errors.newPassword = 'La contraseña nueva es obligatoria.';
  } else if (passwordProblems.length > 0) {
    errors.newPassword = passwordProblems.join(' ');
  }

  if (!values.confirmPassword.trim()) {
    errors.confirmPassword = 'Confirma la contraseña nueva.';
  } else if (values.confirmPassword !== values.newPassword) {
    errors.confirmPassword = 'Las contraseñas no coinciden.';
  }

  return errors;
}

type UsernameFormProps = {
  initialUsername: string;
  saved: boolean;
  onSaved: () => void;
};

function UsernameForm({ initialUsername, saved, onSaved }: UsernameFormProps) {
  const updateUsername = useUpdateUsername();
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation({ username: initialUsername }, validateUsername);

  const isFieldError =
    updateUsername.isError &&
    Object.keys(getFieldErrors(updateUsername.error)).length > 0;
  const formError = errors['']
    ? {
        title: 'No pudimos guardar el nombre de usuario',
        description: errors[''],
      }
    : updateUsername.isError && !isFieldError
      ? getErrorMessage(updateUsername.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    updateUsername.reset();

    if (!validateAll()) {
      return;
    }

    updateUsername.mutate(values, {
      onSuccess: () => onSaved(),
      onError: (error) => setServerErrors(getFieldErrors(error)),
    });
  }

  return (
    <form
      ref={formRef}
      noValidate
      onSubmit={handleSubmit}
      className={styles.form}
    >
      {saved && !formError && (
        <Alert tone="success" title="Nombre de usuario actualizado">
          Tu nuevo nombre ya se muestra en tu perfil y en las tablas.
        </Alert>
      )}
      {formError && (
        <Alert tone="danger" title={formError.title}>
          {formError.description}
        </Alert>
      )}

      <TextField
        label="Nombre de usuario"
        autoComplete="username"
        autoCapitalize="none"
        spellCheck={false}
        {...field('username')}
      />

      <div className={styles.actions}>
        <Button
          type="submit"
          variant="primary"
          isLoading={updateUsername.isPending}
        >
          Guardar nombre
        </Button>
      </div>
    </form>
  );
}

type PasswordFormProps = {
  saved: boolean;
  onSaved: () => void;
};

function PasswordForm({ saved, onSaved }: PasswordFormProps) {
  const changePassword = useChangePassword();
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(INITIAL_PASSWORD_VALUES, validatePassword);

  const isFieldError =
    changePassword.isError &&
    Object.keys(getFieldErrors(changePassword.error)).length > 0;
  const formError = errors['']
    ? {
        title: 'No pudimos cambiar la contraseña',
        description: errors[''],
      }
    : changePassword.isError && !isFieldError
      ? getErrorMessage(changePassword.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    changePassword.reset();

    if (!validateAll()) {
      return;
    }

    changePassword.mutate(values, {
      onSuccess: () => onSaved(),
      onError: (error) => setServerErrors(getFieldErrors(error)),
    });
  }

  return (
    <form
      ref={formRef}
      noValidate
      onSubmit={handleSubmit}
      className={styles.form}
    >
      {saved && !formError && (
        <Alert tone="success" title="Contraseña actualizada">
          Tu contraseña se cambió correctamente.
        </Alert>
      )}
      {formError && (
        <Alert tone="danger" title={formError.title}>
          {formError.description}
        </Alert>
      )}

      <TextField
        label="Contraseña actual"
        type="password"
        autoComplete="current-password"
        {...field('currentPassword')}
      />
      <TextField
        label="Contraseña nueva"
        type="password"
        autoComplete="new-password"
        {...field('newPassword')}
      />
      <TextField
        label="Confirma la contraseña nueva"
        type="password"
        autoComplete="new-password"
        {...field('confirmPassword')}
      />

      <div className={styles.actions}>
        <Button
          type="submit"
          variant="secondary"
          isLoading={changePassword.isPending}
        >
          Cambiar contraseña
        </Button>
      </div>
    </form>
  );
}

export function ProfilePage() {
  const { data: user, isPending, isError, error, refetch } = useCurrentUser();
  const [usernameSaved, setUsernameSaved] = useState(false);
  const [passwordSaved, setPasswordSaved] = useState(false);
  const [passwordFormKey, setPasswordFormKey] = useState(0);

  if (isPending) {
    return <LoadingState label="Cargando tu perfil…" />;
  }

  if (isError || !user) {
    return <ErrorState error={error} onRetry={() => void refetch()} />;
  }

  return (
    <div className={styles.page}>
      <h1 className={styles.heading}>Perfil</h1>

      <Card as="section" aria-labelledby="perfil-cuenta">
        <h2 id="perfil-cuenta" className={styles.sectionTitle}>
          Tu cuenta
        </h2>
        <dl className={styles.meta}>
          <dt className={styles.metaLabel}>Correo</dt>
          <dd className={styles.metaValue}>{user.email}</dd>
        </dl>
        <UsernameForm
          key={user.username}
          initialUsername={user.username}
          saved={usernameSaved}
          onSaved={() => setUsernameSaved(true)}
        />
      </Card>

      <Card as="section" aria-labelledby="perfil-contrasena">
        <h2 id="perfil-contrasena" className={styles.sectionTitle}>
          Seguridad
        </h2>
        <PasswordForm
          key={passwordFormKey}
          saved={passwordSaved}
          onSaved={() => {
            setPasswordSaved(true);
            setPasswordFormKey((key) => key + 1);
          }}
        />
      </Card>
    </div>
  );
}
