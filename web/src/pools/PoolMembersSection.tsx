import { useState } from 'react';
import { useNavigate } from 'react-router';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import {
  useLeavePool,
  usePoolMembers,
  useRemovePoolMember,
  type PoolMemberItem,
} from './poolsApi';
import styles from './PoolMembersSection.module.css';

type PoolMembersSectionProps = {
  poolId: string;
  isPoolAdmin: boolean;
};

export function PoolMembersSection({
  poolId,
  isPoolAdmin,
}: PoolMembersSectionProps) {
  const navigate = useNavigate();
  const membersQuery = usePoolMembers(poolId);
  const removeMember = useRemovePoolMember(poolId);
  const leavePool = useLeavePool(poolId);

  const [kickingMember, setKickingMember] = useState<PoolMemberItem | null>(
    null,
  );
  const [confirmLeave, setConfirmLeave] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  if (membersQuery.isPending) {
    return <LoadingState label="Cargando miembros..." />;
  }

  if (membersQuery.isError || !membersQuery.data) {
    return (
      <ErrorState
        error={
          membersQuery.error ?? new Error('No pudimos cargar los miembros.')
        }
        onRetry={() => void membersQuery.refetch()}
      />
    );
  }

  const members = membersQuery.data;

  function handleConfirmKick() {
    if (!kickingMember) {
      return;
    }
    setActionError(null);
    removeMember.mutate(kickingMember.userId, {
      onSuccess: () => setKickingMember(null),
      onError: (err) => {
        setKickingMember(null);
        setActionError(getErrorMessage(err).description);
      },
    });
  }

  function handleConfirmLeave() {
    setActionError(null);
    leavePool.mutate(undefined, {
      onSuccess: () => {
        setConfirmLeave(false);
        void navigate('/', { replace: true });
      },
      onError: (err) => {
        setConfirmLeave(false);
        setActionError(getErrorMessage(err).description);
      },
    });
  }

  return (
    <Card as="section" aria-label="Miembros de la quiniela">
      <div className={styles.section}>
        {actionError && (
          <Alert tone="danger" title="No pudimos completar la acción">
            {actionError}
          </Alert>
        )}

        <ul className={styles.list}>
          {members.map((member) => (
            <li key={member.userId} className={styles.row}>
              <div className={styles.memberInfo}>
                <span className={styles.username}>{member.username}</span>
                {member.isAdmin && (
                  <span className={styles.badge}>Administrador</span>
                )}
                {member.isCurrentUser && (
                  <span className={styles.selfBadge}>Tú</span>
                )}
              </div>

              {isPoolAdmin && !member.isAdmin && (
                <Button
                  variant="secondary"
                  onClick={() => setKickingMember(member)}
                >
                  Expulsar
                </Button>
              )}
            </li>
          ))}
        </ul>

        {!isPoolAdmin && (
          <div className={styles.leaveFooter}>
            <Button variant="secondary" onClick={() => setConfirmLeave(true)}>
              Salir de la quiniela
            </Button>
          </div>
        )}
      </div>

      <ConfirmDialog
        open={kickingMember !== null}
        title="Expulsar miembro"
        description={`Se eliminará a ${kickingMember?.username ?? ''} de esta quiniela junto con todos sus pronósticos. Si vuelve a entrar, empezará de cero.`}
        confirmLabel="Expulsar"
        isConfirming={removeMember.isPending}
        onCancel={() => setKickingMember(null)}
        onConfirm={handleConfirmKick}
      />

      <ConfirmDialog
        open={confirmLeave}
        title="Salir de la quiniela"
        description="Perderás el acceso a esta quiniela y se borrarán todos tus pronósticos en ella. Si vuelves a unirte, empezarás de cero."
        confirmLabel="Salir de la quiniela"
        isConfirming={leavePool.isPending}
        onCancel={() => setConfirmLeave(false)}
        onConfirm={handleConfirmLeave}
      />
    </Card>
  );
}
