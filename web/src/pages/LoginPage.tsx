import type { FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import logoInverseUrl from '../assets/brand/batazo-logo-horizontal-inverse.svg';
import logoUrl from '../assets/brand/batazo-logo-horizontal.svg';
import { isValidEmail } from '../auth/accountRules';
import { getSafeReturnPath } from '../auth/returnPath';
import { useLogin, type LoginInput } from '../auth/useLogin';
import { useSessionStatus } from '../auth/useSessionStatus';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { TextField } from '../components/TextField';
import { useFormValidation } from '../lib/useFormValidation';
import styles from './LoginPage.module.css';

const INITIAL_VALUES: LoginInput = {
  email: '',
  password: '',
};

function validate(values: LoginInput): FieldErrors {
  const errors: FieldErrors = {};

  if (!values.email.trim()) {
    errors.email = 'El correo es obligatorio.';
  } else if (!isValidEmail(values.email)) {
    errors.email = 'El correo no tiene un formato válido.';
  }

  if (!values.password.trim()) {
    errors.password = 'La contraseña es obligatoria.';
  }

  return errors;
}

export function LoginPage() {
  const sessionStatus = useSessionStatus();
  const location = useLocation();
  const navigate = useNavigate();
  const returnPath = getSafeReturnPath(location.state);

  const login = useLogin();
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(INITIAL_VALUES, validate);

  if (sessionStatus === 'authenticated') {
    return <Navigate to={returnPath} replace />;
  }

  const isFieldError =
    login.isError && Object.keys(getFieldErrors(login.error)).length > 0;
  const formError = errors['']
    ? { title: 'No pudimos iniciar sesión', description: errors[''] }
    : login.isError && !isFieldError
      ? getErrorMessage(login.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    login.reset();

    if (!validateAll()) {
      return;
    }

    login.mutate(values, {
      onSuccess: () => navigate(returnPath, { replace: true }),
      onError: (error) => setServerErrors(getFieldErrors(error)),
    });
  }

  return (
    <div className={styles.page}>
      <picture>
        <source srcSet={logoInverseUrl} media="(prefers-color-scheme: dark)" />
        <img src={logoUrl} alt="" height={40} className={styles.logo} />
      </picture>

      <Card as="section" className={styles.card} aria-labelledby="login">
        <h1 id="login" className={styles.title}>
          Inicia sesión
        </h1>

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
            label="Correo"
            type="email"
            autoComplete="email"
            {...field('email')}
          />
          <TextField
            label="Contraseña"
            type="password"
            autoComplete="current-password"
            {...field('password')}
          />

          <Button type="submit" isLoading={login.isPending}>
            Iniciar sesión
          </Button>
        </form>

        <p className={styles.footer}>
          <Link to="/olvide-contrasena">¿Olvidaste tu contraseña?</Link>
        </p>

        <p className={styles.footer}>
          ¿No tienes cuenta?{' '}
          <Link to="/registro" state={location.state}>
            Crea una
          </Link>
        </p>
      </Card>
    </div>
  );
}
