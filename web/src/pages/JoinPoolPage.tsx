import { useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { TextField } from '../components/TextField';
import { useJoinPool } from '../pools/poolsApi';
import styles from './JoinPoolPage.module.css';

export function JoinPoolPage() {
  const { code } = useParams<{ code?: string }>();
  const navigate = useNavigate();
  const joinPool = useJoinPool();

  const [inviteCode, setInviteCode] = useState(code ?? '');
  const [touched, setTouched] = useState(false);

  const digits = inviteCode.replace(/\D/g, '');
  const clientError =
    touched && digits.length !== 8
      ? 'El código debe tener exactamente 8 dígitos.'
      : undefined;

  const serverError = joinPool.isError ? getErrorMessage(joinPool.error) : null;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setTouched(true);
    if (digits.length !== 8) {
      return;
    }

    joinPool.mutate(digits, {
      onSuccess: (result) => {
        void navigate(`/quinielas/${result.poolId}`, { replace: true });
      },
    });
  }

  return (
    <div className={styles.container}>
      <Link to="/" className={styles.backLink}>
        ← Volver a mis quinielas
      </Link>

      <Card as="section" aria-labelledby="join-pool-title">
        <h1 id="join-pool-title" className={styles.title}>
          Unirme a una quiniela
        </h1>
        <p className={styles.subtitle}>
          Ingresa el código de invitación de 8 dígitos que te compartió el
          administrador de la quiniela.
        </p>

        <form noValidate onSubmit={handleSubmit} className={styles.form}>
          {serverError && (
            <Alert tone="danger" title={serverError.title}>
              {serverError.description}
            </Alert>
          )}

          <TextField
            label="Código de invitación"
            inputMode="numeric"
            autoComplete="one-time-code"
            placeholder="Ej. 48291037"
            maxLength={12}
            value={inviteCode}
            error={clientError}
            onBlur={() => setTouched(true)}
            onChange={(event) => {
              setInviteCode(event.target.value);
              if (joinPool.isError) {
                joinPool.reset();
              }
            }}
          />

          <Button
            type="submit"
            variant="primary"
            isLoading={joinPool.isPending}
          >
            Unirme a la quiniela
          </Button>
        </form>
      </Card>
    </div>
  );
}
