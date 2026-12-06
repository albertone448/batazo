import { useState } from 'react';
import { CompetitionsSection } from '../admin/CompetitionsSection';
import { TeamsSection } from '../admin/TeamsSection';
import { Button } from '../components/Button';
import styles from './AdminPage.module.css';

type AdminTab = 'competitions' | 'teams';

export function AdminPage() {
  const [tab, setTab] = useState<AdminTab>('competitions');

  return (
    <div className={styles.page}>
      <h1 className={styles.heading}>Administración</h1>

      <div className={styles.tabs} role="tablist" aria-label="Secciones">
        <Button
          role="tab"
          aria-selected={tab === 'competitions'}
          variant={tab === 'competitions' ? 'secondary' : 'secondary'}
          onClick={() => setTab('competitions')}
        >
          Competiciones
        </Button>
        <Button
          role="tab"
          aria-selected={tab === 'teams'}
          variant={tab === 'teams' ? 'secondary' : 'secondary'}
          onClick={() => setTab('teams')}
        >
          Equipos
        </Button>
      </div>

      {tab === 'competitions' ? <CompetitionsSection /> : <TeamsSection />}
    </div>
  );
}
