import { Outlet } from 'react-router';
import { useIsGlobalAdmin } from '../auth/useIsGlobalAdmin';
import { useLogout } from '../auth/useLogout';
import { useSessionStatus } from '../auth/useSessionStatus';
import { Header } from '../components/Header';
import styles from './AppLayout.module.css';

const MAIN_ID = 'contenido';

export function AppLayout() {
  const sessionStatus = useSessionStatus();
  const isGlobalAdmin = useIsGlobalAdmin();
  const logout = useLogout();

  function handleLogout() {
    if (!logout.isPending) {
      logout.mutate();
    }
  }

  return (
    <>
      <a href={`#${MAIN_ID}`} className={styles.skipLink}>
        Saltar al contenido
      </a>
      <Header
        isAuthenticated={sessionStatus === 'authenticated'}
        isGlobalAdmin={isGlobalAdmin}
        onLogout={handleLogout}
      />
      <main id={MAIN_ID} tabIndex={-1} className={styles.content}>
        <Outlet />
      </main>
    </>
  );
}
