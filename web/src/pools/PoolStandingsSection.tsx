import { useId, useState } from 'react';
import { Card } from '../components/Card';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { Table } from '../components/Table';
import { usePoolMatches } from './predictionsApi';
import { usePoolStandings } from './poolsApi';
import styles from './PoolStandingsSection.module.css';

type PoolStandingsSectionProps = {
  poolId: string;
};

export function PoolStandingsSection({ poolId }: PoolStandingsSectionProps) {
  const [selectedMatchdayId, setSelectedMatchdayId] = useState<string>('');
  const filterId = useId();
  const matchesQuery = usePoolMatches(poolId);
  const standingsQuery = usePoolStandings(
    poolId,
    selectedMatchdayId === '' ? null : selectedMatchdayId,
  );

  const matchdays = matchesQuery.data?.matchdays ?? [];

  if (standingsQuery.isPending) {
    return <LoadingState label="Cargando tabla de posiciones..." />;
  }

  if (standingsQuery.isError || !standingsQuery.data) {
    return (
      <ErrorState
        error={
          standingsQuery.error ??
          new Error('No pudimos cargar la tabla de posiciones.')
        }
        onRetry={() => void standingsQuery.refetch()}
      />
    );
  }

  const { rows } = standingsQuery.data;
  const activeMatchdayName = selectedMatchdayId
    ? (matchdays.find((md) => md.id === selectedMatchdayId)?.name ??
      'Jornada seleccionada')
    : 'Tabla general';

  return (
    <div className={styles.section}>
      <div className={styles.toolbar}>
        <div className={styles.filterGroup}>
          <label htmlFor={filterId} className={styles.filterLabel}>
            Vista
          </label>
          <select
            id={filterId}
            className={styles.filterSelect}
            value={selectedMatchdayId}
            onChange={(e) => setSelectedMatchdayId(e.target.value)}
          >
            <option value="">Tabla general</option>
            {matchdays.map((md) => (
              <option key={md.id} value={md.id}>
                {md.name}
              </option>
            ))}
          </select>
        </div>
        <p className={styles.hint}>
          Desempate: más exactos, luego más aciertos de diferencia.
        </p>
      </div>

      {rows.length === 0 ? (
        <Card>
          <EmptyState
            title="Aún no hay posiciones"
            description="Cuando haya miembros y resultados finalizados en la quiniela, la tabla aparecerá aquí."
          />
        </Card>
      ) : (
        <Table caption={`Tabla de posiciones: ${activeMatchdayName}`}>
          <thead>
            <tr>
              <th scope="col">Pos.</th>
              <th scope="col">Jugador</th>
              <th scope="col" className={styles.numHeader}>
                Pts
              </th>
              <th scope="col" className={styles.numHeader}>
                Exactos
              </th>
              <th scope="col" className={styles.numHeader}>
                Dif.
              </th>
              <th scope="col" className={styles.numHeader}>
                Pron.
              </th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr
                key={row.userId}
                className={
                  row.isCurrentUser ? styles.currentUserRow : undefined
                }
              >
                <td className={styles.posCell}>{row.position}</td>
                <td>
                  <span className={styles.userCell}>
                    <span>{row.username}</span>
                    {row.isCurrentUser && (
                      <span className={styles.youBadge}>Tú</span>
                    )}
                  </span>
                </td>
                <td className={styles.pointsCell}>{row.points}</td>
                <td className={styles.numCell}>{row.exactCount}</td>
                <td className={styles.numCell}>{row.differenceCount}</td>
                <td className={styles.numCell}>{row.predictedCount}</td>
              </tr>
            ))}
          </tbody>
        </Table>
      )}
    </div>
  );
}
