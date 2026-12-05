import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router';
import { apiFetchNoContent } from '../api/client';
import { clearCsrfToken } from '../api/csrf';
import { CURRENT_USER_QUERY_KEY } from './useCurrentUser';

export function useLogout() {
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  return useMutation({
    mutationFn: () =>
      apiFetchNoContent('/api/auth/logout', {
        method: 'POST',
      }),
    onSuccess: () => {
      clearCsrfToken();
      queryClient.clear();
      queryClient.setQueryData(CURRENT_USER_QUERY_KEY, null);
      navigate('/login', { replace: true });
    },
  });
}
