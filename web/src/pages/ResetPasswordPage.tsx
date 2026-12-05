import type { FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import logoInverseUrl from '../assets/brand/batazo-logo-horizontal-inverse.svg';
import logoUrl from '../assets/brand/batazo-logo-horizontal.svg';
import { getPasswordProblems } from '../auth/accountRules';
import { useResetPassword } from '../auth/useResetPassword';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { TextField } from '../components/TextField';
import { useFormValidation } from '../lib/useFormValidation';
import styles from './LoginPage.module.css';

type ResetPasswordFormValues = {
  newPassword: string;
  confirmPassword: string;
};

const INITIAL_VALUES: ResetPasswordFormValues = {
  newPassword: '',
  confirmPassword: '',
};

function validate(values: ResetPasswordFormValues): FieldErrors {
  const errors: FieldErrors = {};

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

export function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const email = searchParams.get('email') ?? '';
  const token = searchParams.get('token') ?? '';
  const hasParams = email.trim() !== '' && token.trim() !== '';

  const resetPassword = useResetPassword();
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(INITIAL_VALUES, validate);

  const isFieldError =
    resetPassword.isError &&
    Object.keys(getFieldErrors(resetPassword.error)).length > 0;
  const formError = errors['']
    ? { title: 'No pudimos cambiar tu contraseña', description: errors[''] }
    : resetPassword.isError && !isFieldError
      ? getErrorMessage(resetPassword.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    resetPassword.reset();

    if (!validateAll()) {
      return;
    }

    resetPassword.mutate(
      { email, token, ...values },
      {
        onError: (error) => setServerErrors(getFieldErrors(error)),
      },
    );
  }

  return (
    <div className={styles.page}>
      <picture>
        <source srcSet={logoInverseUrl} media="(prefers-color-scheme: dark)" />
        <img src={logoUrl} alt="" height={40} className={styles.logo} />
      </picture>

      <Card as="section" className={styles.card} aria-labelledby="restablecer">
        <h1 id="restablecer" className={styles.title}>
          Elige una contraseña nueva
        </h1>

        {!hasParams ? (
          <Alert tone="danger" title="Enlace incompleto">
            Este enlace no es válido. Solicita uno nuevo para restablecer tu
            contraseña.
          </Alert>
        ) : resetPassword.isSuccess ? (
          <Alert tone="success" title="Contraseña actualizada">
            Ya puedes iniciar sesión con tu contraseña nueva.
          </Alert>
        ) : (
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

            <Button type="submit" isLoading={resetPassword.isPending}>
              Guardar contraseña
            </Button>
          </form>
        )}

        <p className={styles.footer}>
          {hasParams && !resetPassword.isSuccess ? (
            <Link to="/olvide-contrasena">Pedir otro enlace</Link>
          ) : (
            <Link to="/login">Ir a iniciar sesión</Link>
          )}
        </p>
      </Card>
    </div>
  );
}
