import { useMutation, useQueryClient } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';
import { clearCsrfToken } from '../api/csrf';
import { CURRENT_USER_QUERY_KEY } from './useCurrentUser';

export type LoginInput = {
  email: string;
  password: string;
};

export function useLogin() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: LoginInput) =>
      apiFetchNoContent('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: async () => {
      clearCsrfToken();
      await queryClient.invalidateQueries({ queryKey: CURRENT_USER_QUERY_KEY });
    },
  });
}
