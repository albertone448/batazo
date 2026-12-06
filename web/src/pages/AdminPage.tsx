import { TeamsSection } from '../admin/TeamsSection';
import styles from './AdminPage.module.css';

export function AdminPage() {
  return (
    <div className={styles.page}>
      <h1 className={styles.heading}>Administración</h1>
      <TeamsSection />
    </div>
  );
}
