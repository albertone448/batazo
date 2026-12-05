import { useMutation } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';

export type ResetPasswordInput = {
  email: string;
  token: string;
  newPassword: string;
  confirmPassword: string;
};

export function useResetPassword() {
  return useMutation({
    mutationFn: (input: ResetPasswordInput) =>
      apiFetchNoContent('/api/auth/reset-password', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
  });
}
