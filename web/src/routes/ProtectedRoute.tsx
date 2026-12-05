import { Navigate, Outlet, useLocation } from 'react-router';
import { useSessionStatus } from '../auth/useSessionStatus';
import { LoadingState } from '../components/LoadingState';

export function ProtectedRoute() {
  const status = useSessionStatus();
  const location = useLocation();

  if (status === 'checking') {
    return <LoadingState label="Comprobando tu sesión…" />;
  }

  if (status === 'anonymous') {
    const from = `${location.pathname}${location.search}${location.hash}`;
    return <Navigate to="/login" replace state={{ from }} />;
  }

  return <Outlet />;
}
