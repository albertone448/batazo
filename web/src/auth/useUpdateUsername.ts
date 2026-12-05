import { useMutation, useQueryClient } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';
import { clearCsrfToken } from '../api/csrf';
import { CURRENT_USER_QUERY_KEY } from './useCurrentUser';

export type UpdateUsernameInput = {
  username: string;
};

export function useUpdateUsername() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: UpdateUsernameInput) =>
      apiFetchNoContent('/api/profile/username', {
        method: 'PUT',
        body: JSON.stringify(input),
      }),
    onSuccess: async () => {
      clearCsrfToken();
      await queryClient.invalidateQueries({ queryKey: CURRENT_USER_QUERY_KEY });
    },
  });
}
