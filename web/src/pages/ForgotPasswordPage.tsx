import type { FormEvent } from 'react';
import { Link } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { getFieldErrors, type FieldErrors } from '../api/fieldErrors';
import logoInverseUrl from '../assets/brand/batazo-logo-horizontal-inverse.svg';
import logoUrl from '../assets/brand/batazo-logo-horizontal.svg';
import { isValidEmail } from '../auth/accountRules';
import {
  useForgotPassword,
  type ForgotPasswordInput,
} from '../auth/useForgotPassword';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { TextField } from '../components/TextField';
import { useFormValidation } from '../lib/useFormValidation';
import styles from './LoginPage.module.css';

const INITIAL_VALUES: ForgotPasswordInput = {
  email: '',
};

function validate(values: ForgotPasswordInput): FieldErrors {
  const errors: FieldErrors = {};

  if (!values.email.trim()) {
    errors.email = 'El correo es obligatorio.';
  } else if (!isValidEmail(values.email)) {
    errors.email = 'El correo no tiene un formato válido.';
  }

  return errors;
}

export function ForgotPasswordPage() {
  const forgotPassword = useForgotPassword();
  const { values, errors, field, validateAll, setServerErrors, formRef } =
    useFormValidation(INITIAL_VALUES, validate);

  const isFieldError =
    forgotPassword.isError &&
    Object.keys(getFieldErrors(forgotPassword.error)).length > 0;
  const formError = errors['']
    ? { title: 'No pudimos enviar el enlace', description: errors[''] }
    : forgotPassword.isError && !isFieldError
      ? getErrorMessage(forgotPassword.error)
      : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    forgotPassword.reset();

    if (!validateAll()) {
      return;
    }

    forgotPassword.mutate(values, {
      onError: (error) => setServerErrors(getFieldErrors(error)),
    });
  }

  return (
    <div className={styles.page}>
      <picture>
        <source srcSet={logoInverseUrl} media="(prefers-color-scheme: dark)" />
        <img src={logoUrl} alt="" height={40} className={styles.logo} />
      </picture>

      <Card as="section" className={styles.card} aria-labelledby="olvide">
        <h1 id="olvide" className={styles.title}>
          Restablece tu contraseña
        </h1>

        {forgotPassword.isSuccess ? (
          <Alert tone="success" title="Revisa tu correo">
            Si existe una cuenta con ese correo, te enviamos un enlace para
            elegir una contraseña nueva. El enlace vence en 30 minutos.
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
              label="Correo"
              type="email"
              autoComplete="email"
              {...field('email')}
            />

            <Button type="submit" isLoading={forgotPassword.isPending}>
              Enviar enlace
            </Button>
          </form>
        )}

        <p className={styles.footer}>
          <Link to="/login">Volver a iniciar sesión</Link>
        </p>
      </Card>
    </div>
  );
}
