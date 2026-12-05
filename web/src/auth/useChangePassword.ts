import { useMutation } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';
import { clearCsrfToken } from '../api/csrf';

export type ChangePasswordInput = {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
};

export function useChangePassword() {
  return useMutation({
    mutationFn: (input: ChangePasswordInput) =>
      apiFetchNoContent('/api/profile/password', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: () => {
      clearCsrfToken();
    },
  });
}
