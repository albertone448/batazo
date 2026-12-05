import { useMutation } from '@tanstack/react-query';
import { apiFetchNoContent } from '../api/client';

export type ForgotPasswordInput = {
  email: string;
};

export function useForgotPassword() {
  return useMutation({
    mutationFn: (input: ForgotPasswordInput) =>
      apiFetchNoContent('/api/auth/forgot-password', {
        method: 'POST',
        body: JSON.stringify(input),
      }),
  });
}
