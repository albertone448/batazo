import { useMutation, useQueryClient } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';
import { clearCsrfToken } from '../api/csrf';
import { CURRENT_USER_QUERY_KEY } from './useCurrentUser';

export type RegisterInput = {
  email: string;
  username: string;
  password: string;
  confirmPassword: string;
};

export function useRegister() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: RegisterInput) =>
      apiFetchNoContent('/api/auth/register', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: async () => {
      clearCsrfToken();
      await queryClient.invalidateQueries({ queryKey: CURRENT_USER_QUERY_KEY });
    },
  });
}
