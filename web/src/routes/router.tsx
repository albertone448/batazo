import { createBrowserRouter } from 'react-router';
import { AppLayout } from '../layouts/AppLayout';
import { AdminCompetitionMatchesPage } from '../pages/AdminCompetitionMatchesPage';
import { AdminPage } from '../pages/AdminPage';
import { ForgotPasswordPage } from '../pages/ForgotPasswordPage';
import { HomePage } from '../pages/HomePage';
import { JoinPoolPage } from '../pages/JoinPoolPage';
import { LoginPage } from '../pages/LoginPage';
import { NotFoundPage } from '../pages/NotFoundPage';
import { PoolDetailPage } from '../pages/PoolDetailPage';
import { ProfilePage } from '../pages/ProfilePage';
import { RegisterPage } from '../pages/RegisterPage';
import { ResetPasswordPage } from '../pages/ResetPasswordPage';
import { AdminRoute } from './AdminRoute';
import { ProtectedRoute } from './ProtectedRoute';
import { RouteErrorPage } from './RouteErrorPage';

export const router = createBrowserRouter([
  {
    element: <AppLayout />,
    errorElement: <RouteErrorPage />,
    children: [
      {
        errorElement: <RouteErrorPage />,
        children: [
          {
            element: <ProtectedRoute />,
            children: [
              { path: '/', element: <HomePage /> },
              { path: '/unirse', element: <JoinPoolPage /> },
              { path: '/unirse/:code', element: <JoinPoolPage /> },
              { path: '/quinielas/:poolId', element: <PoolDetailPage /> },
              { path: '/perfil', element: <ProfilePage /> },
              {
                element: <AdminRoute />,
                children: [
                  { path: '/administracion', element: <AdminPage /> },
                  {
                    path: '/administracion/competiciones/:competitionId',
                    element: <AdminCompetitionMatchesPage />,
                  },
                ],
              },
            ],
          },
          { path: '/login', element: <LoginPage /> },
          { path: '/registro', element: <RegisterPage /> },
          { path: '/olvide-contrasena', element: <ForgotPasswordPage /> },
          { path: '/restablecer-contrasena', element: <ResetPasswordPage /> },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]);
